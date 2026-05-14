using Starter.ThirdPersonCharacter;
using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 기본 마법 이펙트 - BaseEffect를 상속
    /// </summary>
    public class MoveEffect : BaseEffect
{
        // 이펙트 타입 오버라이드
        public override string EffectType => "Magic";

        [Header("Magic 이펙트 전용 설정")]
        [SerializeField] private Color magicColor = Color.blue;
        /// <summary>
        /// 캐스팅 성공 시 Magic 이펙트 시작
        /// </summary>
        protected override void OnCastSuccess()
        {
            STTLogger.Debug(STTLogger.LogCategory.Integration, "✨ Magic 이펙트 시전 성공");

            // Magic 이펙트 전용 로직 (예: 색상 변경, 파티클 시작 등)
            var renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = magicColor;
            }
        }

        /// <summary>
        /// Magic 이펙트 추적 중 효과
        /// </summary>
        protected override void OnChasing(float speedMultiplier)
        {
            // Magic 이펙트는 속도에 따라 크기가 변함
            float sizeMultiplier = 1f + (speedMultiplier - 1f) * 0.1f;
            transform.localScale = Vector3.one * initialScale * sizeMultiplier;
        }

        /// <summary>
        /// Magic 이펙트 타격 시 효과
        /// </summary>
        protected override void OnHitTarget()
        {
            STTLogger.Debug(STTLogger.LogCategory.Integration, "💫 Magic 이펙트 타격!");

            // Magic 이펙트 전용 타격 효과 (예: 파티클, 사운드 등)
            // 여기에 Magic 전용 파티클이나 특수 효과 추가 가능
        }

        /// <summary>
        /// Magic 이펙트 기본 데미지
        /// </summary>
        protected override float GetDefaultDamage()
        {
            return 15f; // Magic 이펙트는 기본 15 데미지
        }

        /// <summary>
        /// Magic 이펙트 제거 지연 시간
        /// </summary>
        protected override float GetDestroyDelay()
        {
            return 0.8f; // Magic 이펙트는 0.8초 후 제거
        }
    }
}
