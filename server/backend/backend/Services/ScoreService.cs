using backend.Models.DTO.Score;
using backend.Services.Interfaces;
using NetKiwi;
using Quickenshtein;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

/// <summary>
/// 파이썬 점수 서버의 로직(C# 포팅)
/// - lexicon.jsonl 로드
/// - default combos
/// - compute_score
/// </summary>
namespace backend.Services
{
    public class ScoreService : IScoreService
    {
        private const string RAW = "\u0001RAW";
        private const string CHUNK = "\u0002CHUNK";

        private readonly string _lexiconPath;
        private readonly string _pendingPath;
        private readonly string _protectedPath;
        private readonly object _ioLock = new();

        private readonly Dictionary<(string lemma, string pos), LexEntry> _lexicon;
        private readonly Dictionary<string, LexEntry> _lemmaFallback;
        private readonly Dictionary<(string, string), double> _combos;
        private readonly HashSet<(string lemma, string pos)> _pendingCache = new();
        private readonly Dictionary<string, string?> _protectedTerms = new(StringComparer.Ordinal); // term -> posOverride
        private readonly Dictionary<(string lemma, string pos), LexEntry> _protectedLexicon = new(); // 점수 포함

        private readonly double _sameAlpha = 0.4;
        private readonly double _sameBeta = 0.2;
        private readonly int _sameCapK = 5;
        private readonly double _lambda = 0.4;
        private readonly int _maxGap = 10;
        private readonly int _crossLimit = 3;
        private readonly double _synergyCapRatio = 0.3;
        private readonly double _penaltyNounInvalid = 0.2;     // 패턴 불만족 명사 1개당 패널티
        private readonly double _penaltyAdjInvalid = 0.2;     // 패턴 불만족 형용사 1개당 패널티
        private readonly double _penaltyAdjRepeatUnit = 0.1;   // 같은 형용사 4개 이상일 때 초과 1개당 추가 패널티
        private readonly double _penaltyAdvExcessUnit = 0.1;   // 같은 부사 4개 초과 1개당 패널티
        private readonly int _efSearchWindow = 3;              // '명사 다음 EF' 탐색 윈도우 크기

        // ===== 유사도 검색 설정 =====
        private readonly double _simThreshPrimaryPos = 0.70;  // 같은 POS 내 허용 임계(0~1)
        private readonly double _simThreshAnyPos = 0.80;  // 전 POS 허용 임계(조금 더 엄격)
        // 인덱스 & 캐시
        private readonly Dictionary<string, List<LexEntry>> _lexByPos = new(StringComparer.Ordinal);
        private readonly List<LexEntry> _lexAll = new();
        private readonly Dictionary<(string lemma, string pos), LexEntry?> _fuzzyCache = new();

        private readonly ConcurrentQueue<SharpKiwi> _kiwiPool = new();
        private readonly SemaphoreSlim _permits;
        private readonly int _poolSize;
        private readonly string _modelPath; // 재생성/진단용으로 경로 보관
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);


        public ScoreService(IConfiguration cfg, IWebHostEnvironment env, ILogger<ScoreService> log)
        {
            _modelPath = Path.Combine(AppContext.BaseDirectory, "netkiwi", "models");
            // 풀 크기: 환경/설정값 → 기본값 (CPU 코어*2 → 2~64 clamp)
            _poolSize = Math.Clamp(
                cfg.GetValue<int?>("Scoring:KiwiPoolSize") ?? (Environment.ProcessorCount * 2), 2, 64
            );
            _permits = new SemaphoreSlim(_poolSize, _poolSize);

            // SharpKiwi N개 미리 생성해 풀에 채움
            for (int i = 0; i < _poolSize; i++)
                _kiwiPool.Enqueue(new SharpKiwi(_modelPath));

            // lexicon 경로: appsettings.json -> "Scoring:LexiconPath"
            _lexiconPath = cfg["Scoring:LexiconPath"];
            if (string.IsNullOrWhiteSpace(_lexiconPath))
            {
                // 프로젝트 루트/실행 폴더에 있으면 자동 탐색
                _lexiconPath = Path.Combine(env.ContentRootPath, "data/lexicon.jsonl");
            }

            _pendingPath = cfg["Scoring:PendingPath"];
            if (string.IsNullOrWhiteSpace(_pendingPath))
            {
                _pendingPath = Path.Combine(env.ContentRootPath, "data/lexicon_candidates.jsonl");
            }

            _protectedPath = cfg["Scoring:ProtectedPath"];
            if (string.IsNullOrWhiteSpace(_protectedPath))
            {
                _protectedPath = Path.Combine(env.ContentRootPath, "data/protected_terms.jsonl");
            }

            // 후보 캐시 로드
            LoadPendingCache(_pendingPath);

            _lexicon = LoadLexicon(_lexiconPath);
            // 유사도 검색용 인덱스 빌드
            foreach (var e in _lexicon.Values)
            {
                if (!_lexByPos.TryGetValue(e.pos, out var list))
                    _lexByPos[e.pos] = list = new List<LexEntry>();
                list.Add(e);
                _lexAll.Add(e);
            }
            _lemmaFallback = BuildLemmaFallback(_lexicon);

            LoadProtectedTermsAndScores(_protectedPath);
            ApplyProtectedScoresToLexicon();

            _combos = DefaultCombos();
            log.LogInformation("ScoringService ready. lexicon={count}", _lexicon.Count);
            log.LogInformation("protected terms={count}", _protectedTerms.Count);
        }

        private static readonly HashSet<string> KEEP_POS = new(StringComparer.Ordinal)
        {
            "NNG","NNP","NNB","NP",
            "VV","VA",
            "MM",
            "MAG","MAJ",
            "EF",
            "JKV","JKG","JC","JKB",
            "IC",
            "XR",
            "SL","SH"
            // "ETM"  // 필요 시 활성화
        };

        // 내부 유틸: 대여/반납
        private SharpKiwi AcquireKiwi()
        {
            _permits.Wait();                // 동시성 상한 제어(동기 Wait)
            if (_kiwiPool.TryDequeue(out var k))
                return k;

            // 이론상 도달 X(permit ≤ queue). 방어적 코드:
            try { return new SharpKiwi(_modelPath); }
            catch { _permits.Release(); throw; }
        }

