using Starter.ThirdPersonCharacter;
using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 모든 스킬 이펙트의 기본 클래스
    /// MoveEffect를 포함하여 모든 이펙트가 상속받아 사용
    /// </summary>
    public abstract class BaseEffect : MonoBehaviour
    {
        [Header("기본 이펙트 설정")]
        [SerializeField] protected float speed = 5f;
        [SerializeField] protected float initialScale = 0.2f;
        [SerializeField] protected float scaleIncreaseRate = 0.001f;
        [SerializeField] protected float maxCastingScale = 1.0f;

        [Header("타겟 도달 설정")]
        [SerializeField] protected float hitDistanceThreshold = 1.0f;
        [SerializeField] protected float maxSpeedMultiplier = 3.0f;
        [SerializeField] protected float accelerationRate = 0.2f;

        // 공통 상태 변수
        protected Player _target;
        protected DuelManager _ownerDuelManager;
        protected bool _isEffectActive = false;
        protected bool _hasHitTarget = false;
        protected float _createdAtTime;
        protected float _effectMultiplier = 1.0f; // Score 기반 효과 배율

        // 이펙트 타입 (하위 클래스에서 오버라이드)
        public abstract string EffectType { get; }

        /// <summary>
        /// 타겟 설정
        /// </summary>
        public virtual void SetTarget(Player target)
        {
            _target = target;
        }


        /// <summary>
        /// 소유자 DuelManager 설정
        /// </summary>
        public virtual void SetOwner(DuelManager owner)
        {
            _ownerDuelManager = owner;
        }

        /// <summary>
        /// Score 기반 효과 배율 설정
        /// </summary>
        public virtual void SetEffectMultiplier(float multiplier)
        {
            _effectMultiplier = multiplier;
            STTLogger.Debug(STTLogger.LogCategory.Integration,
                $"🎯 {EffectType} 이펙트 배율 설정: {multiplier:F1}x");
        }

        /// <summary>
        /// 캐스팅 성공/실패에 따른 이펙트 시작
        /// </summary>
        public virtual void Cast(bool success)
        {
            if (success && _target != null)
            {
                transform.SetParent(null, worldPositionStays: true);
                _isEffectActive = true;
                _createdAtTime = Time.time;

                STTLogger.Debug(STTLogger.LogCategory.Integration,
                    $"🚀 {EffectType} 이펙트 시전 시작 - 타겟: {_target.name}");

                OnCastSuccess();

                // 안전장치: 10초 후에도 타겟 도달 못하면 자동 삭제
                Destroy(gameObject, 10f);
            }
            else
            {
                STTLogger.Debug(STTLogger.LogCategory.Integration,
                    $"❌ {EffectType} 이펙트 시전 실패");

                OnCastFailed();
                Destroy(gameObject);
            }
        }

        protected virtual void Update()
        {
            if (_isEffectActive)
            {
                ChaseTarget();
            }
            else
            {
                // 시전 중 크기 증가 (최대 크기 제한)
                Vector3 currentScale = transform.localScale;
                if (currentScale.x < maxCastingScale)
                {
                    transform.localScale = new Vector3(
                        Mathf.Min(currentScale.x + scaleIncreaseRate, maxCastingScale),
                        Mathf.Min(currentScale.y + scaleIncreaseRate, maxCastingScale),
                        Mathf.Min(currentScale.z + scaleIncreaseRate, maxCastingScale));
                }
            }
        }

        /// <summary>
        /// 타겟 추적 로직
        /// </summary>
        protected virtual void ChaseTarget()
        {
            if (_hasHitTarget) return;

            // 타겟이 없거나 파괴되면 이펙트 제거
            if (_target == null)
            {
                Debug.LogWarning($"⚠️ [ChaseTarget] {EffectType} 타겟 손실 - 이펙트 제거");
                DestroyEffect();
                return;
            }

            Vector3 direction = _target.transform.position - transform.position;
            float distanceSquared = direction.sqrMagnitude;

            // 타겟에 도달했는지 확인
            if (distanceSquared <= hitDistanceThreshold * hitDistanceThreshold)
            {
                HitTarget();
                return;
            }

            // 최소 이동 거리 체크
            if (distanceSquared > 0.001f)
            {
                // 시간에 따른 속도 증가
                float timeElapsed = Time.time - _createdAtTime;
                float speedMultiplier = Mathf.Min(maxSpeedMultiplier, 1f + accelerationRate * timeElapsed);

                // 이동 처리
                transform.forward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
                transform.position = Vector3.MoveTowards(transform.position, _target.transform.position,
                    speed * speedMultiplier * Time.deltaTime);

                // 추적 중 업데이트 (하위 클래스에서 오버라이드 가능)
                OnChasing(speedMultiplier);
            }
        }

        /// <summary>
        /// 타겟에 도달했을 때 처리
        /// </summary>
        protected virtual void HitTarget()
        {
            if (_hasHitTarget) return;
            _hasHitTarget = true;

            Debug.Log($"💥 [HitTarget] {EffectType} 이펙트가 타겟 도달! (Owner: {_ownerDuelManager != null})");
            STTLogger.Debug(STTLogger.LogCategory.Integration,
                $"💥 {EffectType} 이펙트가 타겟에 도달!");

            // 소유자만 데미지 적용 (중복 방지)
            if (_ownerDuelManager != null)
            {
                Debug.Log($"✅ [HitTarget] 소유자 확인됨 - 데미지 적용");

                // 타겟의 DuelManager 찾기
                var targetDuelManager = _target.GetComponent<DuelManager>();
                if (targetDuelManager != null)
                {
                    ApplyDamageToTarget(targetDuelManager);
                }
                else
                {
                    STTLogger.Error(STTLogger.LogCategory.Integration, "타겟에서 DuelManager 컴포넌트를 찾을 수 없음");
                }

                // 소유자 정리
                _ownerDuelManager.ClearCurrentEffect();
            }
            else
            {
                Debug.Log($"⏭️ [HitTarget] 소유자 없음 - 데미지 적용 건너뜀 (시각 효과만)");
            }

            // 타격 효과 실행 (하위 클래스에서 오버라이드)
            OnHitTarget();

            // 이펙트 제거
            DestroyEffect();
        }

        /// <summary>
        /// 타겟에게 데미지 적용
        /// </summary>
        protected virtual void ApplyDamageToTarget(DuelManager targetDuelManager)
        {
            // 기본 데미지에 배율 적용
            float baseDamage = GetDefaultDamage();
            float finalDamage = baseDamage * _effectMultiplier;

            Debug.Log($"⚔️ [BaseEffect] 데미지 계산: 기본 {baseDamage} x 배율 {_effectMultiplier:F2} = {finalDamage:F1}");
            Debug.Log($"📤 [BaseEffect] RPC 호출: Rpc_ApplySTTDamage({finalDamage:F1}, {EffectType}, ...)");

            // STT 데미지 RPC 사용 (All → All이라 작동함)
            targetDuelManager.Rpc_ApplySTTDamage(finalDamage, EffectType, $"{EffectType} effect hit");

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"⚔️ {EffectType} 데미지 적용: {finalDamage:F1} (기본:{baseDamage} x 배율:{_effectMultiplier:F1})");
        }


        /// <summary>
        /// 이펙트 제거
        /// </summary>
        protected virtual void DestroyEffect()
        {
            float destroyDelay = GetDestroyDelay();
            Destroy(gameObject, destroyDelay);
        }

        // ============ 하위 클래스에서 오버라이드할 메서드들 ============

        /// <summary>
        /// 캐스팅 성공 시 호출 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual void OnCastSuccess()
        {
            // 하위 클래스에서 스킬별 시전 효과 구현
        }

        /// <summary>
        /// 캐스팅 실패 시 호출 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual void OnCastFailed()
        {
            // 하위 클래스에서 스킬별 실패 효과 구현
        }

        /// <summary>
        /// 추적 중 호출 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual void OnChasing(float speedMultiplier)
        {
            // 하위 클래스에서 추적 중 효과 구현
        }

        /// <summary>
        /// 타겟 타격 시 호출 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual void OnHitTarget()
        {
            // 하위 클래스에서 스킬별 타격 효과 구현
        }

        /// <summary>
        /// 기본 데미지 반환 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual float GetDefaultDamage()
        {
            return 10f; // 기본값
        }

        /// <summary>
        /// 제거 지연 시간 반환 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual float GetDestroyDelay()
        {
            return 0.5f; // 기본값
        }
    }
}