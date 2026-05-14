# server.py  — 모델 우선 + 확신도 게이트(C) + 확장 후처리(부분일치/합성어/월-맥락)
# -*- coding: utf-8 -*-
from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
import os, json, re, unicodedata
from typing import Dict, List, Tuple, Set
import torch
import torch.nn as nn
from transformers import AutoTokenizer, AutoModel

os.environ.setdefault("TOKENIZERS_PARALLELISM", "false")
DEVICE = torch.device("cuda" if torch.cuda.is_available() else "cpu")

# ===================== I/O Schema =====================
class TextRequest(BaseModel):
    text: str

class SpellResponse(BaseModel):
    attr: str
    action: str
    valid: int   # 1=coherent, 0=incoherent
    result: str  # "ok" | "fail"

# ===================== Paths / Meta =====================
MODEL_PATH = os.environ.get("MODEL_PATH", "./outputs_small/best.pt")
META_PATH  = os.environ.get("META_PATH",  "./outputs_small/meta.json")

# 대체 경로(프로젝트 구조에 따라 자동 탐색)
if not os.path.exists(MODEL_PATH):
    alt = os.path.join(os.path.dirname(__file__), "AI", "best.pt")
    if os.path.exists(alt): MODEL_PATH = alt
if not os.path.exists(META_PATH):
    alt = os.path.join(os.path.dirname(__file__), "AI", "meta.json")
    if os.path.exists(alt): META_PATH = alt

with open(META_PATH, "r", encoding="utf-8") as f:
    META = json.load(f)

MODEL_NAME   = META.get("model_name", "klue/roberta-small")
MAX_LEN      = int(META.get("max_len", 160))
USE_COH      = bool(META.get("use_coh", True))
ATTR_NAMES   = list(META.get("attr_names", []))
ACT_NAMES    = list(META.get("act_names", []))
COH_THRESHOLD = min(0.60, float(META.get("coh_threshold", 0.50) or 0.50))

# ===================== Rule Flags / Thresholds =====================
ENABLE_RULES: bool = True
REQUIRE_CO_OCCURRENCE: bool = True     # (힐 제외) 액션 강제 시 속성 동시증거 요구
ACTION_PRIORITY = ["heal", "defense", "buff", "attack"]

ATTR_CONF_THR: float = 0.60            # 증거 0 + 확신 낮으면 none 보정
MEANINGLESS_LOCK: float = 0.999        # meaningless 확신도 잠금
MIN_TOKENS_FOR_RULE: int = 1           # 한 단어여도 규칙 적용
ACT_CONF_GATE:  float = 0.80           # (C) 액션 증거 없을 때 이 이상이면 통과

# ★ 모델을 최우선으로 신뢰: 확신 높으면 규칙 전부 우회
MODEL_TRUST_ACT:  float = 0.85         # 액션 확신이 이 이상이면 규칙 우회
MODEL_TRUST_ATTR: float = 0.70         # 속성 확신이 이 이상이면 규칙 우회

# ===================== Normalization / Tokenize =====================
# 흔한 띄어쓰기/표기 보정
NORMALIZE_REPL: Dict[str, str] = {
    "파이어 볼": "파이어볼",
    "라이트닝 볼": "라이트닝볼",
    "일렉트릭 볼": "일렉트릭볼",
    "얼음 창": "얼음창",
    "얼음 화살": "얼음화살",
    "아이스 월": "아이스월",
    "얼음 벽": "얼음벽",
    "배리어": "바리어",
    "실드": "쉴드",
}

def normalize_generic(s: str) -> str:
    s = unicodedata.normalize("NFKC", s)
    s = re.sub(r"[\u200b-\u200f\u202a-\u202e]", " ", s)  # zero-width 등 제거
    s = re.sub(r"[\t\r\n]+", " ", s)
    s = re.sub(r"\s+", " ", s).strip()
    return s

