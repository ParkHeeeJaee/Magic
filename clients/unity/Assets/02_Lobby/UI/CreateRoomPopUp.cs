using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

/// <summary>
/// 방 생성 팝업을 관리하는 스크립트
/// CustomToggle을 비밀방 설정용으로 사용
/// </summary>
public class CreateRoomPopUp : MonoBehaviour
{
    [Header("팝업 UI 요소")]
    public GameObject popupPanel;
    public TMP_InputField roomNameInput;
    public Button createButton;
    public Button cancelButton;
    public Button closeButton; // X 버튼 (선택 사항)
    public Button backgroundButton; // 배경 클릭용 버튼 (선택 사항)

    [Header("비밀방 설정")]
    public CustomToggle customToggle; // 비밀방 설정용 체크박스
    public TextMeshProUGUI roomTypeText; // "공개방" / "비밀방" 텍스트 (선택사항)
    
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
                Debug.Log("🎮 ESC 키 입력 감지 - 방 생성 팝업 닫기");
                OnCancelButtonClicked();
            }
        }
    }
    
    /// <summary>
    /// UI 초기화
    /// </summary>
    private void InitializeUI()
    {
        Debug.Log("🎮 CreateRoomPopUp 초기화 시작");
        
        // LobbyUIManager 찾기
        lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();
        if (lobbyUIManager == null)
        {
            Debug.LogWarning("⚠️ LobbyUIManager를 찾을 수 없습니다!");
        }
        
        // UI 요소들 확인
        Debug.Log($"🔍 CreateRoomPopUp UI 요소 확인:");
        Debug.Log($"  - Popup Panel: {(popupPanel != null ? "✅" : "❌")}");
        Debug.Log($"  - Room Name Input: {(roomNameInput != null ? "✅" : "❌")}");
        Debug.Log($"  - Create Button: {(createButton != null ? "✅" : "❌")}");
        Debug.Log($"  - Cancel Button: {(cancelButton != null ? "✅" : "❌")}");
        Debug.Log($"  - Custom Toggle (비밀방): {(customToggle != null ? "✅" : "❌")}");
        Debug.Log($"  - Room Type Text: {(roomTypeText != null ? "✅" : "❌")}");
        
        // 버튼 이벤트 연결
        if (createButton != null)
        {
            createButton.onClick.AddListener(OnCreateButtonClicked);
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

        // 커스텀 체크박스 이벤트 연결 (비밀방 설정용)
        if (customToggle != null)
        {
            customToggle.OnValueChanged.AddListener(OnToggleValueChanged);
            Debug.Log("✅ CustomToggle (비밀방 설정) 이벤트 연결됨");
        }
        else
        {
            Debug.LogError("❌ CustomToggle (비밀방 설정)이 할당되지 않았습니다!");
        }
        
        // 초기 상태 설정 - 방 이름만 비워둠 (최대 인원은 2명 고정)
        if (roomNameInput != null)
        {
            roomNameInput.text = ""; // 빈 문자열로 설정
        }
        
        // 비밀방 설정 초기화 (기본값: 공개방)
        if (customToggle != null)
        {
            customToggle.SetIsOn(false); // false = 공개방, true = 비밀방
        }
        
        // 에러 메시지 패널 초기에는 숨김
        HideErrorMessage();
        
        Debug.Log("🎮 CreateRoomPopUp 초기화 완료");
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
        
        Debug.Log("🎮 방 생성 팝업 표시");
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
        
        Debug.Log("🎮 방 생성 팝업 숨김");
    }
    
    /// <summary>
    /// 기본값으로 리셋
    /// </summary>
    private void ResetToDefaultValues()
    {
        // 방 이름 초기화 - 빈 문자열로 설정 (최대 인원은 2명 고정)
        if (roomNameInput != null)
        {
            roomNameInput.text = "";
        }
        
        // 비밀방 설정 초기화 (기본값: 공개방)
        if (customToggle != null)
        {
            customToggle.SetIsOn(false);
        }
    }
    
    /// <summary>
    /// 커스텀 체크박스 값이 변경될 때 호출 (비밀방 설정)
    /// </summary>
    /// <param name="isOn">체크박스 상태</param>
    private void OnToggleValueChanged(bool isOn)
    {
        if (isOn)
        {
            Debug.Log("🔒 비밀방 설정이 활성화되었습니다!");
            if (roomTypeText != null)
            {
                roomTypeText.text = "비밀방";
            }
        }
        else
        {
            Debug.Log("🌐 공개방 설정이 활성화되었습니다!");
            if (roomTypeText != null)
            {
                roomTypeText.text = "공개방";
            }
        }
    }
    
    /// <summary>
    /// 방 생성 버튼 클릭 시 호출
    /// </summary>
    private void OnCreateButtonClicked()
    {
        Debug.Log("🎮 방 생성 버튼 클릭");
        
        // 입력값 가져오기
        string roomName = roomNameInput != null ? roomNameInput.text.Trim() : "";
        
        // 방 이름이 비어있는지 확인
        if (string.IsNullOrEmpty(roomName))
        {
            ShowErrorMessage("방 제목을 입력해 주세요");
            return;
        }
        
        // 방 이름 길이 확인
        if (roomName.Length < 3 || roomName.Length > 20)
        {
            ShowErrorMessage("방 이름은 3-20자 사이여야 합니다!");
            return;
        }
        
        // 입력값 가져오기
        int maxPlayers = 2; // 게임은 2명 고정
        
        // CustomToggle을 비밀방 설정으로 사용
        bool isPrivateRoom = customToggle != null ? customToggle.IsOn : false;
        
        Debug.Log($"🎮 방 생성 정보 - 이름: {roomName}, 최대인원: {maxPlayers}, 비밀방: {isPrivateRoom}");
        
        // 방 이름 중복 확인 (비동기)
        StartCoroutine(CheckRoomNameAndCreate(roomName, maxPlayers, isPrivateRoom));
    }
    
    /// <summary>
    /// 방 이름 중복 확인 후 방 생성하는 코루틴
    /// </summary>
    /// <param name="roomName">방 이름</param>
    /// <param name="maxPlayers">최대 플레이어 수</param>
    /// <param name="isPrivateRoom">비밀방 여부</param>
    private System.Collections.IEnumerator CheckRoomNameAndCreate(string roomName, int maxPlayers, bool isPrivateRoom)
    {
        // 방 생성 중 상태 표시 (버튼 비활성화하지 않음 - 텍스트가 사라지는 것을 방지)
        // if (createButton != null)
        // {
        //     createButton.interactable = false;
        // }
        
        // 에러 메시지 숨김
        HideErrorMessage();
        
        Debug.Log($"🔍 방 이름 중복 확인 시작: {roomName}");
        
        // GameLauncher를 통해 비동기로 방 이름 중복 확인
        GameLauncher gameLauncher = FindFirstObjectByType<GameLauncher>();
        if (gameLauncher != null)
        {
            bool roomExists = false;
            bool checkCompleted = false;
            
            // 비동기 중복 확인
            gameLauncher.CheckRoomNameExistsAsync(roomName, (exists) => {
                roomExists = exists;
                checkCompleted = true;
            });
            
            // 중복 확인 완료까지 대기
            while (!checkCompleted)
            {
                yield return new WaitForSeconds(0.1f);
            }
            
            if (roomExists)
            {
                Debug.Log($"❌ 방 이름 중복: {roomName}");
                ShowErrorMessage("이미 존재하는 방 이름입니다.");
                
                // 버튼 상태 복원
                if (createButton != null)
                {
                    createButton.interactable = true;
                }
                yield break;
            }
            
            Debug.Log($"✅ 방 이름 사용 가능: {roomName}");
        }
        else
        {
            Debug.LogError("❌ GameLauncher를 찾을 수 없습니다!");
            ShowErrorMessage("게임 런처를 찾을 수 없습니다.");
            
            // 버튼 상태 복원
            if (createButton != null)
            {
                createButton.interactable = true;
            }
            yield break;
        }
        
        // 방 이름이 사용 가능하면 방 생성 진행
        yield return StartCoroutine(CreateRoomAfterValidation(roomName, maxPlayers, isPrivateRoom));
    }
    
    /// <summary>
    /// 방 이름 검증 후 실제 방 생성하는 코루틴
    /// </summary>
    /// <param name="roomName">방 이름</param>
    /// <param name="maxPlayers">최대 플레이어 수</param>
    /// <param name="isPrivateRoom">비밀방 여부</param>
    private System.Collections.IEnumerator CreateRoomAfterValidation(string roomName, int maxPlayers, bool isPrivateRoom)
    {
        Debug.Log($"🎮 방 생성 시작: {roomName} (비밀방: {isPrivateRoom})");
        
        // GameDataManager에 방 정보 저장
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.SetRoomInfo(roomName, maxPlayers, isPrivateRoom);
        }
        
        // GameLauncher를 통해 방 생성
        GameLauncher gameLauncher = FindFirstObjectByType<GameLauncher>();
        if (gameLauncher != null)
        {
            // 방 생성 시작 (비동기 처리)
            yield return StartCoroutine(CreateRoomAsync(gameLauncher));
        }
        else
        {
            Debug.LogError("❌ GameLauncher를 찾을 수 없습니다!");
            ShowErrorMessage("게임 런처를 찾을 수 없습니다.");
            
            // 버튼 상태 복원
            if (createButton != null)
            {
                createButton.interactable = true;
            }
        }
    }
    
    /// <summary>
    /// 방 생성 버튼 클릭 시 호출 (기존 메서드 수정)
    /// </summary>
    private void OnCreateButtonClickedOriginal()
    {
        Debug.Log("🎮 방 생성 버튼 클릭");
        
        // 입력값 가져오기
        string roomName = roomNameInput != null ? roomNameInput.text.Trim() : "";
        
        // 방 이름이 비어있는지 확인
        if (string.IsNullOrEmpty(roomName))
        {
            ShowErrorMessage("방 제목을 입력해 주세요");
            return;
        }
        
        // 방 이름 길이 확인
        if (roomName.Length < 3 || roomName.Length > 20)
        {
            ShowErrorMessage("방 이름은 3-20자 사이여야 합니다!");
            return;
        }
        
        // 입력값 가져오기
        int maxPlayers = 2; // 게임은 2명 고정
        
        // CustomToggle을 비밀방 설정으로 사용
        bool isPrivateRoom = customToggle != null ? customToggle.IsOn : false;
        
        Debug.Log($"🎮 방 생성 정보 - 이름: {roomName}, 최대인원: {maxPlayers}, 비밀방: {isPrivateRoom}");
        
        // GameLauncher를 통해 방 생성
        GameLauncher gameLauncher = FindFirstObjectByType<GameLauncher>();
        if (gameLauncher != null)
        {
            // GameDataManager에 방 정보 저장
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.SetRoomInfo(roomName, maxPlayers, isPrivateRoom);
            }
            
            // 방 생성 시작 (비동기 처리)
            StartCoroutine(CreateRoomAsync(gameLauncher));
        }
        else
        {
            Debug.LogError("❌ GameLauncher를 찾을 수 없습니다!");
            ShowErrorMessage("게임 런처를 찾을 수 없습니다.");
        }
    }
    
    
    /// <summary>
    /// 취소 버튼 클릭 시 호출
    /// </summary>
    private void OnCancelButtonClicked()
    {
        Debug.Log("🎮 방 생성 취소 버튼 클릭");
        HidePopup();
    }
    
    /// <summary>
    /// 체크박스 상태를 프로그래밍적으로 설정
    /// </summary>
    /// <param name="isOn">설정할 상태 (true = 비밀방, false = 공개방)</param>
    public void SetToggleState(bool isOn)
    {
        if (customToggle != null)
        {
            customToggle.SetIsOn(isOn);
        }
    }
    
    /// <summary>
    /// 현재 체크박스 상태를 가져옴
    /// </summary>
    /// <returns>체크박스 상태 (true = 비밀방, false = 공개방)</returns>
    public bool GetToggleState()
    {
        return customToggle != null ? customToggle.IsOn : false;
    }
    
    /// <summary>
    /// 비밀방 설정 여부를 가져옴
    /// </summary>
    /// <returns>비밀방 설정 여부</returns>
    public bool IsPrivateRoom()
    {
        return GetToggleState();
    }
    
    /// <summary>
    /// 방 생성 성공 시 호출 (GameLauncher에서 호출)
    /// </summary>
    public void OnRoomCreatedSuccessfully()
    {
        Debug.Log("✅ 방 생성 성공 - 팝업 닫기");
        HidePopup();
    }
    
    /// <summary>
    /// 방 생성 실패 시 호출 (GameLauncher에서 호출)
    /// </summary>
    /// <param name="errorMessage">에러 메시지</param>
    public void OnRoomCreationFailed(string errorMessage)
    {
        Debug.LogError($"❌ 방 생성 실패: {errorMessage}");
        ShowErrorMessage(errorMessage);
        
        // 버튼 상태 복원 (버튼 비활성화하지 않으므로 복원도 불필요)
        // if (createButton != null)
        // {
        //     createButton.interactable = true;
        // }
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
    /// 방 이름이 이미 존재하는지 확인
    /// </summary>
    /// <param name="roomName">확인할 방 이름</param>
    /// <returns>존재하면 true, 존재하지 않으면 false</returns>
    private bool IsRoomNameExists(string roomName)
    {
        if (string.IsNullOrEmpty(roomName))
        {
            return false;
        }
        
        // GameLauncher를 통해 실제 방 목록에서 중복 확인
        GameLauncher gameLauncher = FindFirstObjectByType<GameLauncher>();
        if (gameLauncher != null)
        {
            return gameLauncher.IsRoomNameExists(roomName);
        }
        
        Debug.LogWarning("⚠️ GameLauncher를 찾을 수 없어 방 이름 중복 확인을 건너뜁니다.");
        return false;
    }
    
    /// <summary>
    /// 비동기로 방을 생성하는 코루틴
    /// </summary>
    /// <param name="gameLauncher">게임 런처</param>
    private System.Collections.IEnumerator CreateRoomAsync(GameLauncher gameLauncher)
    {
        // 방 생성 중 상태 표시 (버튼 비활성화하지 않음 - 텍스트가 사라지는 것을 방지)
        // if (createButton != null)
        // {
        //     createButton.interactable = false;
        // }
        
        // 에러 메시지 숨김
        HideErrorMessage();
        
        Debug.Log("🎮 방 생성 시작...");
        
        // GameLauncher의 방 생성 메서드 호출
        gameLauncher.OnCreateRoomClicked();
        
        // GameLauncher에서 콜백으로 성공/실패를 알려줄 때까지 대기
        // 실제 구현에서는 GameLauncher가 OnRoomCreatedSuccessfully() 또는 OnRoomCreationFailed()를 호출
        
        yield return null; // 한 프레임 대기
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