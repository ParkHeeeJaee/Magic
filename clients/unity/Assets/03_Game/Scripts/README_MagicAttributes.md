# 마법 속성 시스템 (Magic Attribute System) v2.0

Unity 프로젝트용 확장된 마법 속성 시스템으로, STT(Speech-to-Text) 서버에서 받은 음성 인식 결과를 11가지 마법 속성으로 분류하여 해당하는 이펙트를 자동 선택합니다.

## 🎯 주요 기능

### ✨ 11가지 마법 속성 지원
- 🔥 **fire** (화염, 불)
- 💧 **water** (물, 수)
- 💨 **wind** (바람, 공기, 기)
- 🧊 **ice** (얼음, 빙)
- 🪨 **ground** (땅, 대지, 흙, 토)
- ⚡ **thunder** (천둥, 번개, 뇌)
- ⚒️ **metal** (금속, 쇠, 금)
- ✨ **light** (빛, 광, 성)
- 🌑 **dark** (어둠, 암, 어)
- 🌿 **grass** (자연, 풀, 목)
- ⚪ **none** (무속성, 기본)

### 🔄 레거시 호환성
- ⚡ `lightning` → `thunder`로 자동 매핑
- 🔮 `magic` → `none`으로 자동 매핑
- 기존 코드와 완벽 호환

### 🌍 다국어 키워드 지원
각 속성마다 한국어, 영어, 한자어 키워드를 모두 지원하여 STT 인식률을 극대화합니다.

## 🏗️ 시스템 구조

### 1. MagicEffectDatabase.cs
마법 이펙트 프리팹을 관리하는 핵심 데이터베이스 클래스입니다.

```csharp
// 11개 속성 모두 지원
public class AttributeEffects
{
    public EffectVariant fire;
    public EffectVariant water;
    public EffectVariant wind;
    public EffectVariant ice;
    public EffectVariant ground;
    public EffectVariant thunder;
    public EffectVariant metal;
    public EffectVariant light;
    public EffectVariant dark;
    public EffectVariant grass;
    public EffectVariant none;

    // 레거시 호환성
    public EffectVariant lightning;
    public EffectVariant magic;
}
```

### 2. STTSimpleResponse.cs
STT 서버에서 받은 데이터를 처리하고 속성을 자동 분류합니다.

```csharp
// STT 서버 응답 구조
{
    "transcript": "파이어볼 공격!",
    "score": 1.8,
    "action": "attack",
    "valid": true,
    "attr": "fire",
    "error": null
}
```

### 3. 속성 정규화 시스템
다양한 입력을 표준 속성명으로 변환합니다.

```csharp
string normalized = MagicEffectDatabase.NormalizeAttributeName("화염");
// 결과: "fire"
```

## 🚀 사용 방법

### 1. 기본 설정

1. **MagicEffectDatabase 에셋 생성**
   ```
   Unity Editor → Magic → Create Effect Database
   ```

2. **속성 초기화**
   ```
   Inspector → "모든 속성 초기화" 버튼 클릭
   ```

3. **이펙트 프리팹 할당**
   ```
   각 액션(attack, defense, buff, heal)별로
   11개 속성 × 3개 등급(Basic, Enhanced, Critical)의
   이펙트 프리팹을 할당
   ```

### 2. STT 데이터 처리

```csharp
// STT 응답 받기
var sttResponse = STTSimpleResponse.FromJson(jsonString);

// 속성 정규화
string normalizedAttr = MagicEffectDatabase.NormalizeAttributeName(sttResponse.attr);

// 이펙트 등급 결정
var grade = sttResponse.GetEffectGrade();
var effectType = EffectGradeSystem.GetEffectType(grade);

// 이펙트 프리팹 가져오기
var prefab = magicDatabase.GetEffectPrefab(
    sttResponse.action,     // "attack", "defense", "buff", "heal"
    normalizedAttr,         // "fire", "water", "wind", etc.
    effectType              // Basic, Enhanced, Critical
);

// 이펙트 생성
if (prefab != null)
{
    var effect = Instantiate(prefab, position, rotation);
}
```

### 3. 공격 데이터 변환

```csharp
if (sttResponse.action == "attack")
{
    var attackData = sttResponse.ToAttackData();
    Debug.Log($"공격 타입: {attackData.attackType}");
    Debug.Log($"데미지: {attackData.damage}");
    Debug.Log($"특수효과: {attackData.hasSpecialEffect}");
}
```

### 4. 스킬 데이터 변환

```csharp
if (sttResponse.action != "attack")
{
    var skillData = sttResponse.ToSkillData();
    Debug.Log($"스킬 타입: {skillData.skillType}");
    Debug.Log($"속성: {skillData.attrType}");
    Debug.Log($"효과량: {skillData.effectiveness}");
}
```

## 🔧 개발자 도구