def normalize_text(s: str) -> str:
    if not isinstance(s, str): s = str(s)
    s = normalize_generic(s)
    for a, b in NORMALIZE_REPL.items():
        s = s.replace(a, b)
    s = normalize_generic(s)
    return s

TOKENIZER_RE = re.compile(r"[A-Za-z가-힣]+")
def to_tokens(s: str) -> List[str]:
    raw = TOKENIZER_RE.findall(s)
    toks = []
    for t in raw:
        toks.append(t)
        if t.endswith("의") and len(t) > 1:
            toks.append(t[:-1])  # '빛의' -> '빛'
    return toks

# ===================== Hint Dictionaries =====================
ATTR_HINTS_NOUNS: Dict[str, List[str]] = {
    "fire":    ["불","화염","불꽃","열기","작열","파이어","용암","유성","열풍","불기운","태워","불타","불타오르","아마테라스"],
    "water":   ["물","물결","파도","성수","물보라","폭포","샘물","수류","해류","해무","냉수","급류","수막"],
    "ice":     ["얼음","빙결","서리","빙벽","빙한","냉기","빙편","서릿발","한빙","아이스","얼음벽","아이스월"],
    "thunder": ["번개","천둥","뇌전","전기","전격","전광","스파크","볼트","라이트닝","일렉트릭","일렉","썬더","전류","방전","전장","번개불"],
    "wind":    ["바람","질풍","회오리","돌풍","강풍","폭풍","회풍"],
    "ground":  ["대지","지반","흙","바위","암석","균열","진동","암반","토사","지각","신라천정"],
    "light":   ["빛","백광","광휘","성광","광명","광채","여명","섬광"],
    "dark":    ["어둠","암흑","그림자","암영","먹구름","흑암","암흑기","블랙홀","무한츠쿠요미"],
    "metal":   ["금속","철","강철","합금","쇳빛","철갑","갑옷","철기","금장","강철류","철갑옷"],
    "grass":   ["풀","수풀","덩굴","뿌리","새싹","꽃가루","씨앗","수초","넝쿨","꽃술", "수계강탄"],
    "none":    [],
}
SKILL_NOUNS: Dict[str, List[str]] = {
    "fire":    ["파이어볼","화염구","화염탄","불꽃주먹","메테오","화염창","염탄","아마테라스"],
    "water":   ["워터볼","버블","해일","수창","해일탄","파도창"],
    "ice":     ["얼음창","얼음화살","빙결참","빙옥","빙탄","빙침","눈보라","아이스월","얼음벽"],
    "thunder": ["선더스피어","번개창","라이트닝볼","일렉트릭볼","스파크볼","볼트","일렉트릭","라이트닝","전광탄","번개구","썬더볼트","일렉볼트"],
    "wind":    ["바람칼","풍압","풍벽","질풍참","회오리칼","바람창"],
    "ground":  ["대지강타","낙석","석벽","지진","암석창","균열창","지진파","신라천정"],
    "light":   ["성광참","광선","성광탄","광선창","성채광"],
    "dark":    ["암흑창","암영창","그림자탄","흑창","블랙홀","무한츠쿠요미"],
    "metal":   ["강철참","철권","철퇴","강철창","금강참"],
    "grass":   ["덩굴채찍","씨폭탄","씨앗탄","가시창","덩굴창"],
    # 액션 보정용
    "heal":    ["힐","치유","회복","정화","재생"],
    "buff":    ["강화","가속","보호막","각성","집중","사기","버프","기력충전","광폭"],
    "defense": ["방패","보호막","결계","수호","가드","철벽","요새","성역","장막","성벽","수호막","방패막","수호장막","광휘의방패","얼음벽","바람장막","바리어","쉴드","월"],
    "attack":  ["망치","뿅망치","검","창","도끼","활","아마테라스"],
}
ACTION_HINTS: Dict[str, List[str]] = {
    "heal":    ["힐","치유","회복","정화","재생"],
    "buff":    ["강화","가속","각성","집중","사기","기력충전","버프","광폭"],
    "defense": ["방패","보호막","결계","수호","가드","철벽","요새","성역","장막","벽","장벽","방벽","바리어","쉴드","월"],
    "attack":  [
        "파이어볼","화염구","화염탄","불꽃주먹","메테오","화염창",
        "얼음창","얼음화살","라이트닝볼","일렉트릭볼","스파크볼","볼트",
        "선더스피어","번개창","바람칼","대지강타","암흑창","성광참","지진",
        "망치","뿅망치","검","창","도끼","활","아마테라스","블랙홀","무한츠쿠요미"
    ],
}

