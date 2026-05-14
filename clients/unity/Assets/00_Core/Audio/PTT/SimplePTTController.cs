using UnityEngine;
using UnityEngine.UI;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 가장 간단한 PTT 컨트롤러 - 버튼/키보드로 음성 전송만
    /// VivoxPTTService를 사용하여 최소한의 PTT 기능만 제공
    /// </summary>
    public class SimplePTTController : MonoBehaviour
    {
        [Header("PTT Controls")]
        [SerializeField] private Button pttButton;
        [SerializeField] private bool enableMousePTT = true;
        [SerializeField] private int mouseButton = 0; // 0=좌클릭, 1=우클릭, 2=휠클릭

        [Header("Visual Feedback")]
        [SerializeField] private GameObject talkingIndicator;
        [SerializeField] private Text statusText;

        [Header("STT Integration")]
        [SerializeField] private bool enableSTTIntegration = true;
        [SerializeField] private SimplifiedSTTClient sttClient;

        [Header("Debug")]
        [SerializeField] private bool enableDebugLogs = true;

        private bool isTransmitting = false;
        private bool mousePTTActive = false;

        void Start()
        {
            // PTT 서비스 이벤트 구독
            if (VivoxPTTService.Instance != null)
            {
                VivoxPTTService.Instance.OnTransmitChanged += OnTransmitChanged;
                VivoxPTTService.Instance.OnReadyChanged += OnReadyChanged;
            }

            // STT 클라이언트 초기화
            if (enableSTTIntegration)
            {
                // STT 통합 활성화됨

                if (sttClient == null)
                {
                    // 모든 SimplifiedSTTClient 오브젝트 검색
                    var allSTTClients = FindObjectsByType<SimplifiedSTTClient>(FindObjectsSortMode.None);
                    // SimplifiedSTTClient 검색 완료

                    if (allSTTClients.Length > 0)
                    {
                        sttClient = allSTTClients[0];
                        // 첫 번째 SimplifiedSTTClient 선택됨
                    }
                    else
                    {
                        // 폴백: FindFirstObjectByType 시도
                        sttClient = FindFirstObjectByType<SimplifiedSTTClient>();
                        // FindFirstObjectByType 시도 완료
                    }
                }

                if (sttClient != null)
                {
                    // STT 클라이언트 연결됨
                }
                else
                {
                    Debug.LogWarning("⚠️ STT 클라이언트를 찾을 수 없음 - SimplifiedSTTClient가 Scene에 있는지 확인하세요");
                }
            }

            // UI 초기화
            SetTalkingVisual(false);
            UpdateStatusText("초기화 중...");

            // SimplePTTController 초기화 완료
        }

        void Update()
        {
            if (VivoxPTTService.Instance?.IsReady == true)
            {
                // 마우스 PTT 처리 (좌클릭 전용)
                if (enableMousePTT)
                {
                    if (Input.GetMouseButtonDown(mouseButton))
                    {
                        mousePTTActive = true;
                        UpdatePTTState();
                    }
                    else if (Input.GetMouseButtonUp(mouseButton))
                    {
                        mousePTTActive = false;
                        UpdatePTTState();
                    }
                }
            }
        }

        /// <summary>
        /// PTT 상태 업데이트 (마우스 좌클릭으로만 전송)
        /// </summary>
        private void UpdatePTTState()
        {
            bool shouldTransmit = mousePTTActive;

            if (shouldTransmit && !isTransmitting)
            {
                StartTalking();
            }
            else if (!shouldTransmit && isTransmitting)
            {
                StopTalking();
            }
        }

        void OnDestroy()
        {
            // 이벤트 해제
            if (VivoxPTTService.Instance != null)
            {
                VivoxPTTService.Instance.OnTransmitChanged -= OnTransmitChanged;
                VivoxPTTService.Instance.OnReadyChanged -= OnReadyChanged;
            }
        }

        /// <summary>
        /// 말하기 시작 (public - UI 버튼에서 호출)
        /// </summary>
        public void StartTalking()
        {
            // Vivox PTT 시작
            if (VivoxPTTService.Instance?.IsReady == true)
            {
                VivoxPTTService.Instance.SetTransmit(true);
                // PTT 시작
            }
            else
            {
                // PTT 서비스가 준비되지 않았습니다
                UpdateStatusText("서비스 준비 중...");
            }

            // STT 시작
            if (enableSTTIntegration && sttClient != null)
            {
                sttClient.StartPTT();
                // STT 녹음 시작
            }
        }

        /// <summary>
        /// 말하기 중지 (public - UI 버튼에서 호출)
        /// </summary>
        public void StopTalking()
        {
            // Vivox PTT 중지
            if (VivoxPTTService.Instance != null)
            {
                VivoxPTTService.Instance.SetTransmit(false);
                // PTT 중지
            }

            // STT 중지
            if (enableSTTIntegration && sttClient != null)
            {
                sttClient.StopPTT();
                // STT 녹음 중지
            }
        }

        /// <summary>
        /// PTT 토글 (한 번 누르면 켜지고, 다시 누르면 꺼짐)
        /// </summary>
        public void TogglePTT()
        {
            if (isTransmitting)
            {
                StopTalking();
            }
            else
            {
                StartTalking();
            }
        }

        /// <summary>
        /// PTT 상태 변경 시 호출되는 이벤트 핸들러
        /// </summary>
        private void OnTransmitChanged(bool transmitting)
        {
            isTransmitting = transmitting;
            SetTalkingVisual(transmitting);
            UpdateStatusText(transmitting ? "🎤 말하는 중..." : "대기 중");
            // PTT 상태 변경됨
        }

        /// <summary>
        /// PTT 서비스 준비 상태 변경 시 호출되는 이벤트 핸들러
        /// </summary>
        private void OnReadyChanged(bool ready)
        {
            string statusMessage = ready ? "준비 완료 - PTT 사용 가능" : "연결 중...";
            UpdateStatusText(statusMessage);
            if (ready)
            {
                Debug.Log($"[SimplePTTController] ✅ PTT 준비 완료 - 사용 가능");
            }
        }

        /// <summary>
        /// 말하기 상태 시각적 표시
        /// </summary>
        private void SetTalkingVisual(bool talking)
        {
            // 말하기 표시 아이콘 활성화/비활성화
            if (talkingIndicator != null)
            {
                talkingIndicator.SetActive(talking);
            }

            // 버튼 색상 변경
            if (pttButton != null)
            {
                var colors = pttButton.colors;
                colors.normalColor = talking ? Color.red : Color.white;
                colors.highlightedColor = talking ? Color.red : Color.gray;
                pttButton.colors = colors;
            }
        }

        /// <summary>
        /// 상태 텍스트 업데이트
        /// </summary>
        private void UpdateStatusText(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }

        /// <summary>
        /// 현재 PTT 상태 확인
        /// </summary>
        public bool IsTransmitting()
        {
            return isTransmitting;
        }

        /// <summary>
        /// PTT 서비스 준비 상태 확인
        /// </summary>
        public bool IsServiceReady()
        {
            return VivoxPTTService.Instance?.IsReady ?? false;
        }

        /// <summary>
        /// 디버그 로그 출력
        /// </summary>
        private void DebugLog(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[SimplePTTController] {message}");
            }
        }

        /// <summary>
        /// 현재 상태 출력 (디버그용)
        /// </summary>
        [ContextMenu("Print PTT Status")]
        public void PrintStatus()
        {
            Debug.Log("=== SimplePTTController 상태 ===");
            Debug.Log($"전송 중: {isTransmitting}");
            Debug.Log($"서비스 준비됨: {IsServiceReady()}");
            Debug.Log($"마우스 PTT 활성화: {enableMousePTT}");
            Debug.Log($"마우스 버튼: {mouseButton} (0=좌클릭)");

            if (VivoxPTTService.Instance != null)
            {
                Debug.Log($"PTT 서비스 전송 상태: {VivoxPTTService.Instance.IsTransmitting}");
                Debug.Log($"PTT 서비스 준비 상태: {VivoxPTTService.Instance.IsReady}");
            }
            else
            {
                Debug.Log("PTT 서비스 인스턴스 없음");
            }
        }
    }
}