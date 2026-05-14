using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using System.Collections;

namespace Starter.ThirdPersonCharacter
{
    public class DuelManager : NetworkBehaviour
    {
        // Networked properties
        [Networked] public float CurrentHp { get; set; }
        [Networked] public float CurrentMana { get; set; }
        [Networked] public NetworkBool IsCasting { get; set; }
        [Networked] private TickTimer CastTimer { get; set; }
        [Networked] private NetworkBool IsGameOver { get; set; }
        [Networked] public NetworkBool IsDead { get; private set; }

        // 게임 메커니즘 상태
        [Networked] public float DefenseShield { get; set; } = 0f;        // 방어막 (데미지 흡수)
        [Networked] public float DamageMultiplier { get; set; } = 1f;     // 데미지 배율 (버프)
        [Networked] public TickTimer DefenseTimer { get; set; }          // 방어 지속시간
        [Networked] public TickTimer BuffTimer { get; set; }             // 버프 지속시간
        [Networked] public TickTimer HealTimer { get; set; }             // 힐(재생) 지속시간
        [Networked] public float PendingHealAmount { get; set; }         // 남은 힐량
        [Networked] public float HealRatePerSecond { get; set; }         // 초당 힐량

        // Constants - moved to GameConstants class
        private const float maxHp = GameConstants.MAX_HP;
        private const float maxMana = GameConstants.MAX_MANA;
        private const float maxCastTime = GameConstants.MAX_CAST_TIME;
        private const float manaCostPerSecond = GameConstants.MANA_COST_PER_SECOND;
        [SerializeField] private float manaRegenPerSecond = 1f; // 마나 회복 속도 (초당 1)
        private const float healOverTimeDuration = 10f; // 힐 연출 및 회복 기간

        [Header("PTT Integration")]
        [SerializeField] private bool enableSTTIntegration = true;

        [Header("Effect Integration")]
        [SerializeField] private MagicEffectDatabase effectDatabase;

        [SerializeField] private float spawnDistance = 1.5f;
        [SerializeField] private float heightOffset = 1f;
        [SerializeField] float initialScale = 0.2f;

        private BaseEffect currentEffect;

        // STT 전용 이펙트 관리 (move effect와 분리)
        private BaseEffect currentSTTEffect;
        private int sttEffectCastId;
        private SimplifiedSTTClient simplifiedSTTClient;

        // 지속 이펙트 관리
        private GameObject currentBuffEffect;   // 현재 버프 이펙트
        private GameObject currentDefenseEffect; // 현재 방어 이펙트

        // STT 데이터 수집 변수들 (주문 완료 시 사용)
        private STTSimpleResponse collectedSimpleResponse; // 새로운 간소화된 응답
        private bool hasCollectedSTTData = false;
        private bool isWaitingForSTTData = false; // STT 응답 대기 상태
        private float sttWaitStartTime = 0f; // STT 응답 대기 시작 시간
        private const float STT_WAIT_TIMEOUT = 5f; // 5초 대기 타임아웃

        /// <summary>
        /// 수집된 STT 데이터 초기화
        /// </summary>
        private void ClearCollectedSTTData()
        {
            collectedSimpleResponse = null; // 새로운 간소화된 응답 초기화
            hasCollectedSTTData = false;
            isWaitingForSTTData = false;
            sttWaitStartTime = 0f;
            STTLogger.Info(STTLogger.LogCategory.Integration, "🧹 STT 데이터 수집 초기화");
        }

        /// <summary>
        /// Update에서 호출되는 STT 응답 타임아웃 체크 (비활성화됨 - SimplifiedSTTClient는 즉시 응답)
        /// </summary>
        private void CheckSTTResponseTimeout()
        {
            // SimplifiedSTTClient는 즉시 응답을 보내므로 타임아웃 체크 비활성화
            // STT 응답은 HandleSTTSimpleResponse에서 즉시 처리됨
            return;
        }

        /// <summary>
        /// 수집된 STT 데이터로 마법 생성 및 발사
        /// </summary>
        private void CreateAndLaunchCollectedSTTMagic()
        {
            // DuelManager 발사 진입 로그
            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"[DuelManager] CreateAndLaunchCollectedSTTMagic() 진입 at t={Time.time:F3}, SimTime={Runner.SimulationTime:F3}");

            if (!hasCollectedSTTData)
            {
                // STT 데이터가 없으면 기본 magic 이펙트 발사
                STTLogger.Warning(STTLogger.LogCategory.Integration, "수집된 STT 데이터 없음 - 기본 magic 이펙트 발사");
                CreateSpellEffect(); // 기본 magic 이펙트
                Rpc_CastEffectForAll(true);
                currentEffect = null;
                return;
            }

            // 1. 새로운 간소화된 STT 응답 우선 처리
            if (collectedSimpleResponse != null)
            {
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"[DuelManager] Launch using SimpleResponse, action={collectedSimpleResponse.action}, attr={collectedSimpleResponse.attr}, effectType={collectedSimpleResponse.GetEffectType()}");
                CreateMagicFromSimpleResponse(collectedSimpleResponse);
                ClearCollectedSTTData(); // 사용 후 데이터 정리
                return;
            }



