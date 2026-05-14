using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// Vivox 채팅 시스템용 간단한 UI 컨트롤러
    /// 게임 메뉴보다 높은 우선순위로 입력 처리
    /// </summary>
    [DefaultExecutionOrder(-100)] // UIGameMenu보다 먼저 실행
    public class SimpleChatUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject chatPanel;
        [SerializeField] private ScrollRect chatScrollRect;
        [SerializeField] private Transform chatContent;
        [SerializeField] private GameObject chatMessagePrefab;
        [SerializeField] private TMP_InputField messageInputField;
        [SerializeField] private Button sendButton;
        [SerializeField] private Button toggleChatButton;
        
        [Header("Chat Settings")]
        [SerializeField] private KeyCode toggleChatKey = KeyCode.T;
        [SerializeField] private KeyCode sendMessageKey = KeyCode.Return;
        [SerializeField] private bool showChatOnStart = false;
        [SerializeField] private int maxVisibleMessages = 50;
        
        [Header("Message Styling")]
        [SerializeField] private Color playerMessageColor = Color.white;
        [SerializeField] private Color systemMessageColor = Color.yellow;
        [SerializeField] private Color otherPlayerColor = Color.cyan;
        
        private TextChatManager textChatManager;
        private NetworkChatManager networkChatManager;
        private ChatSystemIntegrator chatIntegrator;
        private bool isChatVisible;
        private List<GameObject> messageObjects = new List<GameObject>();
        
        private void Start()
        {
            Debug.Log("📋 SimpleChatUI Start() 호출됨");
            // Fusion 초기화 완료까지 대기
            StartCoroutine(InitializeChatWithDelay());
        }
        
        private System.Collections.IEnumerator InitializeChatWithDelay()
        {
            // Fusion NetworkRunner가 완전히 초기화될 때까지 대기
            yield return new WaitForSeconds(1.0f);
            
            // 자동 UI 연결 시도
            AutoConnectUI();
            
            // 채팅 매니저들 찾기
            textChatManager = TextChatManager.Instance ?? FindFirstObjectByType<TextChatManager>();
            networkChatManager = NetworkChatManager.Instance ?? FindFirstObjectByType<NetworkChatManager>();
            chatIntegrator = ChatSystemIntegrator.Instance ?? FindFirstObjectByType<ChatSystemIntegrator>();
            
            if (textChatManager == null)
            {
                Debug.LogError("❌ TextChatManager를 찾을 수 없습니다. 채팅 시스템이 초기화된 후 다시 시도하세요.");
                // 재시도 로직 추가
                StartCoroutine(RetryFindChatManager());
                yield break;
            }
            
            // UI 초기화
            InitializeUI();
            
            // 채팅 이벤트 등록
            RegisterChatEvents();
        }
        
        private System.Collections.IEnumerator RetryFindChatManager()
        {
            int retryCount = 0;
            while (textChatManager == null && retryCount < 10) // 최대 10초 대기
            {
                yield return new WaitForSeconds(1.0f);
                textChatManager = TextChatManager.Instance ?? FindFirstObjectByType<TextChatManager>();
                chatIntegrator = ChatSystemIntegrator.Instance ?? FindFirstObjectByType<ChatSystemIntegrator>();
                retryCount++;
            }
            
            if (textChatManager != null)
            {
                Debug.Log("✅ TextChatManager 재시도로 찾음!");
                InitializeUI();
                RegisterChatEvents();
            }
            else
            {
                Debug.LogError("❌ TextChatManager를 찾을 수 없습니다. 수동으로 연결하세요.");
            }
        }
        
        private System.Collections.IEnumerator DelayedScrollSetup()
        {
            // 2프레임 대기 (UI가 완전히 초기화될 때까지)
            yield return null;
            yield return null;
            
            if (chatScrollRect != null)
            {
                try
                {
                    // Viewport와 Content 재검증 및 설정
                    if (chatScrollRect.viewport == null && chatContent != null)
                    {
                        var viewport = chatContent.parent?.parent?.GetComponent<RectTransform>();
                        if (viewport != null && viewport.name == "Viewport")
                        {
                            chatScrollRect.viewport = viewport;
                            Debug.Log("✅ ScrollRect Viewport 지연 연결됨");
                        }
                    }
                    
                    if (chatScrollRect.content == null && chatContent != null)
                    {
                        chatScrollRect.content = chatContent.GetComponent<RectTransform>();
                        Debug.Log("✅ ScrollRect Content 지연 연결됨");
                    }
                    
                    // 안전한 스크롤 설정
                    Canvas.ForceUpdateCanvases();
                    if (chatScrollRect.viewport != null && chatScrollRect.content != null)
                    {
                        chatScrollRect.verticalNormalizedPosition = 0f;
                        Debug.Log("✅ ScrollRect 초기 스크롤 설정 완료");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"⚠️ DelayedScrollSetup 실패: {e.Message}");
                }
            }
        }
        
        private void RegisterChatEvents()
        {
            if (textChatManager == null) return;
            
            // 채팅 이벤트 등록
            textChatManager.OnTextMessageReceived += OnMessageReceived;
            textChatManager.OnChatHistoryUpdated += OnChatHistoryUpdated;
            
            Debug.Log("✅ SimpleChatUI 초기화 완료");
        }
        
        private void InitializeUI()
        {
            // 초기 채팅 패널 상태
            isChatVisible = showChatOnStart;
            UpdateChatPanelVisibility();
            
            // 버튼 이벤트 등록
            if (sendButton != null)
            {
                sendButton.onClick.AddListener(SendMessage);
            }
            
            if (toggleChatButton != null)
            {
                toggleChatButton.onClick.AddListener(ToggleChat);
            }
            
            // 입력 필드 이벤트
            if (messageInputField != null)
            {
                messageInputField.onEndEdit.AddListener(OnInputEndEdit);
            }
            
            // 스크롤 뷰 초기화 (다음 프레임에서 처리)
            if (chatScrollRect != null)
            {
                StartCoroutine(DelayedScrollSetup());
            }
        }
        
        private void Update()
        {
            // 게임 메뉴가 열려있으면 채팅 입력 차단
            var gameMenu = FindFirstObjectByType<UIGameMenu>();
            if (gameMenu != null && gameMenu.PanelGroup != null && gameMenu.PanelGroup.alpha > 0.5f)
            {
                return; // 게임 메뉴가 활성화된 상태에서는 채팅 처리하지 않음
            }
            
            // 채팅 토글 키 (T키)
            if (Input.GetKeyDown(toggleChatKey))
            {
                Debug.Log($"🔤 {toggleChatKey} 키 입력 감지됨");
                ToggleChat();
            }
            
            // ESC 키로 채팅 닫기 (채팅이 열려있을 때 최우선 처리)
            if (Input.GetKeyDown(KeyCode.Escape) && isChatVisible)
            {
                HideChat();
                // Input 이벤트 소비 (다른 스크립트가 처리하지 못하도록)
                Input.ResetInputAxes();
                return;
            }
            
            // 채팅 입력창이 활성화된 상태에서 Enter 키 처리
            if (isChatVisible && messageInputField != null && messageInputField.isFocused)
            {
                if (Input.GetKeyDown(sendMessageKey))
                {
                    SendMessage();
                    // Enter 키 이벤트 소비
                    Input.ResetInputAxes();
                }
            }
        }
        
        /// <summary>
        /// 채팅 패널 표시/숨김 토글
        /// </summary>
        public void ToggleChat()
        {
            Debug.Log($"📋 ToggleChat 호출됨 - 현재 상태: {isChatVisible} → {!isChatVisible}");
            isChatVisible = !isChatVisible;
            UpdateChatPanelVisibility();
        }
        
        /// <summary>
        /// 채팅 패널 표시
        /// </summary>
        public void ShowChat()
        {
            isChatVisible = true;
            UpdateChatPanelVisibility();
        }
        
        /// <summary>
        /// 채팅 패널 숨기기
        /// </summary>
        public void HideChat()
        {
            isChatVisible = false;
            UpdateChatPanelVisibility();
        }
        
        private void UpdateChatPanelVisibility()
        {
            if (chatPanel != null)
            {
                chatPanel.SetActive(isChatVisible);
            }
            
            // 채팅이 보일 때 입력 필드에 포커스
            if (isChatVisible && messageInputField != null)
            {
                messageInputField.Select();
                messageInputField.ActivateInputField();
            }
        }
        
        /// <summary>
        /// 메시지 전송
        /// </summary>
        public void SendMessage()
        {
            if (messageInputField == null || chatIntegrator == null) return;
            
            string message = messageInputField.text.Trim();
            if (string.IsNullOrEmpty(message)) return;
            
            // 메시지 전송
            chatIntegrator.SendTextMessage(message);
            bool success = true; // TextChatManager는 동기 처리
            
            if (success)
            {
                // 입력 필드 클리어
                messageInputField.text = "";
                
                // 포커스 유지
                messageInputField.Select();
                messageInputField.ActivateInputField();
            }
        }
        
        private void OnInputEndEdit(string text)
        {
            // Enter 키로 메시지 전송
            if (Input.GetKeyDown(sendMessageKey) && !string.IsNullOrEmpty(text.Trim()))
            {
                SendMessage();
            }
        }
        
        /// <summary>
        /// 메시지 수신 이벤트
        /// </summary>
        private void OnMessageReceived(string senderName, string message)
        {
            // UI에서는 별도로 처리하지 않음 (OnChatHistoryUpdated에서 처리)
            Debug.Log($"💬 UI: 메시지 수신 - [{senderName}] {message}");
        }
        
        /// <summary>
        /// 채팅 히스토리 업데이트 이벤트
        /// </summary>
        private void OnChatHistoryUpdated(List<ChatMessage> chatHistory)
        {
            RefreshChatDisplay(chatHistory);
        }
        
        /// <summary>
        /// 채팅 메시지 표시 새로고침
        /// </summary>
        private void RefreshChatDisplay(List<ChatMessage> messages)
        {
            if (chatContent == null || chatMessagePrefab == null) return;
            
            // 기존 메시지 오브젝트 안전하게 제거
            SafeDestroyMessageObjects();
            
            // 새 메시지들 생성
            int startIndex = Mathf.Max(0, messages.Count - maxVisibleMessages);
            
            for (int i = startIndex; i < messages.Count; i++)
            {
                CreateMessageUI(messages[i]);
            }
            
            // 스크롤을 맨 아래로
            ScrollToBottom();
        }
        
        /// <summary>
        /// 메시지 UI 오브젝트 생성
        /// </summary>
        private void CreateMessageUI(ChatMessage message)
        {
            if (chatMessagePrefab == null || chatContent == null) return;
            
            GameObject messageObj = Instantiate(chatMessagePrefab, chatContent);
            messageObjects.Add(messageObj);
            
            // 메시지 텍스트 설정
            var textComponent = messageObj.GetComponentInChildren<TextMeshProUGUI>();
            if (textComponent != null)
            {
                // 메시지 포맷: [HH:MM:SS] 이름: 메시지
                string displayText;
                if (message.isSystemMessage)
                {
                    displayText = $"[{message.timestamp}] {message.message}";
                    textComponent.color = systemMessageColor;
                }
                else
                {
                    displayText = $"[{message.timestamp}] {message.senderName}: {message.message}";
                    
                    // 색상 설정
                    if (message.senderName == (chatIntegrator?.DisplayName ?? "LocalPlayer"))
                    {
                        textComponent.color = playerMessageColor;
                    }
                    else
                    {
                        textComponent.color = otherPlayerColor;
                    }
                }
                
                textComponent.text = displayText;
            }
        }
        
        /// <summary>
        /// 스크롤을 맨 아래로
        /// </summary>
        private void ScrollToBottom()
        {
            if (chatScrollRect != null && chatScrollRect.viewport != null && chatScrollRect.content != null)
            {
                try
                {
                    Canvas.ForceUpdateCanvases();
                    chatScrollRect.verticalNormalizedPosition = 0f;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"⚠️ ScrollToBottom 실패: {e.Message}");
                }
            }
        }
        
        /// <summary>
        /// UI 요소 자동 연결 (Inspector에서 수동 연결이 안된 경우)
        /// </summary>
        private void AutoConnectUI()
        {
            // ChatCanvas 하위에서 자동으로 UI 요소들을 찾아서 연결
            Transform root = transform;
            
            // ChatPanel 찾기
            if (chatPanel == null)
            {
                Transform found = root.Find("ChatPanel");
                if (found != null)
                {
                    chatPanel = found.gameObject;
                    Debug.Log("✅ ChatPanel 자동 연결됨");
                }
            }
            
            // 단순화된 구조: ScrollRect 없이 직접 ChatContent 사용
            if (chatContent == null)
            {
                Transform found = root.Find("ChatPanel/ChatContent");
                if (found != null)
                {
                    chatContent = found;
                    Debug.Log("✅ ChatContent 자동 연결됨 (Simple 버전)");
                }
            }
            
            // MessageInputField 찾기
            if (messageInputField == null)
            {
                Transform found = root.Find("ChatPanel/ChatInputArea/MessageInputField");
                if (found != null)
                {
                    messageInputField = found.GetComponent<TMP_InputField>();
                    Debug.Log("✅ MessageInputField 자동 연결됨");
                }
            }
            
            // SendButton 찾기
            if (sendButton == null)
            {
                Transform found = root.Find("ChatPanel/ChatInputArea/SendButton");
                if (found != null)
                {
                    sendButton = found.GetComponent<Button>();
                    Debug.Log("✅ SendButton 자동 연결됨");
                }
            }
            
            // ToggleChatButton 찾기
            if (toggleChatButton == null)
            {
                Transform found = root.Find("ToggleChatButton");
                if (found != null)
                {
                    toggleChatButton = found.GetComponent<Button>();
                    Debug.Log("✅ ToggleChatButton 자동 연결됨");
                }
            }
            
            // ChatMessagePrefab 찾기 (Resources에서 로드)
            if (chatMessagePrefab == null)
            {
                // Assets/UI/Chat/ 경로에서 프리팹 로드 시도
                chatMessagePrefab = UnityEngine.Resources.Load<GameObject>("UI/Chat/ChatMessagePrefab");
                if (chatMessagePrefab == null)
                {
                    Debug.LogWarning("⚠️ ChatMessagePrefab을 찾을 수 없습니다. Inspector에서 수동 연결하세요.");
                }
                else
                {
                    Debug.Log("✅ ChatMessagePrefab 자동 연결됨");
                }
            }
            
            // 연결 상태 확인
            bool allConnected = chatPanel != null && chatScrollRect != null && 
                              chatContent != null && messageInputField != null && 
                              sendButton != null && toggleChatButton != null;
                              
            if (allConnected)
            {
                Debug.Log("🎉 모든 UI 요소가 성공적으로 자동 연결되었습니다!");
            }
            else
            {
                Debug.LogWarning("⚠️ 일부 UI 요소가 연결되지 않았습니다. Inspector에서 수동으로 연결하세요.");
            }
        }
        
        /// <summary>
        /// 메시지 GameObject들을 안전하게 파괴
        /// </summary>
        private void SafeDestroyMessageObjects()
        {
            if (messageObjects == null) return;
            
            try
            {
                Debug.Log($"🧹 메시지 오브젝트 정리 시작 - 총 {messageObjects.Count}개");
                
                // 역순으로 제거 (리스트 수정 중 인덱스 충돌 방지)
                for (int i = messageObjects.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        var msgObj = messageObjects[i];
                        
                        // null 체크 및 파괴 상태 확인
                        if (msgObj != null && msgObj)
                        {
                            // 부모에서 분리 (Transform 계층 안전성)
                            if (msgObj.transform.parent != null)
                            {
                                msgObj.transform.SetParent(null, false);
                            }
                            
                            // 즉시 파괴 (에디터) 또는 지연 파괴 (런타임)
                            if (Application.isEditor && !Application.isPlaying)
                            {
                                DestroyImmediate(msgObj);
                            }
                            else
                            {
                                Destroy(msgObj);
                            }
                        }
                        
                        // 리스트에서 제거
                        messageObjects.RemoveAt(i);
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"❌ 메시지 오브젝트 {i} 제거 중 예외: {ex.Message}");
                        
                        // 실패한 항목도 리스트에서 제거 (무한 누적 방지)
                        try
                        {
                            if (i < messageObjects.Count)
                            {
                                messageObjects.RemoveAt(i);
                            }
                        }
                        catch (System.Exception removeEx)
                        {
                            Debug.LogError($"❌ 리스트 항목 제거도 실패: {removeEx.Message}");
                        }
                    }
                }
                
                // 최종 정리
                messageObjects.Clear();
                Debug.Log("✅ 메시지 오브젝트 정리 완료");
                
                // UI 업데이트 강제 (정리 후 깨끗한 상태)
                if (chatContent != null)
                {
                    Canvas.ForceUpdateCanvases();
                }
            }
            catch (System.Exception criticalEx)
            {
                Debug.LogError($"💥 메시지 오브젝트 정리 중 치명적 예외: {criticalEx.GetType().Name} - {criticalEx.Message}");
                
                // 최후의 수단: 리스트 초기화
                try
                {
                    messageObjects?.Clear();
                }
                catch
                {
                    // 조용히 실패
                }
            }
        }
        
        /// <summary>
        /// 메모리 사용량 최적화를 위한 메시지 제한
        /// </summary>
        private void OptimizeMemoryUsage()
        {
            try
            {
                // 메시지 수가 임계치를 초과하면 오래된 것부터 제거
                const int memoryThresholdMessages = 200; // 메모리 임계치
                
                if (messageObjects.Count > memoryThresholdMessages)
                {
                    int toRemove = messageObjects.Count - maxVisibleMessages;
                    Debug.Log($"📈 메모리 최적화: {toRemove}개 메시지 제거");
                    
                    for (int i = 0; i < toRemove && messageObjects.Count > 0; i++)
                    {
                        try
                        {
                            var oldObj = messageObjects[0];
                            if (oldObj != null && oldObj)
                            {
                                Destroy(oldObj);
                            }
                            messageObjects.RemoveAt(0);
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"❌ 메모리 최적화 중 예외: {ex.Message}");
                            break; // 추가 오류 방지
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ 메모리 최적화 실패: {ex.Message}");
            }
        }

        private void OnDestroy()
        {
            try
            {
                Debug.Log("🧹 SimpleChatUI 정리 작업 시작");
                
                // 1단계: 이벤트 해제
                try
                {
                    if (textChatManager != null)
                    {
                        textChatManager.OnTextMessageReceived -= OnMessageReceived;
                        textChatManager.OnChatHistoryUpdated -= OnChatHistoryUpdated;
                        Debug.Log("✅ 이벤트 해제 완료");
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"❌ 이벤트 해제 실패: {ex.Message}");
                }
                
                // 2단계: 메시지 오브젝트 정리
                try
                {
                    SafeDestroyMessageObjects();
                    Debug.Log("✅ 메시지 오브젝트 정리 완료");
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"❌ 메시지 오브젝트 정리 실패: {ex.Message}");
                }
                
                Debug.Log("🎉 SimpleChatUI 정리 작업 완료");
            }
            catch (System.Exception criticalEx)
            {
                Debug.LogError($"💥 SimpleChatUI OnDestroy 치명적 예외: {criticalEx.GetType().Name} - {criticalEx.Message}");
            }
        }
    }
}