### Unity Editor 메뉴
- **Magic → Create Effect Database**: 새 데이터베이스 생성
- **Magic → Validate All Effect Databases**: 모든 데이터베이스 검증
- **Magic → Open Effect Database**: 기존 데이터베이스 열기

### Inspector 버튼들
- **데이터베이스 검증**: 누락된 이펙트 확인
- **모든 속성 초기화**: null 방지를 위한 초기화
- **Context Menu**: 각종 유틸리티 기능

### 테스트 컴포넌트
- **MagicAttributeTest**: 종합 테스트 유틸리티
- **MagicAttributeUsageExample**: 사용법 예제

## 📊 데이터 구조

### 액션 타입 (4개)
- `attack`: 공격 마법
- `defense`: 방어 마법
- `buff`: 버프 마법
- `heal`: 회복 마법

### 이펙트 등급 (3개)
- `Basic`: 기본 이펙트 (점수 < 0.7)
- `Enhanced`: 강화 이펙트 (0.7 ≤ 점수 < 0.9)
- `Critical`: 크리티컬 이펙트 (점수 ≥ 0.9)

### 총 조합 수
4개 액션 × 11개 속성 × 3개 등급 = **132개 이펙트 슬롯**

## 🔍 검증 및 디버깅

### 데이터베이스 검증
```csharp
database.ValidateDatabase();
```

### 속성 정규화 테스트
```csharp
var testCases = new[] {
    ("화염", "fire"),
    ("번개", "thunder"),
    ("lightning", "thunder"),
    ("magic", "none")
};

foreach (var (input, expected) in testCases)
{
    string result = MagicEffectDatabase.NormalizeAttributeName(input);
    Debug.Log($"{input} → {result} (예상: {expected})");
}
```

### STT 응답 시뮬레이션
```csharp
var mockResponse = new STTSimpleResponse
{
    transcript = "파이어볼!",
    action = "attack",
    attr = "fire",
    score = 1.5f,
    valid = true
};

// 이펙트 등급 및 배율 계산
var grade = mockResponse.GetEffectGrade();
var multiplier = mockResponse.GetEffectMultiplier();
// 결과 확인
```

## 📈 성능 최적화

### 캐싱 시스템
- 액션별 AttributeEffects 딕셔너리 캐싱
- 런타임 성능 향상

### 메모리 효율성
- 레이지 로딩으로 필요한 시점에만 캐시 생성
- null 체크 최소화

### 확장성
- 새로운 속성 추가 시 기존 코드 변경 최소화
- 인터페이스 호환성 유지

## 🐛 문제 해결

### 자주 발생하는 문제들

1. **이펙트 프리팹이 null**
   ```
   해결: "모든 속성 초기화" 버튼으로 EffectVariant 생성 후 프리팹 할당
   ```

2. **속성 매핑이 안됨**
   ```
   해결: NormalizeAttributeName() 결과 확인 및 키워드 추가
   ```

3. **레거시 코드 호환성**
   ```
   해결: lightning → thunder, magic → none 자동 매핑 활용
   ```

4. **STT 인식률 낮음**
   ```
   해결: 다국어 키워드 추가 및 transcript 기반 폴백 활용
   ```

## 🔄 업데이트 로그

### v2.0 (현재)
- ✅ 11개 속성 지원 (기존 4개에서 확장)
- ✅ 레거시 호환성 유지
- ✅ 다국어 키워드 지원
- ✅ 향상된 STT 통합
- ✅ 종합 테스트 도구 제공

### v1.0 (이전)
- 4개 속성만 지원 (fire, ice, lightning, magic)
- 기본적인 STT 통합

## 📚 API 레퍼런스

### MagicEffectDatabase
```csharp
// 이펙트 프리팹 가져오기
GameObject GetEffectPrefab(string action, string attribute, EffectType type)

// 속성 정규화
static string NormalizeAttributeName(string attributeName)

// 지원 속성 목록
static string[] GetSupportedAttributeNames()

// 검증 및 초기화
void ValidateDatabase()
void InitializeAllAttributes()
```

### STTSimpleResponse
```csharp
// JSON 파싱
static STTSimpleResponse FromJson(string json)

// 유효성 검사
bool IsValid()

// 등급 시스템
EffectGrade GetEffectGrade()
float GetEffectMultiplier()
MagicEffectDatabase.EffectType GetEffectType()
```

### EffectGradeSystem
```csharp
// 등급 결정
static EffectGrade GetEffectGrade(float score)

// 배율 계산
static float GetEffectMultiplier(EffectGrade grade)

// UI 표시
static string GetGradeName(EffectGrade grade)
static string GetGradeEmoji(EffectGrade grade)
```

---

## 📞 지원

문제가 발생하거나 새로운 기능이 필요한 경우:
1. Unity Console 로그 확인
2. 데이터베이스 검증 실행
3. 테스트 컴포넌트로 문제 재현
4. 개발팀에 문의

**마법 속성 시스템으로 더욱 풍부하고 정확한 음성 제어 마법 시스템을 구현하세요!** ✨