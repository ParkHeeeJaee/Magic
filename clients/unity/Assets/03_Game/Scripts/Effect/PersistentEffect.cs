using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 지속형 이펙트 클래스 - 버프/방어/힐링 등 플레이어를 따라다니는 지속 이펙트용
    /// BaseEffect와 달리 공격하지 않고 지속 시간 동안 플레이어 주변에서 유지됨
    /// </summary>
    public class PersistentEffect : MonoBehaviour
    {
        [Header("지속 이펙트 설정")]
        [SerializeField] protected float initialScale = 0.2f;
        [SerializeField] protected float targetScale = 1.0f;
        [SerializeField] protected float scaleSpeed = 2.0f;

        [Header("플레이어 추적 설정")]
        [SerializeField] protected Vector3 followOffset = new Vector3(0, 0.8f, 0); // 플레이어 중심 (허리 높이)
        [SerializeField] protected float followSpeed = 30.0f; // 추적 속도 (매우 빠르게 - 거의 붙어있는 느낌)
        [SerializeField] protected float rotationSpeed = 90.0f; // 회전 속도 (도/초)

        // 상태 변수
        protected bool _isActive = false;
        protected float _createdAtTime;
        protected string _effectType;
        protected Player _targetPlayer; // 따라다닐 플레이어

        /// <summary>
        /// 이펙트 활성화
        /// </summary>
        public virtual void Activate(string effectType, Player targetPlayer = null)
        {
            _effectType = effectType;
            _isActive = true;
            _createdAtTime = Time.time;
            _targetPlayer = targetPlayer;

            // 초기 크기 설정
            transform.localScale = Vector3.one * initialScale;

            // 플레이어가 있으면 초기 위치 설정
            if (_targetPlayer != null)
            {
                transform.position = _targetPlayer.transform.position + followOffset;
            }

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"✨ 지속 이펙트 활성화: {effectType} (플레이어: {_targetPlayer?.name ?? "없음"})");

            OnActivate();
        }

        /// <summary>
        /// 이펙트 비활성화
        /// </summary>
        public virtual void Deactivate()
        {
            if (!_isActive) return;

            _isActive = false;

            STTLogger.Info(STTLogger.LogCategory.Integration,
                $"🔥 지속 이펙트 비활성화: {_effectType}");

            OnDeactivate();

            // GameObject 파괴
            Destroy(gameObject);
        }

        protected virtual void Update()
        {
            if (!_isActive) return;

            // 플레이어 추적
            FollowPlayer();

            // 크기 애니메이션 (부드럽게 목표 크기로)
            if (Vector3.Distance(transform.localScale, Vector3.one * targetScale) > 0.01f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale,
                    Vector3.one * targetScale, scaleSpeed * Time.deltaTime);
            }

            // 지속 효과 업데이트 (하위 클래스에서 오버라이드)
            OnPersistentUpdate();
        }

        /// <summary>
        /// 플레이어 추적 로직
        /// </summary>
        protected virtual void FollowPlayer()
        {
            if (_targetPlayer == null) return;

            // 목표 위치 계산
            Vector3 targetPosition = _targetPlayer.transform.position + followOffset;

            // 부드러운 이동
            transform.position = Vector3.Lerp(transform.position, targetPosition,
                followSpeed * Time.deltaTime);

            // 자연스러운 Y축 회전 (버프/방어 이펙트가 돌면서 멋있게 보임)
            transform.Rotate(0, rotationSpeed * Time.deltaTime, 0);
        }

        /// <summary>
        /// 활성화 시 호출 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual void OnActivate()
        {
            // 하위 클래스에서 구현
        }

        /// <summary>
        /// 비활성화 시 호출 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual void OnDeactivate()
        {
            // 하위 클래스에서 구현
        }

        /// <summary>
        /// 지속 중 매 프레임 호출 (하위 클래스에서 오버라이드)
        /// </summary>
        protected virtual void OnPersistentUpdate()
        {
            // 하위 클래스에서 구현 (회전, 파티클 등)
        }

        /// <summary>
        /// 활성화 여부 확인
        /// </summary>
        public bool IsActive()
        {
            return _isActive;
        }

        /// <summary>
        /// 생성 시간부터 경과 시간 반환
        /// </summary>
        public float GetElapsedTime()
        {
            return _isActive ? Time.time - _createdAtTime : 0f;
        }

        /// <summary>
        /// 이펙트 타입 반환
        /// </summary>
        public string GetEffectType()
        {
            return _effectType;
        }
    }
}