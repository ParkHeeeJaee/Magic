using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 방어 지속 이펙트 - 보호막 효과, 안정적인 회전
    /// </summary>
    public class DefensePersistentEffect : PersistentEffect
    {
        [Header("방어 이펙트 설정")]
        [SerializeField] private Color defenseColor = Color.blue;
        [SerializeField] private float shieldScale = 0.5f; // 방어막 크기
        [SerializeField] private float shieldAlpha = 0.7f; // 방어막 투명도

        private Renderer _renderer;

        protected override void OnActivate()
        {
            // 렌더러 컴포넌트 찾기
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                Color color = defenseColor;
                color.a = shieldAlpha;
                _renderer.material.color = color;
            }

            // 방어 위치: 플레이어 중심, 좀 더 큰 크기
            followOffset = new Vector3(0, 0f, 0);
            targetScale = shieldScale;
            followSpeed = 45.0f; // 방어는 거의 붙어있게 (안정적)
            rotationSpeed = 45.0f; // 느린 회전 (안정감)

            STTLogger.Info(STTLogger.LogCategory.Integration, "🛡️ 방어 이펙트 시작: 보호막 효과");
        }

        protected override void OnPersistentUpdate()
        {
            // 보호막 효과 (약간의 크기 변화)
            float breathe = Mathf.Sin(Time.time * 1.5f) * 0.05f + 1.0f;
            transform.localScale = Vector3.one * targetScale * breathe;
        }

        protected override void OnDeactivate()
        {
            STTLogger.Info(STTLogger.LogCategory.Integration, "🛡️ 방어 이펙트 종료");
        }
    }
}