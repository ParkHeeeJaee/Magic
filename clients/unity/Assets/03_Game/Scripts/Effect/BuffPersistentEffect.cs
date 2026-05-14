using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 버프 지속 이펙트 - 공격력 증가, 빛나는 효과
    /// </summary>
    public class BuffPersistentEffect : PersistentEffect
    {
        [Header("버프 이펙트 설정")]
        [SerializeField] private Color buffColor = Color.yellow;
        [SerializeField] private float buffScale = 0.5f; // 버프 크기
        [SerializeField] private float pulseSpeed = 2.0f; // 맥박 효과 속도
        [SerializeField] private float pulseIntensity = 0.3f; // 맥박 강도

        private float _originalIntensity = 1.0f;
        private Renderer _renderer;

        protected override void OnActivate()
        {
            // 렌더러 컴포넌트 찾기
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                _renderer.material.color = buffColor;
                _originalIntensity = _renderer.material.color.a;
            }

            // 버프 위치: 플레이어 중심
            followOffset = new Vector3(0, 0.5f, 0);
            targetScale = buffScale; // 버프 크기 설정
            followSpeed = 50.0f; // 버프는 거의 즉시 붙어있게
            rotationSpeed = 120.0f; // 빠른 회전

            STTLogger.Info(STTLogger.LogCategory.Integration, "⚡ 버프 이펙트 시작: 빛나는 효과");
        }

        protected override void OnPersistentUpdate()
        {
            // 맥박 효과 (밝기 변화)
            if (_renderer != null)
            {
                float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseIntensity;
                Color color = _renderer.material.color;
                color.a = _originalIntensity + pulse;
                _renderer.material.color = color;
            }
        }

        protected override void OnDeactivate()
        {
            STTLogger.Info(STTLogger.LogCategory.Integration, "⚡ 버프 이펙트 종료");
        }
    }
}