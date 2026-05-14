using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

/// <summary>
/// 방 참여 팝업을 관리하는 스크립트
/// </summary>
public class JoinRoomPopUp : MonoBehaviour
{
    [Header("팝업 UI 요소")]
    public GameObject popupPanel;
    public TMP_InputField roomNameInput;
    public Button joinButton;
    public Button cancelButton;
    public Button closeButton; // X 버튼 (선택 사항)
    public Button backgroundButton; // 배경 클릭용 버튼 (선택 사항)

    [Header("에러 메시지")]
    public GameObject messageErrorPanel; // 에러 메시지 패널
    public TextMeshProUGUI errorMessageText; // 에러 메시지 텍스트
    
    [Header("대안 에러 표시")]
    public TextMeshProUGUI statusText; // 상태 텍스트 (에러 메시지 대신 사용 가능)
    
    private LobbyUIManager lobbyUIManager;
    
    private void Start()
    {
        InitializeUI();
    }
    
    private void Update()
    {
        // ESC 키 입력 감지하여 팝업 닫기
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // 팝업이 활성화되어 있을 때만 ESC 키 처리
            if (popupPanel != null && popupPanel.activeInHierarchy)
            {
                Debug.Log("🎮 ESC 키 입력 감지 - 방 참여 팝업 닫기");
                OnCancelButtonClicked();
            }
        }
    }
    
    /// <summary>
    /// UI 초기화
    /// </summary>
    private void InitializeUI()
    {
        Debug.Log("🎮 JoinRoomPopUp 초기화 시작");
        
        // LobbyUIManager 찾기
        lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();
        if (lobbyUIManager == null)
        {
            Debug.LogWarning("⚠️ LobbyUIManager를 찾을 수 없습니다!");
        }
        
        // UI 요소들 확인
        Debug.Log($"🔍 JoinRoomPopUp UI 요소 확인:");
        Debug.Log($"  - Popup Panel: {(popupPanel != null ? "✅" : "❌")}");
        Debug.Log($"  - Room Name Input: {(roomNameInput != null ? "✅" : "❌")}");
        Debug.Log($"  - Join Button: {(joinButton != null ? "✅" : "❌")}");
        Debug.Log($"  - Cancel Button: {(cancelButton != null ? "✅" : "❌")}");
        
        // 버튼 이벤트 연결
        if (joinButton != null)
        {
            joinButton.onClick.AddListener(OnJoinButtonClicked);
        }
        
        if (cancelButton != null)
        {
            cancelButton.onClick.AddListener(OnCancelButtonClicked);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCancelButtonClicked);
        }

        if (backgroundButton != null)
        {
            backgroundButton.onClick.AddListener(OnCancelButtonClicked);
        }

        // 초기 상태 설정 - 방 이름만 비워둠
        if (roomNameInput != null)
        {
            roomNameInput.text = ""; // 빈 문자열로 설정
        }
        
        // 에러 메시지 패널 초기에는 숨김
        HideErrorMessage();
        
        Debug.Log("🎮 JoinRoomPopUp 초기화 완료");
    }
    
    /// <summary>
    /// 팝업을 표시
    /// </summary>
    public void ShowPopup()
    {
        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
            
            // 팝업 표시 시 상태 초기화
            ResetToDefaultValues();
            
            // 에러 메시지 숨김
            HideErrorMessage();
        }
        
        Debug.Log("🎮 방 참여 팝업 표시");
    }
    
    /// <summary>
    /// 팝업을 숨김
    /// </summary>
    public void HidePopup()
    {
        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }
        
        Debug.Log("🎮 방 참여 팝업 숨김");
    }
    
    /// <summary>
    /// 기본값으로 리셋
    /// </summary>
    private void ResetToDefaultValues()
    {
        // 방 이름 초기화 - 빈 문자열로 설정
        if (roomNameInput != null)
        {
            roomNameInput.text = "";
        }
    }
    
    /// <summary>
    /// 방 참여 버튼 클릭 시 호출
    /// </summary>
    private void OnJoinButtonClicked()
    {
        Debug.Log("🎮 방 참여 버튼 클릭");
        
        // 입력값 가져오기
        string roomName = roomNameInput != null ? roomNameInput.text.Trim() : "";
        
        // 방 이름이 비어있는지 확인
        if (string.IsNullOrEmpty(roomName))
        {
            ShowErrorMessage("방 이름을 입력해 주세요");
            return;
        }
        
        // 방 이름 길이 확인
        if (roomName.Length < 3 || roomName.Length > 20)
        {
            ShowErrorMessage("방 이름은 3-20자 사이여야 합니다!");
            return;
        }
        
        Debug.Log($"🎮 방 참여 시도 - 방 이름: {roomName}");
        
        // GameLauncher를 통해 방 참여
        GameLauncher gameLauncher = FindFirstObjectByType<GameLauncher>();
        if (gameLauncher != null)
        {
            // GameDataManager에 방 정보 저장
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.SetRoomInfo(roomName, 2, false); // 기본값으로 설정
            }
            
            // 방 참여 시작
            StartCoroutine(JoinRoomAsync(gameLauncher, roomName));
        }
        else
        {
            Debug.LogError("❌ GameLauncher를 찾을 수 없습니다!");
            ShowErrorMessage("시스템 오류가 발생했습니다.");
        }
    }
    
    /// <summary>
    /// 취소 버튼 클릭 시 호출
    /// </summary>
    private void OnCancelButtonClicked()
    {
        Debug.Log("🎮 방 참여 취소 버튼 클릭");
        HidePopup();
    }
    
    /// <summary>
    /// 비동기로 방을 참여하는 코루틴
    /// </summary>
    /// <param name="gameLauncher">게임 런처</param>
    /// <param name="roomName">참여할 방 이름</param>
    private System.Collections.IEnumerator JoinRoomAsync(GameLauncher gameLauncher, string roomName)
    {
        // 에러 메시지 숨김
        HideErrorMessage();
        
        Debug.Log($"🎮 방 참여 시작: {roomName}");
        
        // GameLauncher의 방 참여 메서드 호출
        gameLauncher.JoinRoomByName(roomName);
        
        // GameLauncher에서 콜백으로 성공/실패를 알려줄 때까지 대기
        // 실제 구현에서는 GameLauncher가 OnRoomJoinedSuccessfully() 또는 OnRoomJoinFailed()를 호출
        
        yield return null; // 한 프레임 대기
    }
    
    /// <summary>
    /// 방 참여 성공 시 호출 (GameLauncher에서 호출)
    /// </summary>
    public void OnRoomJoinedSuccessfully()
    {
        Debug.Log("✅ 방 참여 성공 - 팝업 닫기");
        HidePopup();
    }
    
    /// <summary>
    /// 방 참여 실패 시 호출 (GameLauncher에서 호출)
    /// </summary>
    /// <param name="errorMessage">에러 메시지</param>
    public void OnRoomJoinFailed(string errorMessage)
    {
        Debug.LogError($"❌ 방 참여 실패: {errorMessage}");
        
        // 사용자 친화적인 메시지로 변환
        string userFriendlyMessage = "해당하는 방을 찾을 수 없습니다.";
        ShowErrorMessage(userFriendlyMessage);
    }
    
    /// <summary>
    /// 에러 메시지를 표시
    /// </summary>
    /// <param name="message">표시할 에러 메시지</param>
    private void ShowErrorMessage(string message)
    {
        Debug.LogWarning($"⚠️ 에러 메시지 표시 시도: {message}");
        
        // 방법 1: 전용 에러 메시지 패널 사용
        if (messageErrorPanel != null && errorMessageText != null)
        {
            Debug.Log($"✅ 전용 에러 패널 사용: {messageErrorPanel.name}");
            messageErrorPanel.SetActive(true);
            errorMessageText.text = message;
        }
        else
        {
            Debug.LogWarning("⚠️ 전용 에러 패널이 할당되지 않음 - 대안 방법 사용");
        }
        
        // 방법 2: 상태 텍스트 사용 (대안)
        if (statusText != null)
        {
            Debug.Log($"✅ 상태 텍스트 사용: {statusText.name}");
            statusText.text = $"❌ {message}";
            statusText.color = Color.red;
        }
        else
        {
            Debug.LogWarning("⚠️ 상태 텍스트도 할당되지 않음");
        }
        
        // 방법 3: 콘솔에 강조 표시
        Debug.LogError($"🚨 에러: {message}");
        
        // 2초 후 에러 메시지 자동 숨김
        StartCoroutine(HideErrorMessageAfterDelay(2f));
    }
    
    /// <summary>
    /// 에러 메시지를 숨김
    /// </summary>
    private void HideErrorMessage()
    {
        // 방법 1: 전용 에러 메시지 패널 숨김
        if (messageErrorPanel != null)
        {
            messageErrorPanel.SetActive(false);
        }
        
        // 방법 2: 상태 텍스트 초기화
        if (statusText != null)
        {
            statusText.text = "";
            statusText.color = Color.white;
        }
    }
    
    /// <summary>
    /// 지정된 시간 후 에러 메시지를 숨기는 코루틴
    /// </summary>
    /// <param name="delay">지연 시간 (초)</param>
    private System.Collections.IEnumerator HideErrorMessageAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideErrorMessage();
    }
}
