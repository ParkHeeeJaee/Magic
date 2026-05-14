using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;
using Fusion;
using Fusion.Sockets;
using System.Collections.Generic;
using System;

public class TitleManager : MonoBehaviour, INetworkRunnerCallbacks
{
        [Header("패널 그룹")]
    public GameObject loadingPanel;
    public GameObject titleStartPanel;
    public GameObject titlePanel;
    public GameObject loginSelectPanel;
    public GameObject loginPanel;
    public GameObject characterSelectPanel; // 캐릭터 선택 패널
    public GameObject quitConfirmPanel; // 게임 종료 확인 패널

    [Header("UI 요소")]
    public Slider loadingSlider;
    public Slider slider_LoadingBar; // Loading 패널의 Slider_LoadingBar
    public Slider titleSlider_LoadingBar; // Title 패널의 Slider_LoadingBar 추가
    public TextMeshProUGUI loadingValueText;
    public TextMeshProUGUI Text_LoadingValue; // Loading 패널의 Text_LoadingValue
    public TextMeshProUGUI titleText_LoadingValue; // Title 패널의 Text_LoadingValue 추가
    public Button loginSignUpButton;
    public Button guestLoginButton; // 게스트 로그인 버튼
    public Button[] characterSelectButtons; // 캐릭터 선택 버튼들
    public GameObject loginButtonsObject; // ⭐ 여기에 변수 추가!
    public TextMeshProUGUI feedbackText; // 피드백 텍스트
    public Button buttonClose; // LoginSelect 패널의 Button_Close 버튼
    
    [Header("게임 종료 확인 패널")]
    public Button quitConfirmButton; // 게임 종료 확인 버튼
    public Button quitCancelButton; // 게임 종료 취소 버튼

    // --- ⭐ 슈퍼 디버거 UI 추가 ⭐ ---
    [Header("디버깅")]
    public TextMeshProUGUI debugStateText; // 방금 만든 디버그용 텍스트

    [Header("설정")]
    public float loadingDuration = 5.0f; // 5초 동안 로딩
    public string lobbySceneName = "LobbyScene"; // 로비 씬 이름
    public float feedbackDuration = 0f; // 피드백 표시 시간
    
    [Header("네트워크")]
    public NetworkRunner runnerPrefab; // NetworkRunner 프리팹 (Inspector에서 직접 할당)

    // ⭐ UILogin 컴포넌트 참조 변수 추가
    public UILogin uiLogin;

    private bool canProcessTouch = false;