# set 변환
ACTION_HINTS = {k: set(v) for k, v in ACTION_HINTS.items()}
SKILL_NOUNS  = {k: set(v) for k, v in SKILL_NOUNS.items()}
ATTR_HINTS_NOUNS = {k: set(v) for k, v in ATTR_HINTS_NOUNS.items()}
ATTR_KEYS = set(ATTR_HINTS_NOUNS.keys())
SKILL_NOUNS_ATTR = {k: v for k, v in SKILL_NOUNS.items() if k in ATTR_KEYS}
SKILL_NOUNS_ACT  = {k: v for k, v in SKILL_NOUNS.items() if k in {"heal","buff","defense","attack"}}
WEAPON_SET = {"검","창","도끼","활"}  # 무기 단어(속성 강힌트 제외, fallback 판단에만 사용)

# ===================== 합성어(속성 별칭 + 접미사) 패턴 =====================
ATTR_ALIAS = {
    "fire": {"불","화염","파이어"},
    "ice": {"얼음","빙","아이스"},
    "thunder": {"번개","전격","라이트닝","일렉트릭"},
    "wind": {"바람","풍"},
    "ground": {"대지","암석","지진","석"},
    "light": {"빛","성광","광휘"},
    "dark": {"어둠","암흑","그림자"},
    "metal": {"강철","철","금속"},
    "grass": {"덩굴","씨앗","가시","풀"},
}
DEFENSE_SUFFIX = {"방패","보호막","장막","벽","장벽","방벽","바리어","쉴드","월"}
ATTACK_SUFFIX  = {"창","화살","탄","볼","참","파","검","도끼","활"}

def _compile_compound_regex(aliases: set, suffixes: set):
    a = "|".join(map(re.escape, sorted(aliases, key=len, reverse=True)))
    s = "|".join(map(re.escape, sorted(suffixes, key=len, reverse=True)))
    # (별칭)(\s*)(접미사) — 공백 무시
    return re.compile(rf"(?:{a})\s*(?:{s})")

COMPOUND_DEF_PATTERNS = {attr: _compile_compound_regex(alias_set, DEFENSE_SUFFIX)
                         for attr, alias_set in ATTR_ALIAS.items()}
COMPOUND_ATK_PATTERNS = {attr: _compile_compound_regex(alias_set, ATTACK_SUFFIX)
                         for attr, alias_set in ATTR_ALIAS.items()}

# ===================== Partial-match helper =====================
def has_partial_match(tok_set: Set[str], hints: Set[str], min_len: int = 1) -> bool:
    # '불타올라라' vs '불', '아마테라스' vs '아마테라스' 등 부분/전일치 허용
    for t in tok_set:
        for h in hints:
            if len(h) >= min_len and (h in t):
                return True
    return False

# ===================== Model =====================
class MultiTaskSmall(nn.Module):
    def __init__(self, model_name, n_attr, n_act, use_coh=True, dropout=0.0):
        super().__init__()
        self.use_coh = use_coh
        self.backbone = AutoModel.from_pretrained(model_name, use_safetensors=True)
        if hasattr(self.backbone.config, "return_dict"):
            self.backbone.config.return_dict = True
        h = self.backbone.config.hidden_size
        self.drop = nn.Dropout(dropout)
        self.head_attr = nn.Linear(h, n_attr)
        self.head_act  = nn.Linear(h, n_act)
        if self.use_coh:
            self.head_coh = nn.Linear(h, 2)

    def forward(self, ids, attn):
        out = self.backbone(input_ids=ids, attention_mask=attn)
        last_hidden = out[0] if isinstance(out, tuple) else out.last_hidden_state
        cls = last_hidden[:, 0]
        x = self.drop(cls)
        la = self.head_attr(x)
        lb = self.head_act(x)
        if self.use_coh:
            lc = self.head_coh(x)
            return la, lb, lc
        return la, lb