            // 2. STT 데이터가 없는 경우 기본 이펙트 발사
            STTLogger.Warning(STTLogger.LogCategory.Integration, "STT 데이터 없음 - 기본 이펙트 발사");
            CreateSpellEffect();
            Rpc_CastEffectForAll(true);
            currentEffect = null;
            ClearCollectedSTTData();
        }

        /// <summary>
        /// 새로운 간소화된 STT 응답으로 마법 생성 (최우선)
        /// </summary>
        private void CreateMagicFromSimpleResponse(STTSimpleResponse response)
        {
            var effectType = response.GetEffectType();
            var effectMultiplier = response.GetEffectMultiplier();

            string actionType = response.action;
            string attrType = response.attr;

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"🎯 간소화된 STT 응답 기반 마법 생성: {actionType}:{attrType} [점수:{response.score:F1}, 등급:{effectType}, 배율:{effectMultiplier:F1}x]");

            // attack + none 조합은 실패로 처리
            if (actionType.ToLower() == "attack" && attrType.ToLower() == "none")
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "🚫 attack + none 조합 감지 - 실패 처리");
                CreateAndLaunchFailureEffect(false); // 일반 실패로 처리
                return;
            }

            // 이펙트 생성
            CreateSpellEffectByAction(actionType, attrType, effectType, effectMultiplier);

            // 즉시 발사
            Rpc_CastEffectForAll(true);
            currentEffect = null;
        }





        public DuelManager Opponent { get; set; }

        public override void Spawned()
        {
            if (Object.HasInputAuthority)
            {
                // UIManager가 준비될 때까지 잠시 기다렸다가 UI를 설정합니다.
                StartCoroutine(SetupUIFromManager());

                // STT 클라이언트 Scene에서 찾기 - 새로운 SimplifiedSTTClient 우선 검색
                if (enableSTTIntegration)
                {
                    // 1. 새로운 SimplifiedSTTClient 찾기 시도
                    simplifiedSTTClient = FindFirstObjectByType<SimplifiedSTTClient>();
                    if (simplifiedSTTClient != null)
                    {
                        simplifiedSTTClient.OnSTTResponseReceived += HandleSTTSimpleResponse;
                        STTLogger.Info(STTLogger.LogCategory.Integration, "✅ SimplifiedSTTClient 연결 완료 - 새로운 STT 시스템 사용");
                    }
                    else
                    {
                        STTLogger.Warning(STTLogger.LogCategory.Integration, "⚠️ SimplifiedSTTClient를 찾을 수 없음");
                    }
                }
            }

            // 2인 전용: 상대 찾기 로직 시작
            // 이미 상대가 있다면 불필요한 검색 생략
            if (Opponent == null)
            {
                StartCoroutine(FindOpponentRoutine());
            }
            else
            {
                // 상대방 이미 설정됨
            }
        }

        // [NEW] UIManager로부터 UI를 받아와서 설정하는 코루틴
        private IEnumerator SetupUIFromManager()
        {
            // UIManager.Instance가 준비될 때까지 (최대 3초) 기다립니다.
            float timer = 0;
            while (UIManager.Instance == null && timer < GameConstants.UI_SETUP_TIMEOUT)
            {
                yield return null;
                timer += Time.deltaTime;
            }

            if (UIManager.Instance == null)
            {
                Debug.LogError("UIManager를 찾을 수 없습니다! 씬에 UIManager 오브젝트가 있는지, 스크립트가 제대로 추가되었는지 확인하세요.");
                yield break;
            }

            // UIManager로부터 UI 참조를 직접 받아옵니다. (더 이상 Find 사용 안 함)
            // 그리고 초기화를 진행합니다.
            CurrentHp = GameConstants.MAX_HP;
            CurrentMana = GameConstants.MAX_MANA;

            // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 부분 추가 ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
            // 초기화된 값을 UI에 즉시 반영합니다.
            UIManager.Instance.UpdateHpOrb(CurrentHp, GameConstants.MAX_HP);
            UIManager.Instance.UpdateManaOrb(CurrentMana, GameConstants.MAX_MANA);
            // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 추가 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲

            // 캐스팅 바 초기화
            UIManager.Instance.SetCastingBar(false, 0, 0);
        }

        public override void FixedUpdateNetwork()
        {
            if (IsGameOver) return;

            // ⏰ 타이머 관리 시스템
            UpdateTimers();
            UpdateHealOverTime();

            // 🎯 STT 응답 타임아웃 체크 (클라이언트 권한이 있을 때만)
            if (Object.HasInputAuthority)
            {
                CheckSTTResponseTimeout();
            }

            if (Object.HasInputAuthority)
            {
                if (IsCasting)
                {
                    // 캐스팅 중: 마나 소모
                    CurrentMana -= manaCostPerSecond * Runner.DeltaTime;
                    if (CurrentMana < 0) CurrentMana = 0;

                    if (CastTimer.Expired(Runner) || CurrentMana <= 0)
                    {
                        StopCastingAndAttack();
                    }
                }
                else
                {
                    // 캐스팅 중이 아닐 때: 마나 회복
                    if (CurrentMana < maxMana)
                    {
                        CurrentMana += manaRegenPerSecond * Runner.DeltaTime;
                        if (CurrentMana > maxMana) CurrentMana = maxMana;
                    }
                }
            }

            // 모든 게임 로직이 끝난 후, InputAuthority를 가진 클라이언트에서 UI를 업데이트합니다.
            if (Object.HasInputAuthority)
            {
                UpdateAllUI(); // Update() 대신 여기서 호출
            }
        }

        /// <summary>
        /// 타이머 관리 시스템 (방어막, 버프 만료)
        /// </summary>
        private void UpdateTimers()
        {
            // 🛡️ 방어막 타이머 체크
            if (DefenseShield > 0 && DefenseTimer.RemainingTime(Runner).HasValue && DefenseTimer.Expired(Runner))
            {
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"🛡️ 방어막 시간 만료: {DefenseShield:F1}HP 손실");
                DefenseShield = 0f;
                DefenseTimer = TickTimer.None;

                // 방어 이펙트 제거
                RemoveDefenseEffect();
            }
            else if (DefenseShield <= 0 && currentDefenseEffect != null)
            {
                // 방어막이 모두 소진됨
                STTLogger.Info(STTLogger.LogCategory.Integration, "🛡️ 방어막 소진 - 이펙트 제거");
                RemoveDefenseEffect();
            }

            // ⚡ 버프 타이머 체크
            if (DamageMultiplier > 1f && BuffTimer.RemainingTime(Runner).HasValue && BuffTimer.Expired(Runner))
            {
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"⚡ 버프 시간 만료: {DamageMultiplier:F2}배 → 1.0배");
                DamageMultiplier = 1f;
                BuffTimer = TickTimer.None;

                // 버프 이펙트 제거
                RemoveBuffEffect();
            }
        }

        /// <summary>
        /// 힐 오버타임 처리 (초당 회복 적용)
        /// </summary>
        private void UpdateHealOverTime()
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            if (Runner == null)
            {
                return;
            }

            bool hasHealTimer = HealTimer.RemainingTime(Runner).HasValue;
            if (PendingHealAmount <= 0f && !hasHealTimer)
            {
                HealRatePerSecond = 0f;
                return;
            }

            float deltaTime = Runner != null ? Runner.DeltaTime : Time.deltaTime;

            if (HealRatePerSecond > 0f && PendingHealAmount > 0f)
            {
                float healCapacity = Mathf.Max(0f, GameConstants.MAX_HP - CurrentHp);
                if (healCapacity > 0f)
                {
                    float healThisStep = Mathf.Min(HealRatePerSecond * deltaTime, PendingHealAmount);
                    healThisStep = Mathf.Min(healThisStep, healCapacity);

                    if (healThisStep > 0f)
                    {
                        CurrentHp += healThisStep;
                        PendingHealAmount -= healThisStep;
                    }
                }
            }

            if (hasHealTimer && HealTimer.Expired(Runner))
            {
                if (PendingHealAmount > 0f)
                {
                    float remainingCapacity = Mathf.Max(0f, GameConstants.MAX_HP - CurrentHp);
                    float finalHeal = Mathf.Min(PendingHealAmount, remainingCapacity);
                    if (finalHeal > 0f)
                    {
                        CurrentHp += finalHeal;
                    }
                }

                PendingHealAmount = 0f;
                HealTimer = TickTimer.None;
                HealRatePerSecond = 0f;

                STTLogger.Info(STTLogger.LogCategory.Integration,
                    "🌿 힐 오버타임 종료: 모든 회복량 적용 완료");
            }

            if (PendingHealAmount <= 0.001f)
            {
                PendingHealAmount = 0f;
                HealRatePerSecond = 0f;

                if (!HealTimer.RemainingTime(Runner).HasValue)
                {
                    HealTimer = TickTimer.None;
                }
            }
        }

        /// <summary>
        /// 버프 이펙트 제거
        /// </summary>
        private void RemoveBuffEffect()
        {
            if (currentBuffEffect != null)
            {
                // BuffPersistentEffect가 있으면 정상적으로 비활성화
                var buffEffect = currentBuffEffect.GetComponent<BuffPersistentEffect>();
                if (buffEffect != null)
                {
                    buffEffect.Deactivate();
                }
                else
                {
                    // 기존 방식으로 제거
                    Destroy(currentBuffEffect);
                }

                currentBuffEffect = null;
                STTLogger.Info(STTLogger.LogCategory.Integration, "⚡ 버프 이펙트 제거됨");
            }
        }

        /// <summary>
        /// 방어 이펙트 제거
        /// </summary>
        private void RemoveDefenseEffect()
        {
            if (currentDefenseEffect != null)
            {
                // DefensePersistentEffect가 있으면 정상적으로 비활성화
                var defenseEffect = currentDefenseEffect.GetComponent<DefensePersistentEffect>();
                if (defenseEffect != null)
                {
                    defenseEffect.Deactivate();
                }
                else
                {
                    // 기존 방식으로 제거
                    Destroy(currentDefenseEffect);
                }

                currentDefenseEffect = null;
                STTLogger.Info(STTLogger.LogCategory.Integration, "🛡️ 방어 이펙트 제거됨");
            }
        }

        // 이제 Update()에서 UI를 직접 업데이트합니다.
        /*
        private void Update()
        {

            try
            {
                // Object.IsSpawned: 이 NetworkObject가 네트워크 상에 스폰되어 활성화되었는지 여부
                // 이 체크를 추가하여 Spawned()가 호출되기 전에 UpdateAllUI()가 실행되는 것을 방지합니다.
                if (Object != null && Object.IsValid && Object.HasInputAuthority && UIManager.Instance != null)
                {
                    UpdateAllUI();
                }
            }
            catch (System.Exception ex)
            {
                // Fusion 초기화 중에는 간헐적으로 예외가 발생할 수 있음
                Debug.LogWarning($"⚠️ DuelManager Update 예외 (무시): {ex.Message}");
            }
        }
        */

        private void UpdateAllUI()
        {
            // UI 안전성 체크 - UIManager가 null이면 조기 반환
            if (UIManager.Instance == null)
            {
                Debug.LogWarning("⚠️ UIManager.Instance가 null - UI 업데이트 건너뜀");
                return;
            }

            try
            {
                // 빠른 실패 패턴 적용 - 가장 빠른 체크를 먼저
                if (!IsGameOver && Opponent?.IsDead == true)
                {
                    Rpc_EndGame(true);
                }

                // UI 업데이트 - 안전한 값으로 보장
                var safeCurrentHp = Mathf.Max(0f, CurrentHp);
                var safeCurrentMana = Mathf.Max(0f, CurrentMana);

                UIManager.Instance.UpdateHpOrb(safeCurrentHp, GameConstants.MAX_HP);
                UIManager.Instance.UpdateManaOrb(safeCurrentMana, GameConstants.MAX_MANA);

                // 상대방 HP 업데이트 - null 체크 강화
                if (Opponent != null && Opponent.Object != null && Opponent.Object.IsValid)
                {
                    var safeOpponentHp = Mathf.Max(0f, Opponent.CurrentHp);
                    UIManager.Instance.UpdateOpponentHp(safeOpponentHp, GameConstants.MAX_HP);
                }
                else
                {
                    UIManager.Instance.UpdateOpponentHp(0, GameConstants.MAX_HP);
                }

                // 캐스팅 바 업데이트 - Runner null 체크
                float remainingTime = 0f;
                if (Runner != null && CastTimer.RemainingTime(Runner).HasValue)
                {
                    remainingTime = CastTimer.RemainingTime(Runner).Value;
                }
                UIManager.Instance.SetCastingBar(IsCasting, remainingTime, GameConstants.MAX_CAST_TIME);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ UI 업데이트 중 오류: {ex.Message}\n{ex.StackTrace}");
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void Rpc_PlayLoseDeath()
        {
            var selfPlayer = GetComponent<Player>();
            if (selfPlayer == null) return;

            // 혹시 남아있을 트리거/상태를 정리하고 Death로 고정
            var anim = selfPlayer.Animator;
            anim.ResetTrigger(Animator.StringToHash("HitReact"));
            anim.ResetTrigger(Animator.StringToHash("DoWinReaction"));
            anim.ResetTrigger(Animator.StringToHash("CastTrigger"));
            anim.SetBool(Animator.StringToHash("Cast"), false);

            selfPlayer.PlayDeath();   // -> Animator.SetBool("Dead", true)
        }

        // [수정] Rpc_EndGame 에서도 UIManager를 사용합니다.
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void Rpc_EndGame(NetworkBool didIWin)
        {
            if (IsGameOver) return;
            IsGameOver = true;

            if (Object.HasInputAuthority && UIManager.Instance != null)
                UIManager.Instance.ShowResultPanel(didIWin);

            if (enableSTTIntegration && Object.HasInputAuthority)
            {
                SendSTTEndSignal();
            }

            // 이 RPC를 수신한 클라이언트가 '나'일 경우에만 UI를 업데이트합니다.
            if (Object.HasInputAuthority)
            {
                // ✨ 여기에 커서를 풀어주는 코드를 추가합니다.
                Cursor.lockState = CursorLockMode.None; // 커서 잠금 해제
                Cursor.visible = true;                  // 커서가 보이도록 설정

                // 그 다음에 결과 패널을 띄웁니다.
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowResultPanel(didIWin);
                }
                else
                {
                    Debug.LogError("UIManager.Instance가 없습니다!");
                }
            }

            // 승리 댄스 재생 (StateAuthority에서만 실행)
            if (didIWin)
            {
                // 나(승자): 승리 댄스
                Rpc_PlayWinDance(Random.Range(0, 3));

                // 상대(패자): 죽음 애니 (HP로 죽은게 아니어도 강제 재생)
                if (Opponent != null && !Opponent.IsDead)
                    Opponent.Rpc_PlayLoseDeath();
            }
            else
            {
                // 내가 패자일 때 내 쪽도 죽음 애니
                if (!IsDead)
                    Rpc_PlayLoseDeath();
            }
        }

        private IEnumerator FindOpponentRoutine()
        {
            // Fusion 네트워크 초기화 완료까지 대기
            yield return new WaitForSeconds(GameConstants.NETWORK_INITIALIZATION_WAIT);

            // 2인 전용: 이미 상대가 있으면 검색 중단
            if (Opponent != null)
            {
                // 상대방 이미 존재
                yield break;
            }

            // 2인 전용: 상대가 들어올 때까지 무한 대기
            // 2인 매칭 검색 시작

            int waitingLogCount = 0; // 대기 로그 카운터

            while (Opponent == null)
            {
                // 2인 전용: 플레이어 수 확인
                int playerCount = GetConnectedPlayerCount();
                if (playerCount >= 2)
                {
                    // 2명 모두 접속 - 상대방 검색 시작

                    // Fusion Runner가 준비된 경우에만 플레이어 검색
                    if (Runner != null && Runner.IsRunning)
                    {
                        try
                        {
                            // 성능 최적화: 캐시된 결과 재사용
                            if (TryFindOpponentFromCache())
                            {
                                // 캐시에서 상대방 찾음
                                yield break;
                            }

                            // 새로운 검색 수행
                            if (SearchForOpponent())
                            {
                                // 새 검색에서 상대방 찾음
                                yield break;
                            }
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogWarning($"⚠️ 상대방 검색 중 예외 (재시도): {ex.Message}");
                        }
                    }
                }
                else
                {
                    // 10번에 한 번만 대기 로그 출력 (스팸 방지)
                    waitingLogCount++;
                    if (waitingLogCount % 10 == 1)
                    {
                        // 플레이어 대기 중
                    }
                }

                yield return new WaitForSeconds(GameConstants.OPPONENT_SEARCH_INTERVAL);
            }

            // 무한 대기이므로 여기 도달 시점에는 이미 상대를 찾은 상태
            // 2인 매칭 완료
        }

        // 성능 최적화를 위한 캐시된 플레이어 참조
        private static Player[] cachedPlayers = null;
        private static float lastCacheTime = 0f;
        private const float CACHE_REFRESH_INTERVAL = 2f; // 2초마다 캐시 갱신

        /// <summary>
        /// 캐시된 결과에서 상대방 찾기 시도 (성능 최적화)
        /// </summary>
        private bool TryFindOpponentFromCache()
        {
            // 캐시가 너무 오래되었으면 무시
            if (cachedPlayers == null || Time.time - lastCacheTime > CACHE_REFRESH_INTERVAL)
            {
                return false;
            }

            // 캐시된 플레이어들에서 상대방 검색
            foreach (var player in cachedPlayers)
            {
                if (IsValidOpponent(player))
                {
                    var duelManager = player.GetComponent<DuelManager>();
                    if (duelManager != null && duelManager != this)
                    {
                        Opponent = duelManager;
                        // 상대방 찾음 (캐시)
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 새로운 상대방 검색 수행 (2인 전용 최적화)
        /// </summary>
        private bool SearchForOpponent()
        {
            // 2인 전용: 이미 상대가 있으면 더 이상 검색하지 않음
            if (Opponent != null)
            {
                // 이미 상대방이 설정됨
                return true;
            }

            // 2인 전용: Player.All 우선 사용 (더 효율적)
            var staticPlayers = Player.All;

            if (staticPlayers != null && staticPlayers.Count >= 2)
            {
                // 2인 매칭: Player.All 사용
                // 캐시 업데이트
                cachedPlayers = staticPlayers.ToArray();
                lastCacheTime = Time.time;
                return SearchFromPlayerList(staticPlayers);
            }

            // Fallback: FindObjectsByType 사용
            var players = FindObjectsByType<Player>(FindObjectsSortMode.None);
            // Fallback 검색: FindObjectsByType 사용

            if (players == null || players.Length < 2)
            {
                Debug.Log($"⚠️ 2인 매칭 대기: 현재 {players?.Length ?? 0}명/2명");
                return false;
            }

            // 캐시 업데이트
            cachedPlayers = players;
            lastCacheTime = Time.time;

            return SearchFromPlayerArray(players);
        }

        /// <summary>
        /// Player 배열에서 상대방 검색
        /// </summary>
        private bool SearchFromPlayerArray(Player[] players)
        {
            foreach (var player in players)
            {
                // 기본 유효성 검사 (로그 제거)
                if (player == null || player.Object == null || !player.Object.IsValid || player.Object.HasInputAuthority)
                    continue;

                var duelManager = player.GetComponent<DuelManager>();
                if (duelManager == null || duelManager == this)
                    continue;

                Opponent = duelManager;
                Debug.Log($"✅ 상대방 연결: {player.name}");

                // 상대방도 나를 상대로 설정 (양방향 연결)
                if (duelManager.Opponent == null)
                {
                    duelManager.Opponent = this;
                }

                return true;
            }

            Debug.Log("❌ 상대방을 찾지 못함");
            return false;
        }

        /// <summary>
        /// Player.All 리스트에서 상대방 검색
        /// </summary>
        private bool SearchFromPlayerList(System.Collections.Generic.List<Player> players)
        {
            foreach (var player in players)
            {
                // 플레이어 체크 중

                if (player == null)
                {
                    // Player가 null (건너뜬)
                    continue;
                }

                if (player.Object == null)
                {
                    // Object가 null인 플레이어 (건너뜀)
                    continue;
                }

                if (!player.Object.IsValid)
                {
                    // Object가 유효하지 않은 플레이어 (건너뜀)
                    continue;
                }

                if (player.Object.HasInputAuthority)
                {
                    // 내가 조종하는 플레이어 (건너뜀)
                    continue;
                }

                // 유효한 상대방 후보

                var duelManager = player.GetComponent<DuelManager>();
                if (duelManager == null)
                {
                    // DuelManager가 없는 플레이어 (건너뜀)
                    continue;
                }

                if (duelManager == this)
                {
                    // DuelManager가 자기 자신 (건너뜀)
                    continue;
                }

                Opponent = duelManager;
                // 상대방 찾음

                // 상대방도 나를 상대로 설정 (양방향 연결)
                if (duelManager.Opponent == null)
                {
                    duelManager.Opponent = this;
                    // 양방향 상대 연결 완료
                }

                return true;
            }

            // 유효한 상대방을 찾지 못함 (List)
            return false;
        }

        /// <summary>
        /// 유효한 상대방인지 검사 (강화된 null 체크)
        /// </summary>
        private bool IsValidOpponent(Player player)
        {
            try
            {
                return player != null &&
                       player.Object != null &&
                       player.Object.IsValid &&
                       !player.Object.HasInputAuthority &&
                       player.gameObject != null &&  // GameObject null 체크 추가
                       player.gameObject.activeInHierarchy;  // 활성 상태 체크
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"⚠️ IsValidOpponent 검사 중 예외: {ex.Message}");
                return false;
            }
        }
        public void StartCasting()
        {
            // 방어적 상태 검사 - 조기 반환
            if (IsGameOver || IsDead)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "🛑 게임 종료/사망 상태에서 캐스팅 시도 차단");
                return;
            }

            if (!Object.HasInputAuthority)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "❌ InputAuthority 없음 - 캐스팅 권한 없음");
                return;
            }

            if (CurrentMana <= 0)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "⚡ 마나 부족으로 캐스팅 불가");
                return;
            }

            if (IsCasting)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "🔄 이미 캐스팅 중 - 중복 캐스팅 차단");
                return;
            }

            if (currentEffect != null)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "✨ 이미 활성 이펙트 있음 - 새 캐스팅 차단");
                return;
            }

            // ①️ 캐스팅 시작
            IsCasting = true;
            CastTimer = TickTimer.CreateFromSeconds(Runner, GameConstants.MAX_CAST_TIME);
            Rpc_CastingEvent(true, CastTimer.RemainingTime(Runner) ?? GameConstants.MAX_CAST_TIME);


            // ②️ STT 데이터 수집 초기화 (주문 시작)
            ClearCollectedSTTData();
            isWaitingForSTTData = true; // STT 응답 대기 시작

            // ③️ 버프 이펙트 제거 (새로운 주문 시작 시)
            RemoveBuffEffect();

            // ④️ Vivox PTT 시작 (병렬)
            if (VivoxPTTService.Instance != null)
            {
                VivoxPTTService.Instance.SetTransmit(true);
                STTLogger.Info(STTLogger.LogCategory.Integration, "🎯 주문 시작 + Vivox PTT 시작");
            }

            // ⑤️ STT 마이크는 SimplePTTController에서 자동으로 처리됨

            STTLogger.Info(STTLogger.LogCategory.Integration, "🧙‍♂️ 주문 시작 - 이펙트 생성 대기 중");
        }
        public void StopCastingAndAttack()
        {
            // 방어적 상태 검사
            if (!Object.HasInputAuthority)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "❌ InputAuthority 없음 - StopCasting 권한 없음");
                return;
            }

            if (!IsCasting)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "⚠️ 캐스팅 중이 아님 - StopCasting 무시");
                return;
            }

            // 네트워크 객체 유효성 검사
            if (Object == null || !Object.IsValid)
            {
                STTLogger.Error(STTLogger.LogCategory.Integration, "❌ NetworkObject 상태 이상 - StopCasting 중단");
                return;
            }

            // ①️ 캐스팅 종료
            IsCasting = false;
            float castDuration = GameConstants.MAX_CAST_TIME - (CastTimer.RemainingTime(Runner) ?? GameConstants.MAX_CAST_TIME);
            Rpc_CastingEvent(false, 0f);


            // PTT OFF 시점 로그
            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"[PTT] OFF at t={Time.time:F3}, SimTime={Runner.SimulationTime:F3}, isWaitingForSTTData={isWaitingForSTTData}, sttWaitStartTime={sttWaitStartTime:F3}");

            // ②️ 캐스팅 시간 검증
            bool castSuccess = castDuration >= GameConstants.MIN_CAST_DURATION;
            if (!castSuccess)
            {
                STTLogger.Info(STTLogger.LogCategory.Integration, "❌ 캐스팅 시간 부족으로 주문 취소");
                ClearCollectedSTTData();
                return;
            }

            // ③️ STT 데이터가 이미 있다면 즉시 사용
            if (hasCollectedSTTData)
            {
                STTLogger.Info(STTLogger.LogCategory.Integration, "🚀 기존 STT 데이터로 즉시 마법 발사");
                CreateAndLaunchCollectedSTTMagic();
                return;
            }

            // ④️ STT 데이터가 없으면 마법 발사하지 않음 (STT 전용 모드)
            STTLogger.Info(STTLogger.LogCategory.Integration, "⚡ STT 데이터 없음 - 마법 발사 취소 (STT 전용 모드)");

            // ④️ Vivox PTT 종료 (병렬)
            if (VivoxPTTService.Instance != null)
            {
                VivoxPTTService.Instance.SetTransmit(false);
                STTLogger.Info(STTLogger.LogCategory.Integration, "🎯 주문 완료 + Vivox PTT 종료");
            }

            // ⑤️ STT 마이크는 SimplePTTController에서 자동으로 처리됨

            STTLogger.Info(STTLogger.LogCategory.Integration, "🧙‍♂️ 주문 완료 - 마법 발사!");
        }

        /// <summary>
        /// 스펠 이펙트 생성 (네트워크 동기화) - Attack용 (기본 magic)
        /// </summary>
        private void CreateSpellEffect()
        {
            CreateSpellEffectByAction("attack", "magic");
        }

        /// <summary>
        /// Action + Attr 조합별 스펠 이펙트 생성 (기본 등급, 네트워크 동기화)
        /// </summary>
        private void CreateSpellEffectByAction(string actionType, string attrType = "magic")
        {
            CreateSpellEffectByAction(actionType, attrType, MagicEffectDatabase.EffectType.Basic, 1.0f);
        }

        /// <summary>
        /// Action + Attr + Grade 조합별 스펠 이펙트 생성 (등급별, 네트워크 동기화)
        /// </summary>
        private void CreateSpellEffectByAction(string actionType, string attrType, MagicEffectDatabase.EffectType effectType, float effectMultiplier)
        {
            GameObject selectedPrefab = GetEffectPrefabByActionAndAttr(actionType, attrType, effectType);
            if (selectedPrefab == null || Opponent == null) return;

            Vector3 spawnPosition;

            int castId = nextCastId++;

            // Defense/Buff/Heal은 자기 자신에게 적용 (플레이어 중심에서 시작)
            if (actionType == "defense" || actionType == "buff" || actionType == "heal")
            {
                spawnPosition = transform.position; // heightOffset 제거 - 플레이어 발 위치에서 시작
                Rpc_CreateSelfEffectForAll(actionType, attrType, effectType, effectMultiplier, spawnPosition, castId);
            }
            else // Attack은 상대방을 향해
            {
                spawnPosition = transform.position + transform.forward * spawnDistance + Vector3.up * heightOffset;

                var opponentPlayer = Opponent.GetComponent<Player>();
                if (opponentPlayer == null)
                {
                    STTLogger.Warning(STTLogger.LogCategory.Integration, "상대방 Player 컴포넌트를 찾을 수 없음");
                    return;
                }

                Rpc_CreateAttackEffectForAll(actionType, attrType, effectType, effectMultiplier, spawnPosition, opponentPlayer.Object.Id, castId);
            }

            // 등급 정보 포함 로그
            string gradeInfo = effectType != MagicEffectDatabase.EffectType.Basic ? $" [{effectType}:{effectMultiplier:F1}x]" : "";
            STTLogger.Info(STTLogger.LogCategory.Integration, $"🌐 {actionType}:{attrType} 이펙트 생성 요청 완료{gradeInfo}");
        }

        /// <summary>
        /// Action + Attr 조합에 따른 이펙트 프리팹 반환 (기본 등급)
        /// </summary>
        private GameObject GetEffectPrefabByActionAndAttr(string actionType, string attrType)
        {
            return GetEffectPrefabByActionAndAttr(actionType, attrType, MagicEffectDatabase.EffectType.Basic);
        }

        /// <summary>
        /// Action + Attr + Grade 조합에 따른 이펙트 프리팹 반환
        /// </summary>
        private GameObject GetEffectPrefabByActionAndAttr(string actionType, string attrType, MagicEffectDatabase.EffectType effectType)
        {
            if (effectDatabase == null)
            {
                STTLogger.Error(STTLogger.LogCategory.Integration, "MagicEffectDatabase가 할당되지 않음");
                return null;
            }

            // attr 정규화 (한글 → 영어 변환)
            string normalizedAttr = NormalizeAttributeName(attrType);

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"🎯 이펙트 프리팹 요청: {actionType}:{attrType} → {normalizedAttr} [{effectType}]");

            // 데이터베이스에서 이펙트 프리팹 검색 (등급 포함)
            GameObject prefab = effectDatabase.GetEffectPrefab(actionType, normalizedAttr, effectType);

            if (prefab != null)
            {
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"✅ 이펙트 프리팹 찾음: {actionType}:{normalizedAttr} → {prefab.name}");
            }
            else
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration,
                    $"❌ 이펙트 프리팹 없음: {actionType}:{normalizedAttr}:{effectType} - MagicEffectDatabase 확인 필요");
            }

            return prefab;
        }

        /// <summary>
        /// 자기 자신에게 적용하는 이펙트 프리팹 반환 (Defense/Buff/Heal용)
        /// </summary>
        private GameObject GetSelfEffectPrefabByAction(string actionType, MagicEffectDatabase.EffectType effectType)
        {
            if (effectDatabase == null)
            {
                STTLogger.Error(STTLogger.LogCategory.Integration, "MagicEffectDatabase가 할당되지 않음");
                return null;
            }

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"🎯 Self 이펙트 프리팹 요청: {actionType} [{effectType}]");

            GameObject prefab = null;

            // 액션 타입별로 적절한 속성과 함께 이펙트 찾기
            switch (actionType.ToLower())
            {
                case "defense":
                    // defense는 속성이 "none"으로 고정됨 (MagicEffectDatabase 내부 로직)
                    prefab = effectDatabase.GetEffectPrefab("defense", "none", effectType);
                    break;
                case "buff":
                    // buff는 속성이 "none"으로 고정됨
                    prefab = effectDatabase.GetEffectPrefab("buff", "none", effectType);
                    break;
                case "heal":
                    // heal는 속성이 "none"으로 고정됨
                    prefab = effectDatabase.GetEffectPrefab("heal", "none", effectType);
                    break;
                default:
                    // 기본값 - attack:magic
                    prefab = effectDatabase.GetEffectPrefab("attack", "magic", effectType);
                    break;
            }

            if (prefab != null)
            {
                string attrName = (actionType.ToLower() == "defense" || actionType.ToLower() == "buff" || actionType.ToLower() == "heal") ? "none" : "magic";
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"✅ Self 이펙트 프리팹 찾음: {actionType}:{attrName} → {prefab.name}");
            }
            else
            {
                string attrName = (actionType.ToLower() == "defense" || actionType.ToLower() == "buff" || actionType.ToLower() == "heal") ? "none" : "magic";
                STTLogger.Warning(STTLogger.LogCategory.Integration,
                    $"❌ {actionType}:{attrName} 이펙트 없음 - MagicEffectDatabase에 해당 액션 이펙트 추가 필요");
            }

            return prefab;
        }

        /// <summary>
        /// 속성 이름 정규화 (한글 → 영어, 11개 속성 모두 지원)
        /// </summary>
        private string NormalizeAttributeName(string attrType)
        {
            if (string.IsNullOrEmpty(attrType)) return "magic";

            // MagicEffectDatabase.NormalizeAttributeName과 동일한 로직 사용
            string normalized = Starter.ThirdPersonCharacter.MagicEffectDatabase.NormalizeAttributeName(attrType);

            // "none"이면 "magic"으로 fallback (MagicEffectDatabase에 none 이펙트가 없을 수 있음)
            if (normalized == "none")
            {
                return "magic";
            }

            return normalized;
        }


        [Networked] public int LastCastId { get; set; }
        private int nextCastId = 1;

        // 클라이언트별 처리된 CastId 추적 (중복 방지용)
        private readonly System.Collections.Generic.HashSet<int> processedCastIds = new System.Collections.Generic.HashSet<int>();

        /// <summary>
        /// 모든 클라이언트에서 공격 이펙트 생성 (RPC)
        /// </summary>
        [Rpc(RpcSources.InputAuthority, RpcTargets.All)]
        private void Rpc_CreateAttackEffectForAll(string actionType, string attrType, MagicEffectDatabase.EffectType effectType, float effectMultiplier, Vector3 spawnPosition, NetworkId targetPlayerId, int castId)
        {
            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"🌐 [RPC 시작] CreateAttackEffect - Client: {(Object.HasInputAuthority ? "Owner" : "Remote")}, Action: {actionType}, Attr: {attrType}, CastId: {castId}");

            // 한 번만 처리 (클라이언트별 중복 방지)
            if (processedCastIds.Contains(castId))
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, $"⏭️ [RPC 중복] CastId {castId} 이미 처리됨 - 건너뜀");
                return;
            }
            processedCastIds.Add(castId);

            // StateAuthority에서만 LastCastId 업데이트 (네트워크 동기화용)
            if (Object.HasStateAuthority)
            {
                LastCastId = castId;
            }

            // null 체크
            if (string.IsNullOrEmpty(actionType) || string.IsNullOrEmpty(attrType))
            {
                STTLogger.Error(STTLogger.LogCategory.Integration, $"❌ [RPC 오류] Invalid parameters: actionType={actionType}, attrType={attrType}");
                return;
            }

            // 로컬에서 공격 이펙트 생성 (등급별)
            GameObject selectedPrefab = GetEffectPrefabByActionAndAttr(actionType, attrType, effectType);
            if (selectedPrefab == null)
            {
                STTLogger.Error(STTLogger.LogCategory.Integration,
                    $"❌ [프리팹 없음] {actionType}:{attrType}:{effectType} - 이펙트 생성 실패");
                return;
            }

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"✅ [프리팹 찾음] {selectedPrefab.name} for {actionType}:{attrType}");

            var effectObject = Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);
            effectObject.transform.localScale = Vector3.one * initialScale;

            var moveEffect = effectObject.GetComponent<BaseEffect>() ?? effectObject.AddComponent<MoveEffect>();

            // 타겟 플레이어 찾기
            var targetPlayer = FindPlayerById(targetPlayerId);
            if (targetPlayer != null)
            {
                moveEffect.SetTarget(targetPlayer);
            }
            else
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, $"타겟 플레이어를 찾을 수 없음: {targetPlayerId}");
                Destroy(effectObject);
                return;
            }

            // 배율은 모든 클라이언트에 설정 (네트워크 동기화)
            moveEffect.SetEffectMultiplier(effectMultiplier); // Score 기반 배율 적용

            // 소유자 설정 (InputAuthority에서만)
            if (Object.HasInputAuthority)
            {
                moveEffect.SetOwner(this);
            }

            // STT 전용 이펙트 관리 (move effect와 분리)
            currentSTTEffect = moveEffect;
            sttEffectCastId = castId;

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"✨ [이펙트 생성 완료] Client: {(Object.HasInputAuthority ? "Owner" : "Remote")}, Target: {targetPlayer?.name ?? "NULL"}, Effect: {effectObject.name}");
        }

        /// <summary>
        /// 모든 클라이언트에서 자기 자신에게 이펙트 생성 (Defense/Buff/Heal용)
        /// </summary>
        [Rpc(RpcSources.InputAuthority, RpcTargets.All)]
        private void Rpc_CreateSelfEffectForAll(string actionType, string attrType, MagicEffectDatabase.EffectType effectType, float effectMultiplier, Vector3 spawnPosition, int castId)
        {
            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"🌐 [Self RPC 시작] Client: {(Object.HasInputAuthority ? "Owner" : "Remote")}, Action: {actionType}, CastId: {castId}");

            // 한 번만 처리 (클라이언트별 중복 방지)
            if (processedCastIds.Contains(castId))
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, $"⏭️ [RPC 중복] Self CastId {castId} 이미 처리됨 - 건너뜀");
                return;
            }
            processedCastIds.Add(castId);

            // StateAuthority에서만 LastCastId 업데이트
            if (Object.HasStateAuthority)
            {
                LastCastId = castId;
            }

            // null 체크
            if (string.IsNullOrEmpty(actionType))
            {
                Debug.LogError($"❌ [RPC] Invalid actionType: {actionType}");
                return;
            }

            // 기존 지속 이펙트 제거 (새로운 같은 타입 이펙트로 교체)
            if (actionType.ToLower() == "buff")
            {
                RemoveBuffEffect();
            }
            else if (actionType.ToLower() == "defense")
            {
                RemoveDefenseEffect();
            }

            // 액션 타입별 직접 이펙트 선택 (attr 무관)
            GameObject selectedPrefab = GetSelfEffectPrefabByAction(actionType, effectType);
            if (selectedPrefab == null) return;

            // 로컬에서 자기 자신에게 이펙트 생성
            var effectObject = Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);
            effectObject.transform.localScale = Vector3.one * initialScale;

            // 버프/방어/힐링 이펙트는 각각의 전용 지속형 클래스 사용
            if (actionType.ToLower() == "buff" || actionType.ToLower() == "defense" || actionType.ToLower() == "heal")
            {
                // 플레이어 참조 가져오기
                var selfPlayer = GetComponent<Player>();
                PersistentEffect persistentEffect = null;

                // 액션 타입별로 전용 클래스 추가
                if (actionType.ToLower() == "buff")
                {
                    persistentEffect = effectObject.GetComponent<BuffPersistentEffect>();
                    if (persistentEffect == null)
                    {
                        persistentEffect = effectObject.AddComponent<BuffPersistentEffect>();
                    }
                    currentBuffEffect = effectObject;
                    STTLogger.Info(STTLogger.LogCategory.Integration, "⚡ 버프 이펙트 지속 시작 (10초 또는 다음 주문까지)");
                }
                else if (actionType.ToLower() == "defense")
                {
                    persistentEffect = effectObject.GetComponent<DefensePersistentEffect>();
                    if (persistentEffect == null)
                    {
                        persistentEffect = effectObject.AddComponent<DefensePersistentEffect>();
                    }
                    currentDefenseEffect = effectObject;
                    STTLogger.Info(STTLogger.LogCategory.Integration, "🛡️ 방어 이펙트 지속 시작 (10초 또는 방어막 소진까지)");
                }
                else if (actionType.ToLower() == "heal")
                {
                    persistentEffect = effectObject.GetComponent<HealPersistentEffect>();
                    if (persistentEffect == null)
                    {
                        persistentEffect = effectObject.AddComponent<HealPersistentEffect>();
                    }
                    // 힐링은 별도 저장 변수가 없으므로 로그만
                    STTLogger.Info(STTLogger.LogCategory.Integration, "💚 힐링 이펙트 지속 시작");
                }

                // 지속 이펙트 활성화 (플레이어 참조 전달)
                if (persistentEffect != null)
                {
                    persistentEffect.Activate($"{actionType}:{attrType}", selfPlayer);
                }
            }
            else
            {
                // 기존 방식 (일반 공격/힐링 이펙트)
                var selfEffect = effectObject.GetComponent<BaseEffect>() ?? effectObject.AddComponent<MoveEffect>();

                // 자기 자신을 타겟으로 설정
                var selfPlayer = GetComponent<Player>();
                if (selfPlayer != null)
                {
                    selfEffect.SetTarget(selfPlayer);
                }

                // 배율은 모든 클라이언트에 설정 (네트워크 동기화)
                selfEffect.SetEffectMultiplier(effectMultiplier); // Score 기반 배율 적용

                // 소유자 설정 (InputAuthority에서만)
                if (Object.HasInputAuthority)
                {
                    selfEffect.SetOwner(this);
                }

                // STT 전용 이펙트 관리 (move effect와 분리)
                currentSTTEffect = selfEffect;
                sttEffectCastId = castId;
            }

            STTLogger.Info(STTLogger.LogCategory.Integration, $"✨ 로컬 {actionType} 이펙트 생성 완료 - Self");
        }

        /// <summary>
        /// NetworkId로 플레이어 찾기
        /// </summary>
        private Player FindPlayerById(NetworkId playerId)
        {
            var networkObject = Runner.FindObject(playerId);
            return networkObject?.GetComponent<Player>();
        }

        /// <summary>
        /// 모든 클라이언트에서 이펙트 발사 (RPC) - STT 이펙트 우선 처리
        /// </summary>
        [Rpc(RpcSources.InputAuthority, RpcTargets.All)]
        private void Rpc_CastEffectForAll(bool castSuccess)
        {
            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"⚡ [Cast RPC] Client: {(Object.HasInputAuthority ? "Owner" : "Remote")}, Success: {castSuccess}, STTEffect: {(currentSTTEffect != null ? currentSTTEffect.name : "NULL")}, CurrentEffect: {(currentEffect != null ? currentEffect.name : "NULL")}");

            // STT 이펙트 우선 처리 (move effect와 분리됨)
            if (currentSTTEffect != null)
            {
                try
                {
                    currentSTTEffect.Cast(castSuccess);
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"✅ [STT Cast 성공] {currentSTTEffect.name} Cast 실행됨");
                    return;
                }
                catch (System.Exception ex)
                {
                    STTLogger.Error(STTLogger.LogCategory.Integration, $"❌ [STT Cast 실패] currentSTTEffect Cast 실행 실패: {ex.Message}");
                }
            }

            // fallback: currentEffect 처리 (기존 move effect 등)
            if (currentEffect != null)
            {
                try
                {
                    currentEffect.Cast(castSuccess);
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"✅ [기존 Cast 성공] {currentEffect.name} Cast 실행됨");
                    return;
                }
                catch (System.Exception ex)
                {
                    STTLogger.Error(STTLogger.LogCategory.Integration, $"❌ [기존 Cast 실패] currentEffect Cast 실행 실패: {ex.Message}");
                }
            }

            STTLogger.Warning(STTLogger.LogCategory.Integration, "🔍 [Fallback 검색] currentEffect가 null - 근처 이펙트 검색 시작");

            // fallback: 근처 이펙트 검색 (최적화 - 거리 체크 먼저)
            var activeEffects = FindObjectsByType<BaseEffect>(FindObjectsSortMode.None);
            STTLogger.Info(STTLogger.LogCategory.Integration, $"🔍 [Fallback] 발견된 이펙트 수: {activeEffects?.Length ?? 0}");

            if (activeEffects == null || activeEffects.Length == 0)
            {
                STTLogger.Error(STTLogger.LogCategory.Integration, "❌ [Fallback 실패] 활성 이펙트가 전혀 없음");
                return;
            }

            BaseEffect closestEffect = null;
            float closestDistance = float.MaxValue;
            const float MAX_EFFECT_DISTANCE = 5f;

            // 가장 가까운 이펙트 찾기 (성능 최적화)
            foreach (var effect in activeEffects)
            {
                if (effect == null || effect.transform == null) continue;

                // 빠른 거리 체크 (제곱근 계산 회피)
                var sqrDistance = (effect.transform.position - transform.position).sqrMagnitude;
                if (sqrDistance < MAX_EFFECT_DISTANCE * MAX_EFFECT_DISTANCE && sqrDistance < closestDistance)
                {
                    closestEffect = effect;
                    closestDistance = sqrDistance;
                }
            }

            // 가장 가까운 이펙트 실행
            if (closestEffect != null)
            {
                try
                {
                    closestEffect.Cast(castSuccess);
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"✅ [Fallback 성공] {closestEffect.name} Cast 실행됨");
                }
                catch (System.Exception ex)
                {
                    STTLogger.Error(STTLogger.LogCategory.Integration, $"❌ [Fallback Cast 실패] 이펙트 Cast 실행 실패: {ex.Message}");
                }
            }
            else
            {
                STTLogger.Error(STTLogger.LogCategory.Integration, "❌ [Fallback 실패] 거리 {MAX_EFFECT_DISTANCE}m 내에 이펙트 없음");
            }
        }

        /// <summary>
        /// 현재 이펙트 참조 정리
        /// </summary>
        public void ClearCurrentEffect()
        {
            currentEffect = null;
        }

        /// <summary>
        /// STT 이펙트 정리 (독립적 관리)
        /// </summary>
        public void ClearSTTEffect()
        {
            currentSTTEffect = null;
            sttEffectCastId = 0;
            STTLogger.Info(STTLogger.LogCategory.Integration, "🧹 STT 이펙트 정리 완료");
        }

        /// <summary>
        /// 주문 공격 처리 (AudioClip 포함)
        /// </summary>
        private void ProcessSpellAttack(int damage, AudioClip spellClip, float castDuration)
        {
            // 기존 데미지 처리
            if (Opponent != null)
            {
                Opponent.Rpc_ApplyDamage(damage);
                Debug.Log($"🗲 주문 공격: {damage} 데미지, 시전 시간: {castDuration:F2}초");
            }
            else
            {
                Debug.LogError("[Attack] Opponent is NULL!");
            }

            // 주문 AudioClip 처리 (로컬)
            if (spellClip != null)
            {
                ProcessSpellAudio(spellClip, damage, castDuration);
            }
        }

        /// <summary>
        /// 주문 AudioClip 로컬 처리 (RPC 없이) - 리팩터링된 버전
        /// </summary>
        private void ProcessSpellAudio(AudioClip spellClip, int damage, float castDuration)
        {
            try
            {
                // 1. 주문 음성 재생 (본인에게 들리는 녹음 재생)
                if (spellClip.length > 0.1f)
                {
                    LogSpellClipInfo(spellClip);
                    AudioUtility.DiagnoseAudioSystem();
                    PlaySpellAudio(spellClip);
                }

                // 2. 주문 분석 (추후 AI 음성인식 연결 지점)
                AnalyzeSpellAudio(spellClip);

                // 3. 주문별 특수 효과 (예시)
                ApplySpellEffects(damage, castDuration);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ 주문 오디오 처리 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// 주문 AudioClip의 기본 정보를 로그로 출력
        /// </summary>
        private void LogSpellClipInfo(AudioClip spellClip)
        {
            Debug.Log($"📊 AudioClip 상세 정보: 길이={spellClip.length:F2}초, 샘플={spellClip.samples}, 주파수={spellClip.frequency}Hz, 채널={spellClip.channels}");
        }

        /// <summary>
        /// 주문 오디오 재생 (다양한 방법 시도)
        /// </summary>
        private void PlaySpellAudio(AudioClip spellClip)
        {
            AudioSource localAudio = GetComponent<AudioSource>();

            if (localAudio != null)
            {
                LogAudioSourceStatus(localAudio);
            }
            else
            {
                Debug.LogWarning("⚠️ DuelManager에 AudioSource 컴포넌트가 없습니다!");
                Debug.LogWarning("⚠️ NetworkBehaviour에 AudioSource가 없어 동적 추가를 건너뜁니다 (Fusion 호환성)");
            }

            // AudioUtility를 사용한 통합 재생 처리
            AudioUtility.PlayAudioClipWithFallback(spellClip, localAudio, transform);

            // AudioClip 데이터 검증
            AudioUtility.ValidateAudioClip(spellClip);
        }

        /// <summary>
        /// AudioSource 상태 정보를 로그로 출력
        /// </summary>
        private void LogAudioSourceStatus(AudioSource audioSource)
        {
            Debug.Log($"🔧 AudioSource 상태:");
            Debug.Log($"  - 활성화: {audioSource.enabled}");
            Debug.Log($"  - 볼륨: {audioSource.volume}");
            Debug.Log($"  - 음소거: {audioSource.mute}");
            Debug.Log($"  - 3D 설정: {audioSource.spatialBlend}"); // 0=2D, 1=3D
            Debug.Log($"  - 우선순위: {audioSource.priority}");
        }

        /// <summary>
        /// 주문 음성 분석 (추후 확장 지점)
        /// </summary>
        private void AnalyzeSpellAudio(AudioClip spellClip)
        {
            // STT 시스템으로 음성인식 구현됨
            // - 주문 단어 인식: STTSimpleResponse를 통해 처리
            // - 음성 패턴 분석: SimplifiedSTTClient에서 처리
            // - 특수 주문 효과: MagicEffectDatabase를 통해 결정

            Debug.Log($"🧙 주문 분석: {spellClip.samples} 샘플, {spellClip.frequency}Hz");
        }


        /// <summary>
        /// 주문별 특수 효과 적용
        /// </summary>
        private void ApplySpellEffects(int damage, float castDuration)
        {
            // 시전 시간에 따른 효과 강화
            if (castDuration > GameConstants.POWERFUL_SPELL_THRESHOLD)
            {
                Debug.Log($"💫 강력한 주문! 추가 효과 적용 (시전시간: {castDuration:F1}초)");
                // 강력한 주문 효과는 EffectGradeSystem을 통해 구현됨
            }
            else if (castDuration > GameConstants.NORMAL_SPELL_THRESHOLD)
            {
                Debug.Log($"⚡ 일반 주문 효과");
            }
            else
            {
                Debug.Log($"💨 빠른 주문 (약한 효과)");
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void Rpc_ApplyDamage(int damage, RpcInfo info = default)
        {
            if (IsGameOver || IsDead) return;
            CurrentHp -= damage;

            if (damage > 0)
            {
                Rpc_PlayHitReact();
            }

            if (CurrentHp <= 0)
            {
                CurrentHp = 0;
                IsDead = true;

                Rpc_SetDead(); 

                // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 부분 추가 ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
                if (Object.HasInputAuthority)
                {
                    UIManager.Instance.UpdateHpOrb(0, GameConstants.MAX_HP);
                }
                // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 추가 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲

                Rpc_EndGame(false);
            }
        }





        /// <summary>
        /// 새로운 간소화된 STT 응답 수신 처리 - 즉시 마법 발사
        /// </summary>
        private void HandleSTTSimpleResponse(STTSimpleResponse response)
        {
            try
            {
                STTLogger.Info(STTLogger.LogCategory.Integration, $"🚀 STT 응답 수신 - 즉시 마법 발사: {response}");

                // 기본 유효성 검사
                if (response == null)
                {
                    STTLogger.Warning(STTLogger.LogCategory.Integration, "❌ null STT 응답");
                    return;
                }

                // 네트워크 객체 상태 검사
                if (Object == null || !Object.IsValid)
                {
                    STTLogger.Warning(STTLogger.LogCategory.Integration, "❌ NetworkObject가 유효하지 않음 - STT 응답 무시");
                    return;
                }

                // 게임 상태 검사
                if (IsGameOver || IsDead)
                {
                    STTLogger.Info(STTLogger.LogCategory.Integration, "🛑 게임 종료 상태 - STT 응답 무시");
                    return;
                }

                // 주문 중이 아니면 무시
                if (!IsCasting && !isWaitingForSTTData)
                {
                    STTLogger.Warning(STTLogger.LogCategory.Integration, $"🗑️ 주문 중이 아님 - STT 응답 무시: {response}");
                    return;
                }

                // 대기 상태 즉시 해제
                isWaitingForSTTData = false;

            // 대실패 체크 (action="meaningless" AND valid=false)
            if (response.IsCriticalFailure())
            {
                STTLogger.Error(STTLogger.LogCategory.Integration, "💀 대실패! 자신에게 25% 데미지");
                CreateAndLaunchFailureEffect(true);
                return;
            }

            // 실패 체크 (action="meaningless" OR valid=false 중 하나만)
            if (response.IsFailure())
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "⚠️ 실패! 실패 이펙트만 출력");
                CreateAndLaunchFailureEffect(false);
                return;
            }

            // 정상 응답 처리
            if (!response.IsValid())
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "❌ 유효하지 않은 STT 응답");
                return;
            }

            // null 체크 추가
            if (string.IsNullOrEmpty(response.action) || string.IsNullOrEmpty(response.attr))
            {
                STTLogger.Error(STTLogger.LogCategory.Integration,
                    $"❌ STT 응답 데이터 오류: action={response.action}, attr={response.attr}");
                return;
            }

            // 액션 타입별로 다른 처리
            switch (response.action.ToLower())
            {
                case "attack":
                    // 공격: 이펙트 발사
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"⚔️ STT 공격: {response.action}:{response.attr}");
                    CreateAndLaunchSTTEffect(response.action, response.attr, response.GetEffectType(), response.GetEffectMultiplier());
                    break;

                case "defense":
                    // 방어: 자신에게 방어 효과 + 안전한 시각적 이펙트
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"🛡️ STT 방어: {response.attr}");
                    string defenseSubType = string.IsNullOrEmpty(response.attr) ? "shield" : response.attr + "_shield";
                    float defenseValue = Mathf.Max(20f, response.score * 0.5f); // 최소 20 방어력 보장
                    Rpc_ApplyDefenseEffect(defenseSubType, defenseValue, 10f, response.transcript);

                    // 안전한 시각적 이펙트 (적절한 이펙트가 있을 때만)
                    CreateAndLaunchSTTEffect(response.action, response.attr, response.GetEffectType(), response.GetEffectMultiplier());
                    break;

                case "buff":
                    // 버프: 자신에게 버프 효과 + 안전한 시각적 이펙트
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"⚡ STT 버프: {response.attr}");
                    string buffSubType = string.IsNullOrEmpty(response.attr) ? "strength" : response.attr + "_power";
                    float buffValue = Mathf.Max(1.5f, 1.0f + (response.score * 0.01f)); // 최소 1.5배 버프 보장
                    Rpc_ApplyBuffEffect(buffSubType, buffValue, 15f, response.transcript);

                    // 안전한 시각적 이펙트 (적절한 이펙트가 있을 때만)
                    CreateAndLaunchSTTEffect(response.action, response.attr, response.GetEffectType(), response.GetEffectMultiplier());
                    break;

                case "heal":
                    // 힐: 자신에게 힐 효과 + 안전한 시각적 이펙트
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"💚 STT 힐: {response.attr}");
                    string healSubType = string.IsNullOrEmpty(response.attr) ? "instant" : response.attr + "_heal";
                    float healValue = Mathf.Max(15f, response.score * 0.3f); // 최소 15 힐량 보장
                    Rpc_ApplyHealEffect(healSubType, healValue, response.transcript);

                    // 안전한 시각적 이펙트 (적절한 이펙트가 있을 때만)
                    CreateAndLaunchSTTEffect(response.action, response.attr, response.GetEffectType(), response.GetEffectMultiplier());
                    break;

                default:
                    // 기본: 공격으로 처리
                    STTLogger.Warning(STTLogger.LogCategory.Integration, $"❓ 알 수 없는 액션 타입: {response.action} - 공격으로 처리");
                    CreateAndLaunchSTTEffect("attack", response.attr, response.GetEffectType(), response.GetEffectMultiplier());
                    break;
            }
            }
            catch (System.Exception ex)
            {
                STTLogger.Error(STTLogger.LogCategory.Integration, $"❌ STT 응답 처리 중 예외 발생: {ex.Message}\n{ex.StackTrace}");

                // 예외 상황에서도 상태 정리
                isWaitingForSTTData = false;

                // 안전한 실패 처리 - 기본 실패 이펙트 생성
                try
                {
                    CreateAndLaunchFailureEffect(false);
                }
                catch (System.Exception innerEx)
                {
                    STTLogger.Error(STTLogger.LogCategory.Integration, $"❌ 실패 이펙트 생성 중 추가 예외: {innerEx.Message}");
                }
            }
        }

        /// <summary>
        /// STT 실패 이펙트 생성 및 발사
        /// </summary>
        private void CreateAndLaunchFailureEffect(bool isCriticalFailure)
        {
            Vector3 spawnPosition = transform.position + Vector3.up * heightOffset;
            int castId = nextCastId++;
            Rpc_CreateFailureEffectForAll(isCriticalFailure, spawnPosition, castId);
        }

        /// <summary>
        /// 모든 클라이언트에서 실패 이펙트 생성 (RPC)
        /// </summary>
        [Rpc(RpcSources.InputAuthority, RpcTargets.All)]
        private void Rpc_CreateFailureEffectForAll(bool isCriticalFailure, Vector3 spawnPosition, int castId)
        {
            // 클라이언트별 중복 방지 (네트워크 동기화 보장)
            if (processedCastIds.Contains(castId))
            {
                STTLogger.Warning(STTLogger.LogCategory.Network,
                    $"❌ RPC 중복 처리 방지: Rpc_CreateFailureEffectForAll castId={castId} (클라이언트: {Object.InputAuthority})");
                return;
            }
            processedCastIds.Add(castId);
            STTLogger.Info(STTLogger.LogCategory.Network,
                $"🎯 RPC 실패 이펙트 생성: castId={castId}, isCritical={isCriticalFailure} (클라이언트: {Object.InputAuthority})");
            // 실패 이펙트 프리팹 생성
            MagicEffectDatabase.EffectType effectType = isCriticalFailure ?
                MagicEffectDatabase.EffectType.Critical : MagicEffectDatabase.EffectType.Basic;

            GameObject failurePrefab = GetEffectPrefabByActionAndAttr("failure", "none", effectType);

            // failure 이펙트가 없으면 기본 화염 이펙트 사용
            if (failurePrefab == null)
            {
                failurePrefab = GetEffectPrefabByActionAndAttr("attack", "fire", MagicEffectDatabase.EffectType.Basic);
            }

            if (failurePrefab == null) return;

            var effectObject = Instantiate(failurePrefab, spawnPosition, Quaternion.identity);
            effectObject.transform.localScale = Vector3.one * initialScale;

            var failureEffect = effectObject.GetComponent<FailureEffect>();
            if (failureEffect == null)
            {
                failureEffect = effectObject.AddComponent<FailureEffect>();
            }

            failureEffect.SetCriticalFailure(isCriticalFailure);

            var selfPlayer = GetComponent<Player>();
            if (selfPlayer != null)
            {
                failureEffect.SetTarget(selfPlayer);
            }

            // 소유자 설정 (InputAuthority에서만)
            if (Object.HasInputAuthority)
            {
                failureEffect.SetOwner(this);
            }

            // STT 전용 이펙트 관리 (move effect와 분리)
            currentSTTEffect = failureEffect;
            sttEffectCastId = castId;

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"{(isCriticalFailure ? "💀 대실패" : "⚠️ 실패")} 이펙트 생성 완료");

            // 즉시 Cast 실행 (모든 클라이언트에서) - STT 전용
            if (currentSTTEffect != null)
            {
                currentSTTEffect.Cast(true);
                STTLogger.Info(STTLogger.LogCategory.Integration, $"🚀 STT 실패 이펙트 즉시 발사: {currentSTTEffect.name}");
            }
        }

        /// <summary>
        /// STT 서버 응답 수신 처리 (기존 호환성 유지)
        /// </summary>

        /// <summary>
        /// STT 응답 기반 이펙트 생성 및 즉시 발사
        /// </summary>
        private void CreateAndLaunchSTTEffect(string actionType, string attrType,
                                             MagicEffectDatabase.EffectType effectType,
                                             float effectMultiplier)
        {
            if (Opponent == null)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "상대방이 없어 이펙트 생성 불가");
                return;
            }

            // 이펙트 생성
            CreateSpellEffectByAction(actionType, attrType, effectType, effectMultiplier);

            // 즉시 발사 (RPC 없이 직접 호출로 지연 방지) - STT 전용
            if (currentSTTEffect != null)
            {
                // 직접 Cast 호출로 즉시 활성화 (크기 증가 방지)
                currentSTTEffect.Cast(true);
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"🚀 STT 기반 이펙트 즉시 발사: {actionType}:{attrType} [{effectType}:{effectMultiplier:F1}x]");

                // 네트워크 동기화를 위해 RPC도 호출
                Rpc_CastEffectForAll(true);
            }
            else
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "이펙트 생성 실패 - 발사 불가");
            }
        }


        /// <summary>
        /// STT 공격 데미지 적용 (RPC)
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void Rpc_ApplySTTDamage(float damage, string attackType, string originalText)
        {
            if (IsGameOver || IsDead) return;

            Debug.Log($"🎯 [데미지 시작] 원본 데미지: {damage:F1}, 공격 타입: {attackType}, CurrentHp: {CurrentHp:F1}, StateAuthority: {Object.HasStateAuthority}");

            // ⚡ 공격자의 버프 적용 (Opponent에서 가져옴)
            float buffedDamage = damage;
            if (Opponent != null && Opponent.DamageMultiplier > 1f)
            {
                buffedDamage = damage * Opponent.DamageMultiplier;
                Debug.Log($"⚡ [버프 적용] {damage:F1} → {buffedDamage:F1} ({Opponent.DamageMultiplier:F2}배)");
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"⚡ 버프 적용: {damage} → {buffedDamage} ({Opponent.DamageMultiplier:F2}배)");

                // 버프 사용 후 초기화 (1회용)
                Opponent.DamageMultiplier = 1f;
                Opponent.BuffTimer = TickTimer.None;
            }

            // 🛡️ 방어막이 있으면 먼저 흡수
            float actualDamage = buffedDamage;
            if (DefenseShield > 0)
            {
                float shieldAbsorbed = Mathf.Min(DefenseShield, buffedDamage);
                DefenseShield -= shieldAbsorbed;
                actualDamage -= shieldAbsorbed;

                Debug.Log($"🛡️ [방어막] 흡수: {shieldAbsorbed:F1}HP, 남은 방어막: {DefenseShield:F1}, 관통 데미지: {actualDamage:F1}");
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"🛡️ 방어막 흡수: {shieldAbsorbed}HP (남은 방어막: {DefenseShield:F1})");
            }

            // 💥 실제 데미지 적용
            if (actualDamage > 0)
            {
                float hpBefore = CurrentHp;
                CurrentHp -= actualDamage;
                float hpAfter = CurrentHp;

                Rpc_PlayHitReact();

                Debug.Log($"💥 [HP 변경] {hpBefore:F1} → {hpAfter:F1} (데미지: {actualDamage:F1})");
                Debug.Log($"📊 [총 데미지 요약] 원본: {damage:F1} → 버프: {buffedDamage:F1} → 실제: {actualDamage:F1}");
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"💥 STT 공격 피해: -{actualDamage}HP (타입: {attackType}, 텍스트: \"{originalText}\")");
            }
            else
            {
                Debug.Log($"🛡️ [완전 차단] 공격 완전 차단!");
                Debug.Log($"📊 [총 데미지 요약] 원본: {damage:F1} → 버프: {buffedDamage:F1} → 실제: 0.0 (방어막 완전 차단)");
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"🛡️ 공격 완전 차단! (타입: {attackType}, 텍스트: \"{originalText}\")");
            }

            if (CurrentHp <= 0)
            {
                CurrentHp = 0;
                IsDead = true;

                Rpc_SetDead();

                // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 부분 추가 ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
                // 게임을 끝내기 직전, HP가 0이 되었음을 UI에 마지막으로 확실하게 전달합니다.
                if (Object.HasInputAuthority)
                {
                    UIManager.Instance.UpdateHpOrb(0, GameConstants.MAX_HP);
                }
                // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 추가 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲

                Rpc_EndGame(false);
                Debug.Log($"💀 [사망] 총 데미지: {actualDamage:F1}HP로 사망");
                STTLogger.Info(STTLogger.LogCategory.Integration, "💀 STT 공격으로 사망");
            }
        }

        /// <summary>
        /// STT 실패 효과 적용 (본인에게 자해 데미지)
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void Rpc_ApplySTTFailureDamage(float damagePercent, bool isCriticalFailure)
        {
            if (IsGameOver || IsDead) return;

            float maxHp = GameConstants.MAX_HP;
            float damage = maxHp * damagePercent;

            float hpBefore = CurrentHp;
            CurrentHp -= damage;
            float hpAfter = CurrentHp;

            string failureType = isCriticalFailure ? "💀 대실패" : "⚠️ 실패";
            Debug.Log($"{failureType} [자해 데미지] {hpBefore:F1} → {hpAfter:F1} (데미지: {damage:F1}, {damagePercent * 100}% MaxHP)");
            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"{failureType} STT 실패로 자해: -{damage}HP ({damagePercent * 100}% MaxHP)");

            if (CurrentHp <= 0)
            {
                CurrentHp = 0;
                IsDead = true;

                // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 부분 추가 ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
                if (Object.HasInputAuthority)
                {
                    UIManager.Instance.UpdateHpOrb(0, GameConstants.MAX_HP);
                }
                // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 추가 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲
                
                Rpc_EndGame(false);
                STTLogger.Info(STTLogger.LogCategory.Integration, "💀 STT 실패로 사망");
            }
        }

        /// <summary>
        /// 방어 효과 적용 (RPC)
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void Rpc_ApplyDefenseEffect(string subType, float effectiveness, float duration, string originalText)
        {
            if (IsGameOver || IsDead) return;

            Debug.Log($"🛡️ [방어 RPC 시작] subType: {subType}, effectiveness: {effectiveness:F1}, duration: {duration:F1}, StateAuthority: {Object.HasStateAuthority}");

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"🛡️ 방어 효과 받음: {subType} (효과: {effectiveness:F1}, 지속: {duration:F1}초, 텍스트: \"{originalText}\")");

            // 🛡️ 실제 방어 효과 구현
            switch (subType)
            {
                case "shield":
                case "ice_shield":
                case "fire_shield":
                case "lightning_shield":
                    // 방어막 생성 (데미지 흡수) - 기존 방어막에 추가
                    float beforeShield = DefenseShield;
                    DefenseShield += effectiveness;
                    DefenseTimer = TickTimer.CreateFromSeconds(Runner, duration);
                    Debug.Log($"🛡️ [방어막 적용] {beforeShield:F1} → {DefenseShield:F1} (+{effectiveness:F1}HP, {duration:F1}초)");
                    STTLogger.Info(STTLogger.LogCategory.Integration,
                        $"🛡️ 방어막 생성: +{effectiveness:F1} (총 {DefenseShield:F1}HP, {duration:F1}초)");
                    break;

                case "dodge":
                    // 회피율 증가 (구현 예정)
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"💨 회피율 증가: {effectiveness:F1}% (구현 예정)");
                    break;

                case "reflect":
                    // 데미지 반사 (구현 예정)
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"✨ 데미지 반사: {effectiveness:F1}% (구현 예정)");
                    break;

                default:
                    // 기본 방어막
                    DefenseShield += effectiveness;
                    DefenseTimer = TickTimer.CreateFromSeconds(Runner, duration);
                    STTLogger.Info(STTLogger.LogCategory.Integration,
                        $"🛡️ 기본 방어막: +{effectiveness:F1} (총 {DefenseShield:F1}HP)");
                    break;
            }
        }

        /// <summary>
        /// 버프 효과 적용 (RPC)
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void Rpc_ApplyBuffEffect(string subType, float effectiveness, float duration, string originalText)
        {
            if (IsGameOver || IsDead) return;

            Debug.Log($"⚡ [버프 RPC 시작] subType: {subType}, effectiveness: {effectiveness:F2}, duration: {duration:F1}, StateAuthority: {Object.HasStateAuthority}");

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"⚡ 버프 효과 받음: {subType} (효과: {effectiveness:F2}x, 지속: {duration:F1}초, 텍스트: \"{originalText}\")");

            // ⚡ 실제 버프 효과 구현
            switch (subType)
            {
                case "strength":
                case "fire_power":
                case "ice_power":
                case "lightning_power":
                    // 공격력 증가 - 다음 마법을 강화
                    float beforeBuff = DamageMultiplier;
                    DamageMultiplier = effectiveness;
                    BuffTimer = TickTimer.CreateFromSeconds(Runner, duration);
                    Debug.Log($"💪 [버프 적용] {beforeBuff:F2}배 → {DamageMultiplier:F2}배 ({duration:F1}초)");
                    STTLogger.Info(STTLogger.LogCategory.Integration,
                        $"💪 공격력 버프: {effectiveness:F2}배 ({duration:F1}초)");
                    break;

                case "speed":
                    // 이동속도 증가 (구현 예정)
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"💨 이동속도 {effectiveness:F2}배 증가 (구현 예정)");
                    break;

                case "mana":
                    // 마나 회복속도 증가 (구현 예정)
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"✨ 마나 회복속도 {effectiveness:F2}배 증가 (구현 예정)");
                    break;

                case "health":
                    // 체력 회복속도 증가 (구현 예정)
                    STTLogger.Info(STTLogger.LogCategory.Integration, $"💚 체력 회복속도 {effectiveness:F2}배 증가 (구현 예정)");
                    break;

                default:
                    // 기본 공격력 버프
                    DamageMultiplier = effectiveness;
                    BuffTimer = TickTimer.CreateFromSeconds(Runner, duration);
                    STTLogger.Info(STTLogger.LogCategory.Integration,
                        $"⚡ 기본 공격력 버프: {effectiveness:F2}배 ({duration:F1}초)");
                    break;
            }
        }

        /// <summary>
        /// 힐 효과 적용 (RPC)
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void Rpc_ApplyHealEffect(string subType, float effectiveness, string originalText)
        {
            if (IsGameOver || IsDead) return;

            Debug.Log($"💚 [힐 RPC 시작] subType: {subType}, effectiveness: {effectiveness:F1}, CurrentHp: {CurrentHp:F1}, StateAuthority: {Object.HasStateAuthority}");

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"💚 힐 효과 받음: {subType} ({effectiveness:F1}HP, 텍스트: \"{originalText}\")");

            // 💚 실제 힐 효과 구현 - 10초 동안 서서히 회복
            float totalHeal = 0f;

            switch (subType)
            {
                case "instant":
                case "ice_heal":
                case "fire_heal":
                case "lightning_heal":
                    totalHeal = Mathf.Min(effectiveness, GameConstants.MAX_HP - CurrentHp);
                    break;

                case "regen":
                    totalHeal = Mathf.Min(effectiveness, GameConstants.MAX_HP - CurrentHp);
                    break;

                case "full":
                    totalHeal = GameConstants.MAX_HP - CurrentHp;
                    break;

                default:
                    totalHeal = Mathf.Min(effectiveness, GameConstants.MAX_HP - CurrentHp);
                    break;
            }

            if (totalHeal <= 0f)
            {
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    "💚 힐 적용 불필요: 이미 최대 체력 또는 회복량이 0");
                return;
            }

            StartHealOverTime(totalHeal, subType, originalText);
        }

        /// <summary>
        /// 힐 오버타임 시작 - 일정 시간 동안 서서히 회복되도록 예약
        /// </summary>
        private void StartHealOverTime(float totalHeal, string subType, string originalText)
        {
            if (Runner == null)
            {
                Debug.LogWarning("Runner가 없어 힐 오버타임을 시작할 수 없습니다.");
                return;
            }

            float availableCapacity = Mathf.Max(0f, GameConstants.MAX_HP - (CurrentHp + PendingHealAmount));
            float healToSchedule = Mathf.Min(totalHeal, availableCapacity);

            if (healToSchedule <= 0f)
            {
                STTLogger.Info(STTLogger.LogCategory.Integration,
                    "💚 힐 예약 불필요: 이미 예정된 회복으로 최대 체력 도달 예정");
                return;
            }

            PendingHealAmount += healToSchedule;
            HealTimer = TickTimer.CreateFromSeconds(Runner, healOverTimeDuration);
            HealRatePerSecond = PendingHealAmount / healOverTimeDuration;

            Debug.Log(
                $"🌿 [힐 오버타임 시작] subType: {subType}, 추가 회복: {healToSchedule:F1}HP, 총 대기: {PendingHealAmount:F1}HP, 지속: {healOverTimeDuration:F1}s");

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"🌿 힐 진행: +{healToSchedule:F1}HP (총 대기 {PendingHealAmount:F1}HP, {healOverTimeDuration:F1}초 소요, 텍스트: \"{originalText}\")");
        }

        /// <summary>
        /// 컴포넌트 해제 시 이벤트 구독 해제
        /// </summary>
        private void OnDestroy()
        {
            // SimplifiedSTTClient 이벤트 구독 해제
            if (enableSTTIntegration)
            {
                if (simplifiedSTTClient != null)
                {
                    simplifiedSTTClient.OnSTTResponseReceived -= HandleSTTSimpleResponse;
                    STTLogger.Info(STTLogger.LogCategory.Integration, "🧹 SimplifiedSTTClient 이벤트 구독 해제");
                }
            }

            // 정적 캐시 정리 (메모리 누수 방지)
            if (cachedPlayers != null)
            {
                cachedPlayers = null;
                lastCacheTime = 0f;
                STTLogger.Debug(STTLogger.LogCategory.Performance, "🧹 정적 플레이어 캐시 정리 완료");
            }

            // 현재 이펙트 참조 정리
            if (currentEffect != null)
            {
                currentEffect = null;
            }

            // STT 이펙트 정리 (독립적 관리)
            if (currentSTTEffect != null)
            {
                currentSTTEffect = null;
                sttEffectCastId = 0;
                STTLogger.Info(STTLogger.LogCategory.Integration, "🧹 OnDestroy - STT 이펙트 정리 완료");
            }

            // 지속 이펙트 정리
            if (currentBuffEffect != null)
            {
                RemoveBuffEffect();
            }
            if (currentDefenseEffect != null)
            {
                RemoveDefenseEffect();
            }

            // 상대방 참조 정리 (상호 참조 해제)
            if (Opponent != null)
            {
                if (Opponent.Opponent == this)
                {
                    Opponent.Opponent = null;
                }
                Opponent = null;
            }

            // STT 데이터 정리
            ClearCollectedSTTData();
        }

        private void SendSTTEndSignal()
        {
            if (simplifiedSTTClient == null)
            {
                STTLogger.Warning(STTLogger.LogCategory.Integration, "STT 종료 신호 전송 실패: SimplifiedSTTClient 없음");
                return;
            }

            simplifiedSTTClient.SendJsonMessage("{\"type\":\"bye\"}");
            STTLogger.Info(STTLogger.LogCategory.Integration, "🎤 STT 서버에 종료 신호 전송 (type=bye)");
        }

        /// <summary>
        /// 현재 접속한 플레이어 수 반환 (2인 전용 최적화)
        /// </summary>
        private int GetConnectedPlayerCount()
        {
            try
            {
                // Fusion Player.All 사용 (가장 정확하고 효율적)
                if (Player.All != null)
                {
                    return Player.All.Count;
                }

                // Runner를 통한 플레이어 수 확인 (네트워크 상태 기반)
                if (Runner != null && Runner.IsRunning)
                {
                    // 캐시된 플레이어가 있고 최근 데이터라면 캐시 사용
                    if (cachedPlayers != null && Time.time - lastCacheTime < CACHE_REFRESH_INTERVAL)
                    {
                        return cachedPlayers.Length;
                    }

                    // Fallback: FindObjectsByType 사용 (최후 수단)
                    var players = FindObjectsByType<Player>(FindObjectsSortMode.None);
                    return players?.Length ?? 0;
                }

                return 0;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ GetConnectedPlayerCount 실패: {ex.Message}");
                return 0;
            }
        }
        
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void Rpc_PlayWinDance(int index)
        {
            var selfPlayer = GetComponent<Player>();
            if (selfPlayer != null) selfPlayer.PlayWinReaction(index);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void Rpc_PlayHitReact()
        {
            var selfPlayer = GetComponent<Player>();
            if (selfPlayer != null) selfPlayer.PlayHitReact();
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void Rpc_SetDead()
        {
            var selfPlayer = GetComponent<Player>();
            if (selfPlayer != null) selfPlayer.PlayDeath();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.All)]
        private void Rpc_CastingEvent(bool isCasting, float remaining)
        {
            // 애니메이션
            var pl = GetComponent<Player>();
            var anim = pl != null ? pl.Animator : null;
            if (anim != null)
            {
                anim.SetBool("Cast", isCasting);
                if (isCasting) // 시작일 때만 트리거
                {
                    anim.ResetTrigger(Animator.StringToHash("CastTrigger"));
                    anim.SetTrigger(Animator.StringToHash("CastTrigger"));
                }
            }

            // UI(내 클라만)
            if (Object.HasInputAuthority && UIManager.Instance != null)
            {
                UIManager.Instance.SetCastingBar(isCasting, Mathf.Max(0f, remaining), GameConstants.MAX_CAST_TIME);
            }
        }
    }
}