    void Start()
    {
        // ⭐ AuthManager와 GameDataManager가 존재하지 않으면 생성
        // DontDestroyOnLoad가 설정된 싱글톤이므로, 이미 존재하면 파괴되지 않습니다.
        if (AuthManager.Instance == null)
        {
            var authManagerObj = new GameObject("AuthManager");
            authManagerObj.AddComponent<AuthManager>();
        }

        if (GameDataManager.Instance == null)
        {
            var gdmObj = new GameObject("GameDataManager");
            gdmObj.AddComponent<GameDataManager>();
        }
        
        // ⭐ UI 패널 초기 상태 설정
        SetAllPanelsInactive();
        titleStartPanel.SetActive(true);
        UpdateDebugText("게임 시작 - 타이틀 화면");
        
        // ⭐ UILogin 컴포넌트 자동 할당 (씬에 존재해야 함)
        uiLogin = FindFirstObjectByType<UILogin>();
        
        // ⭐ 버튼 리스너 재정의
        loginSignUpButton.onClick.RemoveAllListeners();
        loginSignUpButton.onClick.AddListener(() => OnPanelChange("loginPanel"));
        
        guestLoginButton.onClick.RemoveAllListeners();
        guestLoginButton.onClick.AddListener(() => OnGuestLoginClicked());

        // Button_Close 버튼 이벤트 리스너 추가
        if (buttonClose != null)
        {
            buttonClose.onClick.RemoveAllListeners();
            buttonClose.onClick.AddListener(() => OnButtonCloseClicked());
        }
        
        // QuitConfirmPanel 버튼들 이벤트 리스너 추가
        if (quitConfirmButton != null)
        {
            quitConfirmButton.onClick.RemoveAllListeners();
            quitConfirmButton.onClick.AddListener(() => OnQuitConfirmClicked());
        }
        
        if (quitCancelButton != null)
        {
            quitCancelButton.onClick.RemoveAllListeners();
            quitCancelButton.onClick.AddListener(() => OnQuitCancelClicked());
        }

        // ... (기존 초기화 로직)
        // 피드백 텍스트 초기화
        if (feedbackText != null)
        {
            feedbackText.gameObject.SetActive(false);
        }
        
        // 로딩 슬라이더 초기화 및 검증
        if (slider_LoadingBar == null)
        {
            // 자동으로 LoadingPanel에서 슬라이더 찾기
            if (loadingPanel != null)
            {
                slider_LoadingBar = loadingPanel.GetComponentInChildren<Slider>();
            }
        }
        
        if (slider_LoadingBar != null)
        {
            // 슬라이더 설정 확인 및 설정
            slider_LoadingBar.minValue = 0f;
            slider_LoadingBar.maxValue = 1f;
            slider_LoadingBar.value = 0f;
        }
        else
        {
            Debug.LogError("❌ Slider_LoadingBar를 찾을 수 없습니다! Inspector에서 수동으로 연결하거나 LoadingPanel에 Slider를 추가하세요.");
        }
        
        // Title 패널의 슬라이더도 초기화
        if (titleSlider_LoadingBar != null)
        {
            titleSlider_LoadingBar.minValue = 0f;
            titleSlider_LoadingBar.maxValue = 1f;
            titleSlider_LoadingBar.value = 0f;
        }
        
        // 기존 loadingSlider도 초기화 (호환성을 위해)
        if (loadingSlider != null)
        {
            loadingSlider.value = 0f;
        }
        
        // 모든 텍스트 초기화
        TextMeshProUGUI initText = Text_LoadingValue != null ? Text_LoadingValue : loadingValueText;
        
        if (initText != null)
        {
            initText.text = "로딩 중... 0%";
            // TextMeshPro 강제 새로고침
            initText.SetAllDirty();
            Canvas.ForceUpdateCanvases();
        }
        else
        {
            Debug.LogError("❌ 로딩 텍스트가 연결되지 않았습니다! Text_LoadingValue 또는 LoadingValueText를 연결하세요.");
        }
        
        // Title 패널의 텍스트도 초기화
        if (titleText_LoadingValue != null)
        {
            titleText_LoadingValue.text = "로딩 중... 0%";
            // TextMeshPro 강제 새로고침
            titleText_LoadingValue.SetAllDirty();
            Canvas.ForceUpdateCanvases();
        }
        
        // 터치 입력 가능하도록 설정 (빌드 시작 시 바로 터치 가능)
        StartCoroutine(EnableTouchAfterDelay(0.2f));
    }

    // ⭐ 패널 전환을 위한 중앙 메서드
    public void OnPanelChange(string panelName)
    {
        SetAllPanelsInactive();

        switch(panelName)
        {
            case "loginSelectPanel":
                loginSelectPanel.SetActive(true);
                UpdateDebugText("로그인 선택 패널");
                break;
            case "loginPanel":
                loginPanel.SetActive(true);
                UpdateDebugText("로그인 패널");
                break;
            case "characterSelectPanel":
                characterSelectPanel.SetActive(true);
                UpdateDebugText("캐릭터 선택 패널");
                break;
            // ... 다른 패널들
        }
    }

    void SetAllPanelsInactive()
    {
        loadingPanel.SetActive(false);
        titleStartPanel.SetActive(false);
        titlePanel.SetActive(false);
        loginSelectPanel.SetActive(false);
        loginPanel.SetActive(false);
        if(characterSelectPanel != null) characterSelectPanel.SetActive(false);
        if(quitConfirmPanel != null) quitConfirmPanel.SetActive(false);
    }

