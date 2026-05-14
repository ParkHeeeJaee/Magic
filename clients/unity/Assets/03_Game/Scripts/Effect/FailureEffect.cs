using Starter.ThirdPersonCharacter;
using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    public class FailureEffect : BaseEffect
    {
        public override string EffectType => "Failure";

        private bool _isCriticalFailure = false;

        public void SetCriticalFailure(bool isCritical)
        {
            _isCriticalFailure = isCritical;
        }

        protected override void OnCastSuccess()
        {
            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"{(_isCriticalFailure ? "💀 대실패" : "⚠️ 실패")} 이펙트 시전");
        }

        protected override void OnCastFailed()
        {
        }

        protected override void OnHitTarget()
        {
            if (_ownerDuelManager != null)
            {
                float damagePercent = _isCriticalFailure ? 0.25f : 0f;
                _ownerDuelManager.Rpc_ApplySTTFailureDamage(damagePercent, _isCriticalFailure);

                STTLogger.Info(STTLogger.LogCategory.Integration,
                    $"{(_isCriticalFailure ? "💀 대실패" : "⚠️ 실패")} 효과 적용 완료");
            }
        }

        protected override float GetDefaultDamage()
        {
            return 0f;
        }
    }
}