def softmax(x: torch.Tensor, dim: int = -1) -> torch.Tensor:
    return torch.softmax(x, dim=dim)

tokenizer = AutoTokenizer.from_pretrained(MODEL_NAME, use_fast=True)
model = MultiTaskSmall(MODEL_NAME, len(ATTR_NAMES), len(ACT_NAMES), use_coh=USE_COH, dropout=0.0).to(DEVICE)
state = torch.load(MODEL_PATH, map_location="cpu")
model.load_state_dict(state, strict=True); model.to(DEVICE).eval()
EVAL_MAX_LEN = MAX_LEN

# ===================== Rule Engine =====================
def _inject_compound_evidence(text: str, act_present: set, votes: dict):
    # 속성+방어 합성어
    for attr, pat in COMPOUND_DEF_PATTERNS.items():
        if pat.search(text):
            act_present.add("defense")
            votes[attr] = max(votes.get(attr, 0), 2)  # strong vote
    # 속성+공격 합성어
    for attr, pat in COMPOUND_ATK_PATTERNS.items():
        if pat.search(text):
            act_present.add("attack")
            votes[attr] = max(votes.get(attr, 0), 2)

def _soft_defense_context(text: str, act_present: set, votes: dict):
    # '월'은 모호 → 다른 방어 단어나 강한 속성 단서가 동반될 때만 defense 인정
    if "월" in text:
        has_other_def = any(k in text for k in ["벽","장벽","방패","장막","바리어","쉴드","보호막"])
        has_strong_attr = any(v >= 2 for v in votes.values())
        if has_other_def or has_strong_attr:
            act_present.add("defense")

def analyze_text(text: str):
    toks = to_tokens(text)
    tok_set = set(toks + [t.lower() for t in toks])

    # 액션 힌트 (부분일치 허용)
    act_present = set()
    for act, keys in ACTION_HINTS.items():
        if has_partial_match(tok_set, keys):  # 부분일치
            act_present.add(act)
    for act, skills in SKILL_NOUNS_ACT.items():
        if has_partial_match(tok_set, skills):  # 부분일치
            act_present.add(act)

    # 속성 득표 (부분일치 허용)
    votes = {k: 0 for k in ATTR_HINTS_NOUNS.keys()}
    for attr, skills in SKILL_NOUNS_ATTR.items():
        if has_partial_match(tok_set, skills):
            votes[attr] += 2
    for attr, nouns in ATTR_HINTS_NOUNS.items():
        if has_partial_match(tok_set, nouns):
            votes[attr] += 1

    # 공백 무시 합성어도 검사(원문 + 공백제거본)
    _inject_compound_evidence(text, act_present, votes)
    _inject_compound_evidence(re.sub(r"\s+", "", text), act_present, votes)
    _soft_defense_context(text, act_present, votes)

    s_votes = {k: v for k, v in votes.items() if v >= 2}
    return {"toks": toks, "tok_set": tok_set, "act_present": act_present,
            "votes": votes, "votes_sum": sum(votes.values()), "s_votes": s_votes}