        private void ReleaseKiwi(SharpKiwi k)
        {
            _kiwiPool.Enqueue(k);
            _permits.Release();
        }

        public List<Token> Tokenize(string text)
        {
            var output = new List<Token>();
            if (string.IsNullOrWhiteSpace(text)) return output;

            // 0) 보호 구문을 먼저 토큰으로 고정하고, 나머지는 CHUNK로 둡니다.
            var precut = PrecutProtectedPhrases(text);

            var kiwi = AcquireKiwi();
            try
            {
                foreach (var seg in precut)
                {
                    if (seg.pos == CHUNK)
                    {
                        var results = kiwi.Analyze(seg.lemma);
                        if (results != null && results.Length > 0 && results[0].morphs != null)
                        {
                            foreach (var m in results[0].morphs)
                            {
                                if (!KEEP_POS.Contains(m.tag)) continue;
                                output.Add(new Token { lemma = m.form, pos = m.tag });
                            }
                        }
                    }
                    else
                    {
                        // 보호 구문은 이미 한 토큰으로 고정됨
                        output.Add(seg);
                    }
                }

                return output;
            }
            finally
            {
                ReleaseKiwi(kiwi);
            }
        }


        public ScoreResult ComputeScore(List<Token> tokens)
        {
            var N = tokens.Count;
            var perToken = new List<PerToken>(N);
            var validFlags = new List<bool>(N);
            var tokenTags = new List<List<string>>(N);

            double baseRaw = 0;
            var baseContrib = new int[N];

            for (int i = 0; i < N; i++)
            {
                var tok = tokens[i];
                var e = Lookup(tok.lemma, tok.pos);
                if (e == null) TryAddCandidate(tok.lemma, tok.pos);
                var baseScore = e?.base_score ?? 0;
                var tags = e?.style_tags ?? new List<string>();
                var valid = IsValidToken(baseScore, tags);

                perToken.Add(new PerToken(tok.lemma, tok.pos, baseScore, tags, valid));
                tokenTags.Add(tags);
                validFlags.Add(valid);

                baseContrib[i] = valid ? baseScore : 0;
                if (valid) baseRaw += baseScore;
            }

            // 명사 반복
            ApplyNounRepetitionRule(tokens, validFlags, baseContrib, ref baseRaw);
            // 형용사 반복
            ApplyAdjRepetitionRule(tokens, validFlags, baseContrib, ref baseRaw);
            // 부사 반복
            ApplyAdvRepetitionRule(tokens, validFlags, baseContrib, ref baseRaw);

            double Base = N > 0 ? baseRaw / N : 0.0;

            // 동일 태그 반복 보너스
            var tagCounts = new Dictionary<string, int>();
            foreach (var tags in tokenTags)
            {
                foreach (var tg in tags.Distinct())
                    tagCounts[tg] = tagCounts.TryGetValue(tg, out var k) ? k + 1 : 1;
            }

            double S_same = 0.0;
            var sameDetails = new List<SameDetail>();
            foreach (var kv in tagCounts.OrderByDescending(kv => kv.Value))
            {
                var bonus = SameTagBonus(kv.Value, _sameAlpha, _sameBeta, _sameCapK);
                if (bonus > 0)
                {
                    S_same += bonus;
                    sameDetails.Add(new SameDetail(kv.Key, kv.Value, bonus));
                }
            }

            // 교차 태그 시너지
            var tagPos = new Dictionary<string, List<int>>();
            for (int idx = 0; idx < tokenTags.Count; idx++)
            {
                foreach (var tg in tokenTags[idx].Distinct())
                {
                    if (!tagPos.TryGetValue(tg, out var list)) tagPos[tg] = list = new List<int>();
                    list.Add(idx);
                }
            }

            var validIndices = new List<int>();
            for (int i = 0; i < validFlags.Count; i++) if (validFlags[i]) validIndices.Add(i);

            int ValidGap(int i, int j)
            {
                if (validIndices.Count == 0) return Math.Abs(i - j);
                var a = Math.Min(i, j);
                var b = Math.Max(i, j);
                int cnt = 0;
                foreach (var vi in validIndices)
                    if (a < vi && vi < b) cnt++;
                return cnt;
            }

            double S_cross = 0.0;
            var crossDetails = new List<CrossDetail>();

            foreach (var kv in _combos)
            {
                var ta = kv.Key.Item1; var tb = kv.Key.Item2; var s0 = kv.Value;
                if (!tagPos.TryGetValue(ta, out var apos) || !tagPos.TryGetValue(tb, out var bpos)) continue;
                apos.Sort(); bpos.Sort();
                var pairs = PickMinGapPairs(apos, bpos, _crossLimit);
                foreach (var p in pairs)
                {
                    int i = p.i, j = p.j, abs_gap = p.gap;
                    int gap_v = ValidGap(i, j);
                    double w = ExpDecay(gap_v, _lambda, _maxGap);
                    double add = s0 * w;
                    if (add > 0)
                    {
                        S_cross += add;
                        crossDetails.Add(new CrossDetail([ta, tb], i, j, abs_gap, gap_v, w, s0, add));
                    }
                }
            }

            double S = S_same + S_cross;
            double cap = Base * _synergyCapRatio;
            double S_capped = Math.Min(S, cap);
            double total = Base + S_capped;

            return new ScoreResult(
                N: N,
                base_raw: baseRaw,
                Base: Base,
                S_same: S_same,
                S_cross: S_cross,
                S: S,
                cap: cap,
                S_capped: S_capped,
                Score: total < 0 ? 0 : total,
                same_details: sameDetails,
                cross_details: crossDetails,
                per_token: perToken
            );
        }

        private void ApplyProtectedScoresToLexicon()
        {
            if (_protectedLexicon.Count == 0) return;

            foreach (var kv in _protectedLexicon)
            {
                var key = kv.Key;           // (lemma, pos)
                var entry = kv.Value;       // LexEntry

                _lexicon[key] = entry;      // 본 사전 메모리에 주입

                // 인덱스 갱신
                if (!_lexByPos.TryGetValue(entry.pos, out var list))
                    _lexByPos[entry.pos] = list = new List<LexEntry>();
                // 기존 동일 lemma/pos가 리스트에 있었다면 교체
                var idx = list.FindIndex(e => e.lemma == entry.lemma && e.pos == entry.pos);
                if (idx >= 0) list[idx] = entry; else list.Add(entry);

                // 전체 풀에도 교체
                var allIdx = _lexAll.FindIndex(e => e.lemma == entry.lemma && e.pos == entry.pos);
                if (allIdx >= 0) _lexAll[allIdx] = entry; else _lexAll.Add(entry);

                // 폴백(lemma 최고 점수 유지) 갱신
                if (!_lemmaFallback.TryGetValue(entry.lemma, out var prev) || prev.base_score < entry.base_score)
                    _lemmaFallback[entry.lemma] = entry;
            }
        }

