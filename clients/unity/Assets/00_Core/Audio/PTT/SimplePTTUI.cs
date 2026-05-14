using UnityEngine;
using UnityEngine.UI;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 간단한 PTT UI 설정을 위한 헬퍼 클래스
    /// SimplePTTController와 함께 사용하여 완전한 PTT 시스템 구성
    /// </summary>
    public class SimplePTTUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button pttButton;
        [SerializeField] private Text pttButtonText;
        [SerializeField] private Image pttButtonImage;
        [SerializeField] private GameObject talkingIndicator;
        [SerializeField] private Text statusText;

        [Header("Visual Settings")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color talkingColor = Color.red;
        [SerializeField] private string normalText = "PTT";
        [SerializeField] private string talkingText = "말하는 중...";

        private SimplePTTController pttController;

        void Start()
        {
            // PTT 컨트롤러 찾기
            pttController = FindFirstObjectByType<SimplePTTController>();
            if (pttController == null)
            {
                Debug.LogWarning("[SimplePTTUI] SimplePTTController를 찾을 수 없습니다. 같은 GameObject에 추가해주세요.");
                return;
            }

            // 버튼 이벤트 연결
            SetupButton();

            // 초기 UI 상태 설정
            UpdateUI(false, "초기화 중...");

            Debug.Log("[SimplePTTUI] PTT UI 초기화 완료");
        }

        /// <summary>
        /// 버튼 이벤트 설정
        /// </summary>
        private void SetupButton()
        {
            if (pttButton != null && pttController != null)
            {
                // 버튼 클릭 이벤트: 토글 방식
                pttButton.onClick.AddListener(() => {
                    pttController.TogglePTT();
                });

                // 또는 Press/Release 방식 사용하려면:
                /*
                var eventTrigger = pttButton.gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                if (eventTrigger == null)
                    eventTrigger = pttButton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();

                // 버튼 누르기
                var pointerDown = new UnityEngine.EventSystems.EventTrigger.Entry();
                pointerDown.eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown;
                pointerDown.callback.AddListener((data) => pttController.StartTalking());
                eventTrigger.triggers.Add(pointerDown);

                // 버튼 떼기
                var pointerUp = new UnityEngine.EventSystems.EventTrigger.Entry();
                pointerUp.eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp;
                pointerUp.callback.AddListener((data) => pttController.StopTalking());
                eventTrigger.triggers.Add(pointerUp);
                */
            }
        }

        void Update()
        {
            // PTT 컨트롤러 상태에 따라 UI 업데이트
            if (pttController != null)
            {
                bool isTransmitting = pttController.IsTransmitting();
                bool isServiceReady = pttController.IsServiceReady();

                string status = isServiceReady ?
                    (isTransmitting ? "🎤 말하는 중..." : "준비 완료") :
                    "연결 중...";

                UpdateUI(isTransmitting, status);
            }
        }

        /// <summary>
        /// UI 상태 업데이트
        /// </summary>
        private void UpdateUI(bool isTalking, string statusMessage)
        {
            // 버튼 색상 변경
            if (pttButtonImage != null)
            {
                pttButtonImage.color = isTalking ? talkingColor : normalColor;
            }

            // 버튼 텍스트 변경
            if (pttButtonText != null)
            {
                pttButtonText.text = isTalking ? talkingText : normalText;
            }

            // 말하기 인디케이터
            if (talkingIndicator != null)
            {
                talkingIndicator.SetActive(isTalking);
            }

            // 상태 텍스트
            if (statusText != null)
            {
                statusText.text = statusMessage;
            }
        }

        /// <summary>
        /// UI 컴포넌트 자동 설정 (Inspector에서 호출)
        /// </summary>
        [ContextMenu("Auto Setup UI Components")]
        public void AutoSetupUI()
        {
            // 자동으로 UI 컴포넌트들을 찾아서 연결
            if (pttButton == null)
                pttButton = GetComponentInChildren<Button>();

            if (pttButtonText == null && pttButton != null)
                pttButtonText = pttButton.GetComponentInChildren<Text>();

            if (pttButtonImage == null && pttButton != null)
                pttButtonImage = pttButton.GetComponent<Image>();

            if (statusText == null)
            {
                var texts = GetComponentsInChildren<Text>();
                foreach (var text in texts)
                {
                    if (text != pttButtonText)
                    {
                        statusText = text;
                        break;
                    }
                }
            }

            Debug.Log("[SimplePTTUI] UI 컴포넌트 자동 설정 완료");
        }
    }
}