# ---- Attribute ----
def postprocess_attribute(attr_probs: torch.Tensor, attr_names: List[str], A) -> int:
    top = int(attr_probs.argmax()); top_p = float(attr_probs[top])

    # 단일 강한 속성 힌트가 있으면 그걸로 고정(모델이 아주 강하게 반대하지 않는 한)
    if len(A["s_votes"]) == 1:
        only_attr = next(iter(A["s_votes"]))
        if only_attr in attr_names:
            if (attr_names[top] != only_attr) or (top_p < 0.75):
                return attr_names.index(only_attr)

    # 강한 속성 힌트가 전혀 없고 무기 단서가 있으면 metal로 보정(fallback)
    has_weapon = any(w in A["tok_set"] for w in WEAPON_SET)
    if (len(A["s_votes"]) == 0) and has_weapon and ("metal" in attr_names):
        return attr_names.index("metal")

    # 증거 0 + 확신 낮으면 none 보정
    if A["votes_sum"] == 0 and "none" in attr_names and top_p < ATTR_CONF_THR:
        return attr_names.index("none")

    return top

# ---- Action ----
def postprocess_action(act_probs: torch.Tensor, act_names: List[str], A) -> int:
    # 한 단어여도 힌트가 있으면 바로 액션 선택
    if len(A["toks"]) < MIN_TOKENS_FOR_RULE:
        for key in ["heal","defense","buff","attack"]:
            if key in A["act_present"] and key in act_names:
                return act_names.index(key)
        return act_names.index("meaningless") if "meaningless" in act_names else int(act_probs.argmax())

    # 근거 전무 → meaningless
    if len(A["act_present"]) == 0 and A["votes_sum"] == 0 and "meaningless" in act_names:
        return act_names.index("meaningless")

    # meaningless 과확신 락
    top = int(act_probs.argmax()); top_name = ACT_NAMES[top]; top_p = float(act_probs[top])
    if top_name == "meaningless" and top_p >= MEANINGLESS_LOCK:
        return top

    # 힐 단어 있으면 heal
    if "heal" in A["act_present"] and "heal" in act_names:
        return act_names.index("heal")

    # (힐 제외) 속성 동시증거 요구 옵션
    if REQUIRE_CO_OCCURRENCE and A["votes_sum"] == 0 and len(A["act_present"]) > 0:
        return int(act_probs.argmax())

    # 단일 힌트 → 강제
    if len(A["act_present"]) == 1:
        only = next(iter(A["act_present"]))
        if only in act_names:
            return act_names.index(only)

    # 다중 힌트 → 우선순위/모델확률
    if len(A["act_present"]) > 1:
        present_sorted = sorted(
            [a for a in A["act_present"] if a in act_names],
            key=lambda a: (ACTION_PRIORITY.index(a) if a in ACTION_PRIORITY else 9999,
                           -float(act_probs[act_names.index(a)]))
        )
        if present_sorted:
            return act_names.index(present_sorted[0])

    return int(act_probs.argmax())