        // 원문에서 보호 구문 먼저 떼어내기
        private List<Token> PrecutProtectedPhrases(string text)
        {
            var outList = new List<Token>();
            if (string.IsNullOrEmpty(text) || _protectedTerms.Count == 0)
            {
                outList.Add(new Token { lemma = text ?? string.Empty, pos = CHUNK });
                return outList;
            }

            // 긴 것 우선 그리디 매칭
            var terms = _protectedTerms.Keys.OrderByDescending(s => s.Length).ToList();
            int i = 0;
            var sb = new StringBuilder();

            while (i < text.Length)
            {
                bool matched = false;
                foreach (var term in terms)
                {
                    int len = term.Length;
                    if (i + len > text.Length) continue;
                    if (string.CompareOrdinal(text, i, term, 0, len) == 0)
                    {
                        // 직전 RAW 플러시
                        if (sb.Length > 0)
                        {
                            outList.Add(new Token { lemma = sb.ToString(), pos = CHUNK });
                            sb.Clear();
                        }
                        var pos = _protectedTerms[term] ?? "NNP";
                        outList.Add(new Token { lemma = term, pos = pos }); // 보호 구문은 즉시 토큰
                        i += len;
                        matched = true;
                        break;
                    }
                }
                if (!matched)
                {
                    sb.Append(text[i]);
                    i++;
                }
            }
            if (sb.Length > 0)
                outList.Add(new Token { lemma = sb.ToString(), pos = CHUNK });

            return outList;
        }

        private LexEntry? Lookup(string lemma, string pos)
        {
            // 0) 캐시
            if (_fuzzyCache.TryGetValue((lemma, pos), out var cached) && cached != null)
                return cached;

            // 1) 정확 매칭
            if (_lexicon.TryGetValue((lemma, pos), out var eExact))
            {
                _fuzzyCache[(lemma, pos)] = eExact;
                return eExact;
            }

            // 2) 같은 POS 내 유사도 검색
            if (_lexByPos.TryGetValue(pos, out var samePosPool))
            {
                var eFuzzyPos = FuzzyFind(lemma, samePosPool, _simThreshPrimaryPos);
                if (eFuzzyPos != null)
                {
                    _fuzzyCache[(lemma, pos)] = eFuzzyPos;
                    return eFuzzyPos;
                }
            }

            // 3) 기존 lemma 폴백 (POS 무시 고득점 우선 등록)
            //if (_lemmaFallback.TryGetValue(lemma, out var fb))
            //{
            //    _fuzzyCache[(lemma, pos)] = fb;
            //    return fb;
            //}

            // 4) 전 POS 유사도 검색(더 엄격)
            //var eFuzzyAny = FuzzyFind(lemma, _lexAll, _simThreshAnyPos);
            //if (eFuzzyAny != null)
            //    _fuzzyCache[(lemma, pos)] = eFuzzyAny;
            
            return null;
        }

        // 미등재 토큰 후보 사전에 1회 등록
        private void TryAddCandidate(string lemma, string pos)
        {
            // 이미 본사전에 있거나 후보에 있으면 스킵
            if (_lexicon.ContainsKey((lemma, pos)) || _pendingCache.Contains((lemma, pos))) return;

            lock (_ioLock)
            {
                if (_pendingCache.Contains((lemma, pos))) return;

                var obj = new CandidateToken(
                    lemma: lemma,
                    pos: pos,
                    base_score: 0,
                    style_tags: new List<string>(),
                    style_weights: new Dictionary<string, double>()
                );

                var json = JsonSerializer.Serialize(obj, JsonOpts);
                File.AppendAllText(_pendingPath, json + Environment.NewLine);
                _pendingCache.Add((lemma, pos));
            }
        }

        // 후보 사전에서 점수, 태그 확정하여 본 사전에 반영
        public int PromoteAllCandidate()
        {
            if (!File.Exists(_pendingPath)) return 0;

            lock (_ioLock)
            {
                var lines = File.ReadAllLines(_pendingPath);
                var keep = new List<string>();
                var promoted = 0;

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        using var doc = JsonDocument.Parse(line);
                        var root = doc.RootElement;

                        // updated 플래그 확인
                        bool isUpdated = root.TryGetProperty("updated", out var upd) &&
                                         upd.GetBoolean();
                        if (!isUpdated)
                        {
                            keep.Add(line);
                            continue;
                        }

                        var lemma = root.GetProperty("lemma").GetString()!;
                        var pos = root.GetProperty("pos").GetString()!;
                        int baseScore = root.TryGetProperty("base_score", out var bs) ? bs.GetInt32() : 0;
                        var tags = root.TryGetProperty("style_tags", out var st)
                            ? st.EnumerateArray().Select(e => e.GetString()!).Where(s => s != null).ToList()
                            : new List<string>();
                        var weights = root.TryGetProperty("style_weights", out var sw)
                            ? sw.EnumerateObject().ToDictionary(pv => pv.Name, pv => pv.Value.GetDouble())
                            : new Dictionary<string, double>();

                        // 본 사전에 append
                        var entryLine = JsonSerializer.Serialize(
                            new LexEntry(
                            lemma: lemma,
                            pos: pos,
                            base_score: baseScore,
                            style_tags: tags,
                            style_weights: weights
                        ), JsonOpts);
                        File.AppendAllText(_lexiconPath, entryLine + Environment.NewLine);

                        // 메모리 반영
                        var entry = new LexEntry(lemma, pos, baseScore, tags, weights);
                        _lexicon[(lemma, pos)] = entry;
                        if (!_lemmaFallback.TryGetValue(lemma, out var prev) || prev.base_score < baseScore)
                            _lemmaFallback[lemma] = entry;

                        _pendingCache.Remove((lemma, pos));
                        promoted++;
                    }
                    catch
                    {
                        keep.Add(line); // 파싱 실패 등은 보존
                    }
                }

