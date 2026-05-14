using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 힐링 지속 이펙트 - 치유 효과, 부드러운 움직임
    /// </summary>
    public class HealPersistentEffect : PersistentEffect
    {
        [Header("힐링 이펙트 설정")]
        [SerializeField] private Color healColor = Color.green;
        [SerializeField] private float healScale = 0.5f; // 힐링 크기
        [SerializeField] private float floatAmplitude = 0.3f; // 위아래 떠다니는 높이
        [SerializeField] private float floatSpeed = 1.0f; // 떠다니는 속도
        [SerializeField] private float healDuration = 10.0f; // 힐링 연출 지속 시간 (초)

        private Vector3 _baseOffset;
        private Renderer _renderer;

        protected override void OnActivate()
        {
            // 렌더러 컴포넌트 찾기
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                _renderer.material.color = healColor;
            }

            // 힐링 위치: 플레이어 중심에서 살짝 위아래로 떠다님
            _baseOffset = new Vector3(0, 0.1f, 0);
            followOffset = _baseOffset;
            targetScale = healScale; // 힐링 크기 설정
            followSpeed = 40.0f; // 힐링도 거의 붙어있게
            rotationSpeed = 60.0f; // 중간 속도 회전

            STTLogger.Info(STTLogger.LogCategory.Integration, "💚 힐링 이펙트 시작: 치유 효과");
        }

        protected override void OnPersistentUpdate()
        {
            // 일정 시간이 지나면 자동으로 종료
            if (healDuration > 0f && GetElapsedTime() >= healDuration)
            {
                Deactivate();
                return;
            }

            // 위아래로 부드럽게 떠다니는 효과
            float floatOffset = Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
            followOffset = _baseOffset + new Vector3(0, floatOffset, 0);

            // 치유 효과 (부드러운 맥박)
            if (_renderer != null)
            {
                float heal = (Mathf.Sin(Time.time * 3.0f) + 1.0f) * 0.5f;
                Color color = Color.Lerp(healColor * 0.7f, healColor, heal);
                _renderer.material.color = color;
            }
        }

        protected override void OnDeactivate()
        {
            STTLogger.Info(STTLogger.LogCategory.Integration, "💚 힐링 이펙트 종료");
        }
    }
}