# ---- Coherence (rule + threshold + model-trust bypass) ----
def decide_coherence(text: str, act_name: str, attr_name: str,
                     p_coh: float, coh_thr: float, A,
                     p_act: float = None, p_attr: float = None) -> Tuple[int, str]:
    # ★ 모델 확신이 충분히 높으면 규칙 전부 우회(meaningless 제외)
    if (p_act is not None and p_attr is not None
        and p_act >= MODEL_TRUST_ACT and p_attr >= MODEL_TRUST_ATTR
        and act_name != "meaningless"):
        return 1, f"Bypass: model_conf (p_act={p_act:.2f}, p_attr={p_attr:.2f})"

    if not ENABLE_RULES:
        return (1, "Thr: p_coh>=thr") if p_coh >= coh_thr else (0, "Thr: p_coh<thr")

    # R_empty: 액션/속성 근거 전무 → (게이트) p_act 높으면 통과
    if len(A["act_present"]) == 0 and A["votes_sum"] == 0:
        if p_act is not None and p_act >= ACT_CONF_GATE and act_name != "meaningless":
            return 1, f"Gate: p_act≥{ACT_CONF_GATE:.2f}"
        return 0, "R_empty: no action/attr evidence"

    # R_act: heal 힌트 충돌 / 다중 힌트(모델 선택이면 통과)
    if "heal" in A["act_present"] and act_name != "heal":
        return 0, "R_act: heal hint but action!=heal"
    if len(A["act_present"]) >= 2 and act_name not in A["act_present"]:
        return 0, "R_act: multiple action hints"

    # R0: 강한 속성 충돌(2개 이상)
    if len(A["s_votes"]) >= 2:
        return 0, "R0: strong-attr conflict"

    # R1: 공격인데 속성 none
    if act_name == "attack" and attr_name == "none":
        return 0, "R1: attack & attr none"

    # Guard: 공격 + 단일 strong 속성 == 예측
    if act_name == "attack" and len(A["s_votes"]) == 1:
        only_attr = next(iter(A["s_votes"]))
        if attr_name == only_attr:
            return 1, "Guard: attack single-strong attr"

    # R2: 단일 strong 속성과 예측 불일치
    if len(A["s_votes"]) == 1:
        only_attr = next(iter(A["s_votes"]))
        if attr_name != only_attr:
            return 0, f"R2: strong hint({only_attr})!=pred({attr_name})"

    # 액션 근거 없으면 p_act 높을 때만 통과
    if act_name != "meaningless":
        has_act_hint = (len(A["act_present"]) > 0) or (
            SKILL_NOUNS_ACT.get(act_name) and has_partial_match(A["tok_set"], SKILL_NOUNS_ACT[act_name])
        )
        if not has_act_hint:
            if p_act is None or p_act < ACT_CONF_GATE:
                return 0, f"R_no_act_evidence_soft: p_act<{ACT_CONF_GATE:.2f}"

    # 마지막: 모델 coherence 확률 임계값
    return (1, "Thr: p_coh>=thr") if p_coh >= coh_thr else (0, "Thr: p_coh<thr")

# ===================== FastAPI =====================
app = FastAPI()
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"], allow_credentials=True,
    allow_methods=["*"], allow_headers=["*"],
)

@app.get("/health")
def health():
    return {"ok": True, "device": ("cuda" if DEVICE.type == "cuda" else "cpu")}

def infer_one(text: str):
    raw = text
    text = normalize_text(text)

    # 규칙 분석(토큰/부분일치/합성어/월-맥락)
    A = analyze_text(text)

    # 모델 추론
    enc = tokenizer(text, truncation=True, padding="max_length",
                    max_length=EVAL_MAX_LEN, return_tensors="pt")
    ids, attn = enc["input_ids"].to(DEVICE), enc["attention_mask"].to(DEVICE)
    with torch.no_grad():
        out = model(ids, attn)
    la, lb, lc = out if USE_COH else (*out, None)

    pa = softmax(la, -1).squeeze(0).cpu()
    pb = softmax(lb, -1).squeeze(0).cpu()

    # 후처리
    attr_idx = postprocess_attribute(pa, ATTR_NAMES, A)
    act_idx  = postprocess_action(pb, ACT_NAMES, A)

    attr_name = ATTR_NAMES[attr_idx]
    act_name  = ACT_NAMES[act_idx]
    p_attr, p_act = float(pa[attr_idx]), float(pb[act_idx])

    # coherence 결정
    if USE_COH:
        pc = softmax(lc, -1).squeeze(0).cpu()
        p_coh = float(pc[1])
        valid_label, _why = decide_coherence(
            text, act_name, attr_name, p_coh, COH_THRESHOLD, A,
            p_act=p_act, p_attr=p_attr
        )
    else:
        valid_label = 1  # coherence 비활성화 시 기본 통과

    result = "ok"
    if act_name == "meaningless" or valid_label == 0:
        result = "fail"

    # ★ 기존 서버와 동일한 출력 스키마 유지
    return {"attr": attr_name, "action": act_name, "valid": int(valid_label), "result": result}

@app.post("/predict", response_model=SpellResponse)
def predict(req: TextRequest):
    return infer_one(req.text)