                File.WriteAllLines(_pendingPath, keep);
                return promoted;
            }
        }

        // 후보 사전
        public PagedResult<CandidateToken> GetPendingCandidates(
            bool? updatedOnly = null, string? query = null, int skip = 0, int take = 100)
        {
            var list = new List<CandidateToken>();
            if (File.Exists(_pendingPath))
            {
                foreach (var line in File.ReadLines(_pendingPath))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        using var doc = JsonDocument.Parse(line);
                        var root = doc.RootElement;

                        var lemma = root.GetProperty("lemma").GetString()!;
                        var pos = root.GetProperty("pos").GetString()!;

                        int baseScore = root.TryGetProperty("base_score", out var bs) ? bs.GetInt32() : 0;
                        var tags = root.TryGetProperty("style_tags", out var st)
                            ? st.EnumerateArray().Select(e => e.GetString()!).Where(s => s != null).ToList()
                            : new List<string>();
                        var weights = root.TryGetProperty("style_weights", out var sw)
                            ? sw.EnumerateObject().ToDictionary(pv => pv.Name, pv => pv.Value.GetDouble())
                            : new Dictionary<string, double>();

                        bool updated = root.TryGetProperty("updated", out var upd) &&
                                       upd.GetBoolean();

                        var dto = new CandidateToken(lemma, pos, baseScore, tags, weights);
                        dto.updated = updated;
                        list.Add(dto);
                    }
                    catch { }
                }
            }
            // 필터/검색
            IEnumerable<CandidateToken> q = list;
            if (updatedOnly == true) q = q.Where(x => x.updated);
            if (!string.IsNullOrWhiteSpace(query))
            {
                var lower = query.ToLowerInvariant();
                q = q.Where(x =>
                    (x.lemma ?? string.Empty).ToLowerInvariant().Contains(lower) ||
                    (x.pos ?? string.Empty).ToLowerInvariant().Contains(lower));
            }

            var total = q.Count();
            var items = q.Skip(skip).Take(take).ToList();
            return new PagedResult<CandidateToken>(total, items);
        }

        // 후보 사전 업데이트
        public bool UpdateCandidate(
            string lemma, string pos,
            int? baseScore = null,
            IEnumerable<string>? styleTags = null,
            Dictionary<string, double>? styleWeights = null)
        {
            if (!File.Exists(_pendingPath)) return false;

            lock (_ioLock)
            {
                var lines = File.ReadAllLines(_pendingPath);
                bool updated = false;

                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    try
                    {
                        using var doc = JsonDocument.Parse(line);
                        var root = doc.RootElement;

                        var l = root.TryGetProperty("lemma", out var lp) ? lp.GetString() : null;
                        var p = root.TryGetProperty("pos", out var pp) ? pp.GetString() : null;
                        if (!string.Equals(l, lemma, StringComparison.Ordinal)
                            || !string.Equals(p, pos, StringComparison.Ordinal))
                            continue;

                        // 기존값 읽기
                        var curBase = root.TryGetProperty("base_score", out var bs) ? bs.GetInt32() : 0;
                        var curTags = root.TryGetProperty("style_tags", out var st)
                            ? st.EnumerateArray().Select(e => e.GetString()!).Where(s => s != null).ToList()
                            : new List<string>();
                        var curWeights = root.TryGetProperty("style_weights", out var sw)
                            ? sw.EnumerateObject().ToDictionary(pv => pv.Name, pv => pv.Value.GetDouble())
                            : new Dictionary<string, double>();

                        var updateCandidate = new CandidateToken(
                            lemma: lemma,
                            pos: pos,
                            base_score: baseScore ?? curBase,
                            style_tags: styleTags?.ToList() ?? curTags,
                            style_weights: styleWeights ?? curWeights
                        );
                        updateCandidate.updated = true;

                        // 덮어쓰기
                        var newLine = JsonSerializer.Serialize(updateCandidate, JsonOpts);
                        lines[i] = newLine;
                        updated = true;
                        break;
                    }
                    catch { }
                }

                if (updated) File.WriteAllLines(_pendingPath, lines);
                return updated;
            }
        }

        // 본 사전 조회
        public PagedResult<LexEntry> GetLexiconEntries(string? query = null, int skip = 0, int take = 100)
        {
            IEnumerable<KeyValuePair<(string lemma, string pos), LexEntry>> q = _lexicon;

            if (!string.IsNullOrWhiteSpace(query))
            {
                var lower = query.ToLowerInvariant();
                q = q.Where(kv =>
                    kv.Key.lemma.ToLowerInvariant().Contains(lower) ||
                    kv.Key.pos.ToLowerInvariant().Contains(lower) ||
                    (kv.Value.style_tags?.Any(t => t.ToLowerInvariant().Contains(lower)) ?? false));
            }

            var total = q.Count();
            var items = q
                .OrderBy(kv => kv.Key.lemma, StringComparer.Ordinal)
                .ThenBy(kv => kv.Key.pos, StringComparer.Ordinal)
                .Skip(skip)
                .Take(take)
                .Select(kv => new LexEntry(
                    kv.Key.lemma,
                    kv.Key.pos,
                    kv.Value.base_score,
                    kv.Value.style_tags?.ToList() ?? new List<string>(),
                    kv.Value.style_weights ?? new Dictionary<string, double>()))
                .ToList();

            return new PagedResult<LexEntry>(total, items);
        }

        // 본 사전 업데이트
        public bool UpdateLexiconEntry(LexiconUpdateRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.lemma) || string.IsNullOrWhiteSpace(req.pos))
                return false;

            lock (_ioLock)
            {
                var lineNew = JsonSerializer.Serialize(new
                {
                    lemma = req.lemma,
                    pos = req.pos,
                    base_score = req.base_score,
                    style_tags = req.style_tags ?? new List<string>(),
                    style_weights = req.style_weights ?? new Dictionary<string, double>()
                }, JsonOpts);

                AppendJsonlLine(_lexiconPath, lineNew);       // ★ append-only

                // 메모리 재구성(본 사전은 전체 재로딩 + 인덱스 재빌드가 안전)
                ReloadLexiconFromFile();
                // 보호 구문 점수는 본 사전을 덮어쓸 수 있으므로 다시 주입
                LoadProtectedTermsAndScores(_protectedPath);
                ApplyProtectedScoresToLexicon();
                return true;
            }
        }

        private void ReloadLexiconFromFile()
        {
            // 파일 순서대로 읽으면 dict[(lemma,pos)]=entry 대입이 계속 덮어쓰므로 '마지막 라인 우선'
            var lex = LoadLexicon(_lexiconPath);

            _lexicon.Clear();
            _lexByPos.Clear();
            _lexAll.Clear();

            foreach (var kv in lex)
            {
                var e = kv.Value;
                _lexicon[kv.Key] = e;

                if (!_lexByPos.TryGetValue(e.pos, out var list))
                    _lexByPos[e.pos] = list = new List<LexEntry>();
                list.Add(e);
                _lexAll.Add(e);
            }
            var fb = BuildLemmaFallback(_lexicon);
            _lemmaFallback.Clear();
            foreach (var kv in fb) _lemmaFallback[kv.Key] = kv.Value;
        }

        public int CompactLexiconFile()
        {
            lock (_ioLock)
            {
                if (!File.Exists(_lexiconPath)) return 0;

                var lines = File.ReadAllLines(_lexiconPath);
                var lastIndex = new Dictionary<(string lemma, string pos), int>();

                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        using var doc = JsonDocument.Parse(line);
                        var root = doc.RootElement;
                        var lemma = root.TryGetProperty("lemma", out var lp) ? lp.GetString() : null;
                        var pos = root.TryGetProperty("pos", out var pp) ? pp.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(lemma) && !string.IsNullOrWhiteSpace(pos))
                            lastIndex[(lemma!, pos!)] = i; // 마지막 출현만 남김
                    }
                    catch { /* skip */ }
                }

                var keep = lastIndex.OrderBy(kv => kv.Value).Select(kv => lines[kv.Value]).ToList();
                WriteJsonlAllLinesAtomic(_lexiconPath, keep);

                // 본 사전 메모리/인덱스 재구성 + 보호 구문 재주입
                ReloadLexiconFromFile();
                LoadProtectedTermsAndScores(_protectedPath);
                ApplyProtectedScoresToLexicon();
                return keep.Count;
            }
        }

        // 보호 구문 조회
        public PagedResult<LexEntry> GetProtectedTerms(string? query = null, int skip = 0, int take = 100)
        {
            var list = new List<LexEntry>();
            if (File.Exists(_protectedPath))
            {
                foreach (var line in File.ReadLines(_protectedPath))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        using var doc = JsonDocument.Parse(line);
                        var root = doc.RootElement;

                        var term = root.TryGetProperty("lemma", out var tp) ? tp.GetString() : null;
                        var pos = root.TryGetProperty("pos", out var pp) ? pp.GetString() : "NNP";

                        int baseScore = root.TryGetProperty("base_score", out var bs) && bs.TryGetInt32(out var i) ? i : 0;
                        var tags = root.TryGetProperty("style_tags", out var st)
                            ? st.EnumerateArray().Select(e => e.GetString()!).Where(s => s != null).ToList()
                            : new List<string>();
                        var weights = root.TryGetProperty("style_weights", out var sw)
                            ? sw.EnumerateObject().ToDictionary(pv => pv.Name, pv => pv.Value.GetDouble())
                            : new Dictionary<string, double>();

                        if (!string.IsNullOrWhiteSpace(term))
                            list.Add(new LexEntry(term!, pos ?? "NNP", baseScore, tags, weights));
                    }
                    catch { /* 무시 */ }
                }
            }

            IEnumerable<LexEntry> q = list;
            if (!string.IsNullOrWhiteSpace(query))
            {
                var lower = query.ToLowerInvariant();
                q = q.Where(x =>
                    (x.lemma ?? string.Empty).ToLowerInvariant().Contains(lower) ||
                    (x.pos ?? string.Empty).ToLowerInvariant().Contains(lower) ||
                    (x.style_tags?.Any(t => t.ToLowerInvariant().Contains(lower)) ?? false));
            }

            var total = q.Count();
            var items = q.OrderBy(x => x.lemma, StringComparer.Ordinal)
                         .ThenBy(x => x.pos, StringComparer.Ordinal)
                         .Skip(skip).Take(take).ToList();
            return new PagedResult<LexEntry>(total, items);
        }

        // 보호 구문 업데이트
        public bool UpsertProtectedTerm(LexiconUpdateRequest dto)
        {
            if (string.IsNullOrWhiteSpace(dto.lemma))
                return false;

            lock (_ioLock)
            {
                var lineNew = JsonSerializer.Serialize(new
                {
                    lemma = dto.lemma,
                    pos = dto.pos,
                    base_score = dto.base_score,
                    style_tags = dto.style_tags ?? new List<string>(),
                    style_weights = dto.style_weights ?? new Dictionary<string, double>()
                }, JsonOpts);

                AppendJsonlLine(_protectedPath, lineNew); // append-only

                // 메모리 반영(보호 구문은 디스크 본사전에는 쓰지 않음)
                LoadProtectedTermsAndScores(_protectedPath);
                ApplyProtectedScoresToLexicon();
                return true;
            }
        }

        // 보호 구문 삭제
        public bool DeleteProtectedTerm(string term)
        {
            if (string.IsNullOrWhiteSpace(term)) return false;

            lock (_ioLock)
            {
                if (!File.Exists(_protectedPath)) return false;
                var lines = File.ReadAllLines(_protectedPath);
                var kept = new List<string>(lines.Length);
                var removed = false;

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        using var doc = JsonDocument.Parse(line);
                        var root = doc.RootElement;
                        var t = root.TryGetProperty("lemma", out var tp) ? tp.GetString() : null;
                        if (string.Equals(t, term, StringComparison.Ordinal))
                        {
                            removed = true;
                            continue; // drop
                        }
                    }
                    catch { /* keep on parse error */ }
                    kept.Add(line);
                }

                if (removed)
                {
                    File.WriteAllLines(_protectedPath, kept, Utf8NoBom);
                    // 메모리에서 제거 후 재주입
                    LoadProtectedTermsAndScores(_protectedPath);
                    ApplyProtectedScoresToLexicon();
                }
                return removed;
            }
        }

        public int CompactProtectedFile()
        {
            lock (_ioLock)
            {
                if (!File.Exists(_protectedPath)) return 0;

                var lines = File.ReadAllLines(_protectedPath);
                var lastIndex = new Dictionary<string, int>(StringComparer.Ordinal);

                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        using var doc = JsonDocument.Parse(line);
                        var lemma = doc.RootElement.TryGetProperty("lemma", out var lp) ? lp.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(lemma))
                            lastIndex[lemma!] = i; // 마지막 등장만 유지
                    }
                    catch { /* skip */ }
                }

                var keep = lastIndex.OrderBy(kv => kv.Value).Select(kv => lines[kv.Value]).ToList();
                WriteJsonlAllLinesAtomic(_protectedPath, keep);

                LoadProtectedTermsAndScores(_protectedPath);
                ApplyProtectedScoresToLexicon();
                return keep.Count;
            }
        }

        public (int protectedKept, int lexiconKept) CompactAll()
        {
            var a = CompactProtectedFile();
            var b = CompactLexiconFile();
            return (a, b);
        }


        private static bool IsValidToken(int baseScore, List<string> styleTags)
        => (baseScore > 0) || (styleTags.Count > 0);

        private static double SameTagBonus(int k, double alpha, double beta, int capK)
        {
            if (k <= 1) return 0;
            if (k == 2) return alpha;
            if (k == 3) return alpha + beta;
            if (k == 4) return alpha + 2 * beta;
            return alpha + 3 * beta; // k >= 5 포화
        }

        private static double ExpDecay(int gapValid, double lam, int maxGap)
        => gapValid > maxGap ? 0.0 : Math.Exp(-lam * Math.Max(0, gapValid));

        private static List<(int i, int j, int gap)> PickMinGapPairs(List<int> aPos, List<int> bPos, int limit)
        {
            int i = 0, j = 0;
            var pairs = new List<(int i, int j, int gap)>();
            var usedA = new HashSet<int>();
            var usedB = new HashSet<int>();
            while (i < aPos.Count && j < bPos.Count && pairs.Count < limit)
            {
                int ai = aPos[i], bj = bPos[j];
                int g = Math.Abs(ai - bj);
                if (!usedA.Contains(ai) && !usedB.Contains(bj))
                {
                    pairs.Add((ai, bj, g));
                    usedA.Add(ai); usedB.Add(bj);
                }
                if (ai < bj) i++; else j++;
            }
            return pairs.OrderBy(p => p.gap).Take(limit).ToList();
        }

        private static Dictionary<(string, string), double> DefaultCombos()
        {
            var dict = new Dictionary<(string, string), double>();
            void add(string a, string b, double s0)
            {
                var key = Order(a, b);
                dict[key] = s0;
            }
            add("meaning_destruction", "meaning_judgment", 0.8);
            add("elements_dark", "meaning_curse", 1.0);
            add("elements_light", "meaning_purification", 0.8);
            add("elements_water", "elements_ice", 0.6);
            add("elements_fire", "elements_wind", 0.5);
            add("elements_wind", "elements_thunder", 0.6);
            add("nature_sky", "elements_thunder", 0.5);
            add("nature_ocean", "meaning_banishment", 0.5);
            add("nature_earth", "meaning_protection", 0.6);
            add("elements_metal", "meaning_protection", 0.5);
            add("meaning_contract", "meaning_awakening", 0.5);
            add("meaning_contract", "meaning_summon", 0.5);
            add("meaning_sacrifice", "meaning_contract", 0.6);
            add("meaning_banishment", "meaning_purification", 0.7);
            add("meaning_healing", "meaning_blessing", 0.6);
            add("meaning_death", "meaning_judgment", 0.6);
            add("meaning_life", "meaning_blessing", 0.6);
            add("elements_fire", "meaning_destruction", 0.3);
            add("elements_dark", "meaning_death", 0.6);
            add("elements_light", "meaning_banishment", 0.3);
            add("nature_forest", "meaning_life", 0.4);
            return dict;

            static (string, string) Order(string a, string b)
                => string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);
        }

        // ---------- 품사 헬퍼 ----------
        private static bool IsNoun(string pos)
            => pos is "NNG" or "NNP" or "NNB" or "NP";

        private static bool IsAdj(string pos)
            => pos == "VA";

        private static bool IsAdv(string pos)
            => pos is "MAG" or "MAJ";

        private static bool IsJosa(string pos)
            => !string.IsNullOrEmpty(pos) && pos[0] == 'J';

        private static bool IsEF(string pos)
            => pos == "EF";

        // 현재 인덱스 기준 직전 형용사(VA) 반환
        private static (int idx, string lemma)? FindPrevAdj(IList<Token> tokens, int idx)
        {
            int p = idx - 1;
            if (p >= 0 && IsAdj(tokens[p].pos))
                return (p, tokens[p].lemma);
            return null;
        }

        // 현재 인덱스 기준 이후 EF(종결어미) 첫 등장 (검색 윈도 제한)
        private (int idx, string lemma)? FindNextEF(IList<Token> tokens, int idx, int window)
        {
            int limit = Math.Min(tokens.Count, idx + 1 + window);
            for (int i = idx + 1; i < limit; i++)
                if (IsEF(tokens[i].pos))
                    return (i, tokens[i].lemma);
            return null;
        }

        // =============== 규칙 1) 명사 반복 패턴 검증 ==================
        // - 같은 명사가 2회 이상 등장할 때, 다음 둘 중 하나를 만족해야 허용
        //   A) (다른 형용사 + 같은 명사) x 2   → 두 명사 각각의 "직전 형용사"가 존재하며 서로 달라야 함
        //   B) (같은 명사 + 다른 EF) x 2        → 각 명사 뒤쪽 윈도우 내 첫 EF가 존재하며 서로 달라야 함
        // - 불만족 시: "첫 등장 제외" 반복 명사들의 점수 무효 + 토큰당 패널티 부과
        private void ApplyNounRepetitionRule(
            IList<Token> tokens,
            List<bool> validFlags,
            int[] baseContrib,
            ref double baseRaw)
        {
            // lemma → 위치 목록
            var map = new Dictionary<string, List<int>>();
            for (int i = 0; i < tokens.Count; i++)
                if (IsNoun(tokens[i].pos))
                    (map.TryGetValue(tokens[i].lemma, out var list) ? list : map[tokens[i].lemma] = new()).Add(i);

            foreach (var kv in map)
            {
                var idxs = kv.Value;
                if (idxs.Count < 2) continue;

                // 두 번 이상이면 첫 두 출현 기준으로 패턴 검사
                var i1 = idxs[0];
                var i2 = idxs[1];

                bool ok = false;

                // A) 직전 형용사 비교
                var a1 = FindPrevAdj(tokens, i1);
                var a2 = FindPrevAdj(tokens, i2);
                if (a1.HasValue && a2.HasValue && !string.Equals(a1.Value.lemma, a2.Value.lemma, StringComparison.Ordinal))
                    ok = true;

                // B) 뒤쪽 다른 EF 비교
                if (!ok)
                {
                    var e1 = FindNextEF(tokens, i1, _efSearchWindow);
                    var e2 = FindNextEF(tokens, i2, _efSearchWindow);
                    if (e1.HasValue && e2.HasValue && !string.Equals(e1.Value.lemma, e2.Value.lemma, StringComparison.Ordinal))
                        ok = true;
                }

                if (!ok)
                {
                    // 첫 등장은 허용, 이후 반복분 무효 + 패널티
                    for (int k = 1; k < idxs.Count; k++)
                    {
                        int idx = idxs[k];
                        if (validFlags[idx] && baseContrib[idx] > 0)
                        {
                            baseRaw -= baseContrib[idx];      // 기여도 제거
                            baseContrib[idx] = 0;
                        }
                        validFlags[idx] = false;              // 시너지 간격 계산에서도 제외
                        baseRaw -= _penaltyNounInvalid;       // 패널티
                    }
                }
            }
        }

        // =============== 규칙 2) 형용사 반복 패턴 검증 ==================
        // - 같은 형용사가 2회 이상이면 "(같은 형용사 + 서로 '다른 조사')" 패턴 필요
        //   → 각 출현 직후 토큰이 조사(J*)인지 확인하고, 두 조사 lemma가 달라야 함
        // - 불만족 시: 해당 형용사 lemma 전체 "점수 무효" (기여도 0) 처리
        // - 또한 같은 형용사가 4개 이상이면 '4개 초과분' 개수만큼 추가 패널티
        private void ApplyAdjRepetitionRule(
            IList<Token> tokens,
            List<bool> validFlags,
            int[] baseContrib,
            ref double baseRaw)
        {
            var map = new Dictionary<string, List<int>>();
            for (int i = 0; i < tokens.Count; i++)
                if (IsAdj(tokens[i].pos))
                    (map.TryGetValue(tokens[i].lemma, out var list) ? list : map[tokens[i].lemma] = new()).Add(i);

            foreach (var kv in map)
            {
                var idxs = kv.Value;
                if (idxs.Count == 0) continue;

                bool ok = true;
                if (idxs.Count >= 2)
                {
                    // 첫 두 출현 기준 조사 비교
                    bool HasDiffJosa(int idx)
                    {
                        int nxt = idx + 1;
                        return nxt < tokens.Count && IsJosa(tokens[nxt].pos);
                    }

                    string? j1 = HasDiffJosa(idxs[0]) ? tokens[idxs[0] + 1].lemma : null;
                    string? j2 = HasDiffJosa(idxs[1]) ? tokens[idxs[1] + 1].lemma : null;

                    ok = (j1 != null && j2 != null && !string.Equals(j1, j2, StringComparison.Ordinal));
                }

                if (!ok)
                {
                    // 이 형용사 lemma의 모든 기여도 무효
                    foreach (var idx in idxs)
                    {
                        if (validFlags[idx] && baseContrib[idx] > 0)
                        {
                            baseRaw -= baseContrib[idx];
                            baseContrib[idx] = 0;
                        }
                        validFlags[idx] = false;
                        baseRaw -= _penaltyAdjInvalid;
                    }
                }

                // 4개 이상 반복 → 초과 개수만큼 패널티
                if (idxs.Count >= 5)          // "4개 이상 반복되면" → 5번째부터 초과
                {
                    int excess = idxs.Count - 4;
                    baseRaw -= _penaltyAdjRepeatUnit * excess;
                }
            }
        }

        // =============== 규칙 3) 부사 반복 처리 ==================
        // - 같은 부사(MAG/MAJ)는 4개까지 점수 인정
        // - 5번째부터: 해당 토큰 점수 무효 + 초과 1개당 패널티
        private void ApplyAdvRepetitionRule(
            IList<Token> tokens,
            List<bool> validFlags,
            int[] baseContrib,
            ref double baseRaw)
        {
            var map = new Dictionary<string, List<int>>();
            for (int i = 0; i < tokens.Count; i++)
                if (IsAdv(tokens[i].pos))
                    (map.TryGetValue(tokens[i].lemma, out var list) ? list : map[tokens[i].lemma] = new()).Add(i);

            foreach (var kv in map)
            {
                var idxs = kv.Value;
                if (idxs.Count <= 4) continue;

                for (int k = 4; k < idxs.Count; k++) // 5번째부터
                {
                    int idx = idxs[k];
                    if (validFlags[idx] && baseContrib[idx] > 0)
                    {
                        baseRaw -= baseContrib[idx];
                        baseContrib[idx] = 0;
                    }
                    validFlags[idx] = false;
                    baseRaw -= _penaltyAdvExcessUnit;
                }
            }
        }

        /// <summary>
        /// Quickenshtein 기반 퍼지 검색:
        /// - 후보 풀을 스캔하며 정규화된 Levenshtein 유사도(0~1)를 계산
        /// - 최상 유사도가 threshold 이상이면 채택
        /// - 동률 시 base_score가 높은 항목을 살짝 가산해 랭킹 안정화
        /// </summary>
        private static LexEntry? FuzzyFind(string queryLemma, IList<LexEntry> pool, double threshold)
        {
            if (pool == null || pool.Count == 0) return null;

            LexEntry? best = null;
            double bestScore = 0.0;

            foreach (var cand in pool)
            {
                // 빠른 가드(길이 차 지나침 방지 - 선택)
                int maxLen = Math.Max(queryLemma.Length, cand.lemma.Length);
                if (maxLen >= 6 && Math.Abs(queryLemma.Length - cand.lemma.Length) > maxLen / 2)
                    continue;

                // 정규화 Levenshtein 유사도
                int d = Levenshtein.GetDistance(queryLemma, cand.lemma);
                double sim = 1.0 - (double)d / Math.Max(queryLemma.Length, cand.lemma.Length);

                // 미세 재랭킹: base_score 큰 항목에 +ε
                // (임의 가중치이므로 필요 없으면 제거 가능)
                double rerank = sim + Math.Min(Math.Max(cand.base_score, 0.0), 1.0) * 0.02;

                if (rerank > bestScore)
                {
                    bestScore = rerank;
                    best = cand;
                }
            }

            if (best != null)
            {
                // 최종 검증: 순수 유사도가 임계 이상인지 확인
                int d = Levenshtein.GetDistance(queryLemma, best.lemma);
                double pureSim = 1.0 - (double)d / Math.Max(queryLemma.Length, best.lemma.Length);
                if (pureSim >= threshold) return best;
            }
            return null;
        }

        private static Dictionary<(string, string), LexEntry> LoadLexicon(string path)
        {
            var dict = new Dictionary<(string, string), LexEntry>();
            if (!File.Exists(path)) return dict;

            foreach (var line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var bytes = System.Text.Encoding.UTF8.GetBytes(line);
                var reader = new Utf8JsonReader(bytes);

                string? lemma = null, pos = null;
                int baseScore = 0;
                List<string>? styleTags = null;
                Dictionary<string, double>? styleWeights = null;

                while (reader.Read())
                {
                    if (reader.TokenType == JsonTokenType.PropertyName)
                    {
                        string prop = reader.GetString()!;
                        reader.Read(); // 값으로 이동

                        switch (prop)
                        {
                            case "lemma":
                                lemma = reader.GetString();
                                break;
                            case "pos":
                                pos = reader.GetString();
                                break;
                            case "base_score":
                                if (reader.TryGetInt32(out var d)) baseScore = d;
                                break;
                            case "style_tags":
                                if (reader.TokenType == JsonTokenType.StartArray)
                                {
                                    styleTags = new List<string>();
                                    while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                                        styleTags.Add(reader.GetString()!);
                                }
                                break;
                            case "style_weights":
                                if (reader.TokenType == JsonTokenType.StartObject)
                                {
                                    styleWeights = new Dictionary<string, double>();
                                    while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                                    {
                                        if (reader.TokenType == JsonTokenType.PropertyName)
                                        {
                                            var key = reader.GetString()!;
                                            reader.Read();
                                            if (reader.TryGetDouble(out var v))
                                                styleWeights[key] = v;
                                        }
                                    }
                                }
                                break;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(lemma) && !string.IsNullOrEmpty(pos))
                {
                    var entry = new LexEntry(
                        lemma, pos, baseScore,
                        styleTags ?? new List<string>(),
                        styleWeights ?? new Dictionary<string, double>()
                    );
                    dict[(lemma, pos)] = entry;
                }
            }

            return dict;
        }

        private void LoadPendingCache(string path)
        {
            if (!File.Exists(path)) return;
            foreach (var line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    if (doc.RootElement.TryGetProperty("lemma", out var lprop) &&
                        doc.RootElement.TryGetProperty("pos", out var pprop))
                    {
                        var lemma = lprop.GetString();
                        var pos = pprop.GetString();
                        if (!string.IsNullOrEmpty(lemma) && !string.IsNullOrEmpty(pos))
                            _pendingCache.Add((lemma!, pos!));
                    }
                }
                catch { }
            }
        }

        private void LoadProtectedTermsAndScores(string path)
        {
            _protectedTerms.Clear();
            _protectedLexicon.Clear();

            if (!File.Exists(path)) return;

            foreach (var line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    var root = doc.RootElement;

                    var term = root.TryGetProperty("lemma", out var t) ? t.GetString() : null;
                    if (string.IsNullOrWhiteSpace(term)) continue;

                    string pos = root.TryGetProperty("pos", out var p) ? (p.GetString() ?? "NNP") : "NNP";
                    _protectedTerms[term!] = pos; // 토큰화용

                    // 점수/태그가 있으면 _protectedLexicon에 저장
                    int baseScore = root.TryGetProperty("base_score", out var bs) ? (bs.TryGetInt32(out var i) ? i : 0) : 0;

                    var tags = root.TryGetProperty("style_tags", out var st)
                        ? st.EnumerateArray().Select(e => e.GetString()!).Where(s => s != null).ToList()
                        : new List<string>();

                    var weights = root.TryGetProperty("style_weights", out var sw)
                        ? sw.EnumerateObject().ToDictionary(pv => pv.Name, pv => pv.Value.GetDouble())
                        : new Dictionary<string, double>();

                    // 점수 항목이 하나라도 있으면 등록
                    if (baseScore != 0 || tags.Count > 0 || weights.Count > 0)
                    {
                        _protectedLexicon[(term!, pos)] = new LexEntry(term!, pos, baseScore, tags, weights);
                    }
                }
                catch { }
            }
        }


        private static Dictionary<string, LexEntry> BuildLemmaFallback(Dictionary<(string, string), LexEntry> lex)
        {
            var outDict = new Dictionary<string, LexEntry>();
            foreach (var kv in lex)
            {
                var lemma = kv.Key.Item1;
                var entry = kv.Value;
                if (!outDict.TryGetValue(lemma, out var prev) || entry.base_score > prev.base_score)
                    outDict[lemma] = entry;
            }
            return outDict;
        }

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static void AppendJsonlLine(string path, string line)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, line + Environment.NewLine, Utf8NoBom);
        }

        private static void WriteJsonlAllLinesAtomic(string path, IEnumerable<string> lines)
        {
            var dir = Path.GetDirectoryName(path)!;
            Directory.CreateDirectory(dir);
            var tmp = Path.Combine(dir, Path.GetRandomFileName());

            // EOF 개행 보장
            var content = string.Join(Environment.NewLine, lines);
            if (!content.EndsWith(Environment.NewLine, StringComparison.Ordinal))
                content += Environment.NewLine;

            File.WriteAllText(tmp, content, Utf8NoBom);
            File.Replace(tmp, path, null);
        }
    }
}