    void Update()
    {
        // ESC 키 처리
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapeKey();
        }
        
        if (canProcessTouch && titleStartPanel.activeInHierarchy && Input.GetMouseButtonDown(0))
        {
            UpdateDebugText("터치 감지됨 -> 로그인 선택으로 이동");
            canProcessTouch = false;

            // Title Start Panel에서 바로 Login Select Panel로 이동
            OnPanelChange("loginSelectPanel");

            // ⭐ 자식 오브젝트도 확실하게 켜주는 코드 추가! ⭐
            if(loginButtonsObject != null)
            {
                loginButtonsObject.SetActive(true);
            }
        }
    }

    private IEnumerator EnableTouchAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        canProcessTouch = true;
        UpdateDebugText("터치 입력 가능");
    }
    
    /// <summary>
    /// ESC 키 입력을 처리하는 함수
    /// </summary>
    private void HandleEscapeKey()
    {
        // QuitConfirmPanel이 활성화되어 있으면 닫기
        if (quitConfirmPanel != null && quitConfirmPanel.activeInHierarchy)
        {
            quitConfirmPanel.SetActive(false);
            UpdateDebugText("ESC 키로 QuitConfirmPanel 닫기");
            return;
        }
        
        // LoginSelect 패널이 활성화되어 있으면 QuitConfirmPanel 표시
        if (loginSelectPanel != null && loginSelectPanel.activeInHierarchy)
        {
            OnButtonCloseClicked();
            return;
        }
    }



    void OnLoginSelectButtonClicked()
    {
        UpdateDebugText("로그인 패널로 전환");
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfx(AudioManager.Instance.buttonClickSfx);
        }
        loginSelectPanel.SetActive(false);
        loginPanel.SetActive(true);
    }
    
    /// <summary>
    /// 게스트 로그인 버튼 클릭 시 호출되는 함수
    /// </summary>
    void OnGuestLoginClicked()
    {
        Debug.Log("🎮 게스트 로그인 버튼 클릭됨");
        UpdateDebugText("게스트 로그인 처리 중...");
        
        // 사운드 재생
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfx(AudioManager.Instance.buttonClickSfx);
        }
        
        // 게스트 로그인 코루틴 시작
        StartCoroutine(OnGuestLoginClickedCoroutine());
    }
    
    /// <summary>
    /// LoginSelect 패널의 Button_Close 버튼 클릭 시 호출되는 함수
    /// </summary>
    void OnButtonCloseClicked()
    {
        Debug.Log("🎮 Button_Close 버튼 클릭됨 - 게임 종료 확인 패널 표시");
        UpdateDebugText("게임 종료 확인 패널 표시");
        
        // 사운드 재생
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfx(AudioManager.Instance.buttonClickSfx);
        }
        
        // QuitConfirmPanel 활성화
        if (quitConfirmPanel != null)
        {
            quitConfirmPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("⚠️ QuitConfirmPanel이 연결되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 게임 종료 확인 버튼 클릭 시 호출되는 함수
    /// </summary>
    void OnQuitConfirmClicked()
    {
        Debug.Log("🎮 게임 종료 확인 버튼 클릭됨 - 게임 종료");
        UpdateDebugText("게임 종료");
        
        // 사운드 재생
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfx(AudioManager.Instance.buttonClickSfx);
        }
        
        // 게임 종료
        Application.Quit();
        
        // 유니티 에디터에서 테스트할 때 플레이 모드를 중지
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
    
    /// <summary>
    /// 게임 종료 취소 버튼 클릭 시 호출되는 함수
    /// </summary>
    void OnQuitCancelClicked()
    {
        Debug.Log("🎮 게임 종료 취소 버튼 클릭됨 - QuitConfirmPanel 닫기");
        UpdateDebugText("게임 종료 취소");
        
        // 사운드 재생
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfx(AudioManager.Instance.buttonClickSfx);
        }
        
        // QuitConfirmPanel 비활성화
        if (quitConfirmPanel != null)
        {
            quitConfirmPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// 게스트 로그인 처리 코루틴
    /// </summary>
    private System.Collections.IEnumerator OnGuestLoginClickedCoroutine()
    {
        // GameDataManager가 없으면 생성
        if (GameDataManager.Instance == null)
        {
            GameObject gameDataManagerObj = new GameObject("GameDataManager");
            gameDataManagerObj.AddComponent<GameDataManager>();
        }
        
        // 게스트 로그인 처리
        GameDataManager.Instance.SetGuestLogin();
        
        // 캐릭터 선택 로직 추가
        if (GameDataManager.Instance.selectedCharacterId == 0) // 0을 기본값으로 가정
        {
            OnPanelChange("characterSelectPanel");
        }
        else
        {
            // 기존 로직
            ShowFeedback($"게스트로 로그인: {GameDataManager.Instance.playerNickname}", feedbackDuration);
            yield return new WaitForSeconds(feedbackDuration);
            loginSelectPanel.SetActive(false);
            loadingPanel.SetActive(true);
            StartCoroutine(ConnectToPhotonAndLoadLobby());
        }
    }
    
    
    /// <summary>
    /// 피드백 메시지를 표시하는 함수
    /// </summary>
    /// <param name="message">표시할 메시지</param>
    /// <param name="duration">표시 시간</param>
    private void ShowFeedback(string message, float duration = 0)
    {
        if (feedbackText == null) return;
        
        feedbackText.text = message;
        feedbackText.gameObject.SetActive(true);
        
        if (duration > 0)
        {
            Invoke(nameof(HideFeedback), duration);
        }
    }
    
    /// <summary>
    /// 피드백 메시지를 숨기는 함수
    /// </summary>
    private void HideFeedback()
    {
        if (feedbackText != null)
        {
            feedbackText.gameObject.SetActive(false);
        }
    }
    
    /// <summary>
    /// 로그인 선택 패널을 표시하는 함수
    /// </summary>
    private void ShowLoginPanel()
    {
        // 모든 패널 숨기기
        loadingPanel.SetActive(false);
        titleStartPanel.SetActive(false);
        titlePanel.SetActive(false);
        loginPanel.SetActive(false);
        
        // 로그인 선택 패널 표시
        loginSelectPanel.SetActive(true);
        
        // 로그인 버튼들도 활성화
        if (loginButtonsObject != null)
        {
            loginButtonsObject.SetActive(true);
        }
        
        Debug.Log("🔙 로그인 선택 화면으로 돌아갔습니다");
    }
    
    /// <summary>
    /// 로딩 패널을 숨기는 함수
    /// </summary>
    /// <summary>
    /// 로딩 패널을 표시하고 로비 접속 프로세스를 시작하는 공개 메서드
    /// UILogin에서 일반 로그인 성공 시 호출하기 위함
    /// </summary>
    public void StartLobbyConnectionProcess()
    {
        Debug.Log("🎮 [TitleManager] 로비 접속 프로세스 시작 (일반 로그인)");
        
        // 게스트/일반 로그인에 따른 적절한 피드백 메시지 표시
        string loginMessage = (GameDataManager.Instance != null && GameDataManager.Instance.isGuestLogin) 
            ? $"게스트로 로그인: {GameDataManager.Instance.playerNickname}" 
            : $"로그인 완료: {GameDataManager.Instance.playerNickname}";
        ShowFeedback(loginMessage, feedbackDuration);
        
        // 일반 로그인의 경우 이미 UILogin에서 로딩 패널이 표시되었으므로
        // 바로 로비 접속 시작 (게스트 로그인은 기존 방식 유지)
        if (GameDataManager.Instance != null && !GameDataManager.Instance.isGuestLogin)
        {
            // 일반 로그인: 즉시 로비 접속 시작
            StartCoroutine(ConnectToPhotonAndLoadLobby());
        }
        else
        {
            // 게스트 로그인: 기존 방식 (코루틴으로 지연 처리)
            StartCoroutine(StartLobbyConnectionProcessCoroutine());
        }
    }
    
    /// <summary>
    /// 로비 접속 프로세스를 처리하는 코루틴
    /// </summary>
    private IEnumerator StartLobbyConnectionProcessCoroutine()
    {
        // 피드백 표시 시간 대기 (일반 로그인에서는 최소 1초 표시)
        float displayTime = Mathf.Max(feedbackDuration, 1f);
        yield return new WaitForSeconds(displayTime);
        
        // 현재 패널 비활성화 (로그인 패널 또는 캐릭터 선택 패널)
        if (loginPanel != null && loginPanel.activeInHierarchy)
        {
            loginPanel.SetActive(false);
        }
        if (loginSelectPanel != null && loginSelectPanel.activeInHierarchy)
        {
            loginSelectPanel.SetActive(false);
        }
        
        // 로딩 패널 활성화
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
        }
        
        // 로비 접속 시작
        StartCoroutine(ConnectToPhotonAndLoadLobby());
    }
    
    private void HideLoadingPanel()
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// PHOTON 서버에 연결을 시도한 후 로비 씬으로 이동하는 코루틴
    /// </summary>
    public IEnumerator ConnectToPhotonAndLoadLobby()
    {
        // 피드백 표시 시간 대기
        yield return new WaitForSeconds(feedbackDuration);
        
        // 게스트 로그인인지 확인하여 적절한 메시지 표시
        string loginType = (GameDataManager.Instance != null && GameDataManager.Instance.isGuestLogin) ? "게스트" : "일반";
        UpdateDebugText("로비 접속 시도 중...");
        ShowFeedback($"로비에 접속 중... ({loginType} 로그인)", 0);
        
        // 로딩 진행 표시 시작
        float connectionStartTime = Time.time;
        float connectionTimeout = 10f; // 10초 타임아웃
        
        // NetworkRunner 프리팹 로드
        var runnerPrefabToUse = runnerPrefab;
        if (runnerPrefabToUse == null)
        {
            // Inspector에서 할당되지 않았으면 Resources에서 로드 시도
            runnerPrefabToUse = Resources.Load<NetworkRunner>("Runner");
            if (runnerPrefabToUse == null)
            {
                Debug.LogError("❌ NetworkRunner 프리팹을 찾을 수 없습니다! Inspector에서 Runner Prefab을 할당하거나 Resources 폴더에 Runner.prefab을 추가하세요.");
                ShowFeedback("NetworkRunner 프리팹을 찾을 수 없습니다!", 3f);
                yield break;
            }
        }
        
        // NetworkRunner 인스턴스 생성
        var runnerInstance = Instantiate(runnerPrefabToUse);
        
        // 씬 전환 시에도 NetworkRunner 유지
        DontDestroyOnLoad(runnerInstance);
        
        // 콜백 설정 (INetworkRunnerCallbacks 구현)
        runnerInstance.AddCallbacks(this);
        
        // 공식문서 방식: JoinSessionLobby를 사용하여 로비에 접속
        Debug.Log("🏠 공식문서 방식으로 로비에 접속 중...");
        UpdateDebugText("로비에 접속 중...");
        
        var joinLobbyTask = runnerInstance.JoinSessionLobby(SessionLobby.Shared, null);
        
        // 로비 접속 완료까지 대기하면서 로딩 진행 표시
        while (!joinLobbyTask.IsCompleted)
        {
            // 로딩 진행률 계산 (연결 시간 기반)
            float elapsedTime = Time.time - connectionStartTime;
            float progress = Mathf.Clamp01(elapsedTime / connectionTimeout);
            
            // 로딩 슬라이더 업데이트
            if (slider_LoadingBar != null)
            {
                slider_LoadingBar.value = progress;
            }
            if (titleSlider_LoadingBar != null)
            {
                titleSlider_LoadingBar.value = progress;
            }
            if (loadingSlider != null)
            {
                loadingSlider.value = progress;
            }
            
            // 로딩 텍스트 업데이트
            int percentage = Mathf.FloorToInt(progress * 100);
            string loadingText = $"로비 접속 중... {percentage}%";
            
            TextMeshProUGUI currentText = Text_LoadingValue != null ? Text_LoadingValue : loadingValueText;
            if (currentText != null)
            {
                currentText.text = loadingText;
                currentText.SetAllDirty();
                Canvas.ForceUpdateCanvases();
            }
            
            if (titleText_LoadingValue != null)
            {
                titleText_LoadingValue.text = loadingText;
                titleText_LoadingValue.SetAllDirty();
                Canvas.ForceUpdateCanvases();
            }
            
            yield return new WaitForSeconds(0.1f);
        }
        
        // 로딩 완료 (100%)
        if (slider_LoadingBar != null)
        {
            slider_LoadingBar.value = 1f;
        }
        if (titleSlider_LoadingBar != null)
        {
            titleSlider_LoadingBar.value = 1f;
        }
        if (loadingSlider != null)
        {
            loadingSlider.value = 1f;
        }
        
        string finalText = "로비 접속 중... 100%";
        TextMeshProUGUI finalTextComponent = Text_LoadingValue != null ? Text_LoadingValue : loadingValueText;
        if (finalTextComponent != null)
        {
            finalTextComponent.text = finalText;
            finalTextComponent.SetAllDirty();
            Canvas.ForceUpdateCanvases();
        }
        
        if (titleText_LoadingValue != null)
        {
            titleText_LoadingValue.text = finalText;
            titleText_LoadingValue.SetAllDirty();
            Canvas.ForceUpdateCanvases();
        }
        
        if (joinLobbyTask.Result.Ok)
        {
            Debug.Log("✅ 로비 접속 성공!");
            string successMessage = (GameDataManager.Instance != null && GameDataManager.Instance.isGuestLogin) 
                ? "게스트 로그인 완료! 로비 접속 성공!" 
                : "로비 접속 성공!";
            ShowFeedback(successMessage, 1f);
            
            // 방 목록 로딩 대기
            UpdateDebugText("방 목록 로딩 중...");
            yield return StartCoroutine(WaitForRoomListToLoad());
            
            // 로비 씬으로 이동
            LoadLobbyScene();
        }
        else
        {
            Debug.LogError($"❌ 로비 접속 실패: {joinLobbyTask.Result.ShutdownReason}");
            string failMessage = "서버 연결에 실패했습니다. 다시 시도해 주세요.";
            ShowFeedback(failMessage, 3f);
            
            // 연결 실패 시 로그인 화면으로 돌아가기
            yield return new WaitForSeconds(3f);
            
            // 로그인 패널 다시 표시
            HideLoadingPanel();
            ShowLoginPanel();
            UpdateDebugText("로그인 화면으로 돌아갔습니다");
        }
    }
    
    /// <summary>
    /// 방 목록이 로딩될 때까지 기다리는 코루틴
    /// </summary>
    private IEnumerator WaitForRoomListToLoad()
    {
        float waitTime = 0f;
        float maxWaitTime = 10f; // 최대 10초 대기
        
        Debug.Log("🏠 [TitleManager] 방 목록 로딩 대기 시작");
        
        while (!GameDataManager.Instance.IsRoomListLoaded() && waitTime < maxWaitTime)
        {
            waitTime += 0.1f;
            
            // UI 업데이트
            int percentage = Mathf.FloorToInt((waitTime / maxWaitTime) * 100);
            UpdateDebugText($"방 목록 로딩 중... {percentage}%");
            
            // 로딩 바 업데이트 (방 목록 로딩 단계)
            float progress = waitTime / maxWaitTime;
            UpdateLoadingBar(progress, $"방 목록 로딩 중... {percentage}%");
            
            yield return new WaitForSeconds(0.1f);
        }
        
        if (GameDataManager.Instance.IsRoomListLoaded())
        {
            Debug.Log("✅ [TitleManager] 방 목록 로딩 완료");
            UpdateDebugText("방 목록 로딩 완료! 로비로 이동 중...");
            UpdateLoadingBar(1f, "방 목록 로딩 완료!");
            yield return new WaitForSeconds(0.5f);
        }
        else
        {
            Debug.LogWarning("⚠️ [TitleManager] 방 목록 로딩 타임아웃 (빈 방 목록으로 진행)");
            UpdateDebugText("방 목록 로딩 타임아웃 (빈 방 목록으로 진행)");
            // 빈 방 목록으로라도 진행
            GameDataManager.Instance.SetCachedRoomList(new List<SessionInfo>());
        }
    }
    
    /// <summary>
    /// 로딩 바와 텍스트를 업데이트하는 헬퍼 메서드
    /// </summary>
    private void UpdateLoadingBar(float progress, string text)
    {
        // 로딩 슬라이더 업데이트
        if (slider_LoadingBar != null)
        {
            slider_LoadingBar.value = progress;
        }
        if (titleSlider_LoadingBar != null)
        {
            titleSlider_LoadingBar.value = progress;
        }
        if (loadingSlider != null)
        {
            loadingSlider.value = progress;
        }
        
        // 로딩 텍스트 업데이트
        TextMeshProUGUI currentText = Text_LoadingValue != null ? Text_LoadingValue : loadingValueText;
        if (currentText != null)
        {
            currentText.text = text;
            currentText.SetAllDirty();
            Canvas.ForceUpdateCanvases();
        }
        
        if (titleText_LoadingValue != null)
        {
            titleText_LoadingValue.text = text;
            titleText_LoadingValue.SetAllDirty();
            Canvas.ForceUpdateCanvases();
        }
    }
    
    /// <summary>
    /// 로비 씬으로 이동하는 함수
    /// </summary>
    private void LoadLobbyScene()
    {
        Debug.Log($"🎮 {lobbySceneName} 씬으로 이동 중...");
        UpdateDebugText($"{lobbySceneName} 씬으로 이동 중...");
        SceneManager.LoadScene(lobbySceneName);
    }
    
    /// <summary>
    /// 중복된 컴포넌트들을 정리
    /// </summary>
    private void CleanupDuplicateComponents()
    {
        Debug.Log("🧹 LoginScene에서 중복 오브젝트 정리 시작");
        
        // 중복된 AudioListener 정리
        var audioListeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        if (audioListeners.Length > 1)
        {
            Debug.Log($"🧹 중복된 AudioListener 발견: {audioListeners.Length}개, 정리 중...");
            
            // 첫 번째 AudioListener만 남기고 나머지 제거
            for (int i = 1; i < audioListeners.Length; i++)
            {
                if (audioListeners[i] != null)
                {
                    Debug.Log($"🗑️ AudioListener 제거: {audioListeners[i].gameObject.name}");
                    DestroyImmediate(audioListeners[i]);
                }
            }
        }
        
        // 중복된 EventSystem 정리
        var eventSystems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);
        if (eventSystems.Length > 1)
        {
            Debug.Log($"🧹 중복된 EventSystem 발견: {eventSystems.Length}개, 정리 중...");
            
            // 첫 번째 EventSystem만 남기고 나머지 제거
            for (int i = 1; i < eventSystems.Length; i++)
            {
                if (eventSystems[i] != null)
                {
                    Debug.Log($"🗑️ EventSystem 제거: {eventSystems[i].gameObject.name}");
                    DestroyImmediate(eventSystems[i].gameObject);
                }
            }
        }
        
        Debug.Log("✅ LoginScene 중복 오브젝트 정리 완료");
    }
    
    // --- ⭐ 슈퍼 디버거 UI 업데이트 함수 추가 ⭐ ---
    void UpdateDebugText(string stateMessage)
    {
        if (debugStateText != null)
        {
            debugStateText.text = "현재 상태: " + stateMessage;
        }
    }

    // ===== INetworkRunnerCallbacks 인터페이스 구현 =====
    
    /// <summary>
    /// 로비에서 세션 목록이 업데이트될 때 호출되는 콜백
    /// </summary>
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        Debug.Log($"🏠 로비 세션 목록 업데이트: {sessionList.Count}개의 세션 발견");
        UpdateDebugText($"방 목록 로딩 중... {sessionList.Count}개의 방 발견");
        
        // GameDataManager에 방 목록 캐시 저장
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.SetCachedRoomList(sessionList);
            Debug.Log("🏠 [TitleManager] 방 목록이 GameDataManager에 캐시되었습니다.");
        }
        
        if (sessionList.Count > 0)
        {
            Debug.Log("📋 === 현재 로비의 방 목록 ===");
            for (int i = 0; i < sessionList.Count; i++)
            {
                var session = sessionList[i];
                Debug.Log($"방 {i + 1}: {session.Name}");
                Debug.Log($"  - 플레이어 수: {session.PlayerCount}/{session.MaxPlayers}");
                Debug.Log($"  - 지역: {session.Region}");
                Debug.Log($"  - 공개방: {session.IsVisible}");
                Debug.Log($"  - 참여 가능: {session.IsOpen}");
                
                // 커스텀 프로퍼티가 있다면 출력
                if (session.Properties.Count > 0)
                {
                    Debug.Log($"  - 커스텀 프로퍼티:");
                    foreach (var prop in session.Properties)
                    {
                        Debug.Log($"    {prop.Key}: {prop.Value.PropertyValue}");
                    }
                }
                Debug.Log("  ---");
            }
            Debug.Log("📋 === 방 목록 끝 ===");
        }
        else
        {
            Debug.Log("📋 현재 로비에 활성화된 방이 없습니다.");
        }
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"플레이어 참여: {player}");
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"플레이어 나감: {player}");
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        // 로비에서는 입력 처리가 필요하지 않음
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
        // 로비에서는 입력 처리가 필요하지 않음
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"네트워크 런너 종료: {shutdownReason}");
    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
        Debug.Log("✅ 서버에 연결됨");
        UpdateDebugText("서버에 연결됨");
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        Debug.Log($"❌ 서버 연결 해제: {reason}");
        UpdateDebugText($"서버 연결 해제: {reason}");
    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
        Debug.Log($"연결 요청: {request.RemoteAddress}");
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        Debug.Log($"연결 실패: {remoteAddress}, 이유: {reason}");
    }

    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
    {
        // 로비에서는 시뮬레이션 메시지 처리가 필요하지 않음
    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList, int count)
    {
        // 이 메서드는 OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)와 동일
        OnSessionListUpdated(runner, sessionList);
    }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {
        Debug.Log("커스텀 인증 응답");
    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
        Debug.Log("호스트 마이그레이션");
    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
    {
        // 로비에서는 신뢰할 수 있는 데이터 처리가 필요하지 않음
    }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {        // 로비에서는 신뢰할 수 있는 데이터 처리가 필요하지 않음
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        Debug.Log("씬 로드 완료");
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
        Debug.Log("씬 로드 시작");
    }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        // 로비에서는 AOI 처리가 필요하지 않음
    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        // 로비에서는 AOI 처리가 필요하지 않음
    }
    
    /// <summary>
    /// 모든 NetworkRunner를 완전히 정리하는 메서드
    /// </summary>
    public static void CleanupAllNetworkRunners()
    {
        Debug.Log("🧹 모든 NetworkRunner 정리 시작");
        
        // 모든 NetworkRunner 찾기
        NetworkRunner[] allRunners = FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None);
        Debug.Log($"🔍 발견된 NetworkRunner 개수: {allRunners.Length}");
        
        // 모든 NetworkRunner 정리
        foreach (var runner in allRunners)
        {
            if (runner != null)
            {
                Debug.Log($"🔌 NetworkRunner 정리: {runner.name}");
                if (runner.IsRunning)
                {
                    runner.Shutdown();
                }
                // NetworkRunner 오브젝트 완전 삭제
                DestroyImmediate(runner.gameObject);
            }
        }
        
        Debug.Log("✅ 모든 NetworkRunner 정리 완료");
    }
}