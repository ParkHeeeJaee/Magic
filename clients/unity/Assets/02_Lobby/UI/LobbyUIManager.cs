using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Fusion;

/// <summary>
/// 솔로 랭킹 데이터 구조
/// </summary>
[System.Serializable]
public class SoloRankingData
{
    public int userId;
    public string nickname;
    public int score;
    public int wins;
    public int losses;
    public int rank;
}

/// <summary>
/// 솔로 랭킹 API 응답 구조
/// </summary>
[System.Serializable]
public class SoloRankingResponse
{
    public bool success;
    public string message;
    public SoloRankingData[] data;
}

/// <summary>
/// 팀 랭킹 데이터 구조
/// </summary>
[System.Serializable]
public class TeamRankingData
{
    public int userId;
    public string nickname;
    public int score;
    public int wins;
    public int losses;
    public int rank;
}

/// <summary>
/// 팀 랭킹 API 응답 구조
/// </summary>
[System.Serializable]
public class TeamRankingResponse
{
    public bool success;
    public string message;
    public TeamRankingData[] data;
}

/// <summary>
/// 로비 UI를 관리하는 매니저
/// </summary>
public class LobbyUIManager : MonoBehaviour
{
    [Header("로비 패널")]
    public GameObject lobbyPanel;
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI playerInfoText;
    public Button quickMatchButton;
    public Button createRoomButton;
    public Button joinRoomButton;
    public Button buttonBack;
    
    [Header("룸 패널")]
    public GameObject roomPanel;
    public TextMeshProUGUI roomInfoText;
    public TextMeshProUGUI playerListText;
    public Button leaveRoomButton;
    public Button startGameButton;
    
    [Header("로그아웃 팝업")]
    public GameObject logoutPopup;
    public Button logoutConfirmButton;
    public Button logoutCancelButton;
    
    [Header("설정")]
    public string gameSceneName = "GameScene";
    
    [Header("방 생성 팝업")]
    public CreateRoomPopUp createRoomPopUp;
    
    [Header("방 참여 팝업")]
    public JoinRoomPopUp joinRoomPopUp;
    
    [Header("설정 패널")]
    public GameObject settingsPanel;
    public Button buttonSetting;
    public Button settingsCloseButton;
    public Button settingsCloseButton2;  // 두 번째 닫기 버튼
    
    [Header("이메일 변경 관련")]
    public Button emailChangeButton;  // 이메일 변경 버튼
    public GameObject pleaseLoginPopup;  // 로그인 필요 팝업
    public GameObject emailChangePopup;  // 이메일 변경 팝업
    public Button pleaseLoginCloseButton;  // 로그인 필요 팝업 닫기 버튼
    public Button emailChangeCloseButton;  // 이메일 변경 팝업 닫기 버튼
    
    [Header("닉네임 변경 관련")]
    public Button nickNameChangeButton;  // 닉네임 변경 버튼
    public GameObject nickNameChangePopup;  // 닉네임 변경 팝업
    public Button nickNameChangeCloseButton;  // 닉네임 변경 팝업 닫기 버튼
    
    [Header("비밀번호 변경 관련")]
    public Button passwordChangeButton;  // 비밀번호 변경 버튼
    public GameObject passwordChangePopup;  // 비밀번호 변경 팝업
    public Button passwordChangeCloseButton;  // 비밀번호 변경 팝업 닫기 버튼
    
    [Header("계정 삭제 관련")]
    public Button deleteAccountButton;  // 계정 삭제 버튼
    public GameObject deleteAccountPopup;  // 계정 삭제 팝업
    public Button deleteAccountCloseButton;  // 계정 삭제 팝업 닫기 버튼
    
    [Header("설정 패널 로그아웃 관련")]
    public Button settingsLogoutButton;  // 설정 패널의 로그아웃 버튼
    
    [Header("게임 종료 팝업")]
    public GameObject gameQuitPopUp;
    public Button buttonQuit;
    public Button quitConfirmButton;
    public Button quitCancelButton;
    
    [Header("사용자 관련")]
    public Button buttonUser; // Button_User 버튼
    public GameObject myPagePanel; // MyPagePanel 패널
    public Button myPageBackButton; // MyPagePanel의 Button_Back 버튼
    
    [Header("방 목록")]
    public Transform roomListContent; // ScrollRect의 Content 오브젝트
    public GameObject roomListItemPrefab; // 방 목록 아이템 프리팹 (기존 List 오브젝트를 프리팹으로 만들 예정)
    
    [Header("캐릭터 선택")]
    public Button buttonSelect; // Button_Select 버튼
    public GameObject characterSelectPanel; // 캐릭터 선택 패널
    public Button[] characterSelectButtons; // 캐릭터 선택 버튼들
    public Button characterSelectConfirmButton; // 캐릭터 선택 확정 버튼
    public Button characterSelectCloseButton; // 캐릭터 선택 패널 닫기 버튼
    
    [Header("랭킹 관련")]
    public Button buttonRank; // Button_Rank 버튼
    public GameObject rankingPanel; // 랭킹 패널
    public Button rankingCloseButton; // 랭킹 패널 닫기 버튼
    public Button rankingCloseButton2; // 랭킹 패널 두 번째 닫기 버튼
    
    [Header("스토리 관련")]
    public Button buttonStory; // Button_Story 버튼
    public GameObject storyPanel; // 스토리 패널
    public Button storyCloseButton; // 스토리 패널 닫기 버튼
    
    [Header("게임 가이드 관련")]
    public Button buttonGuide; // Button_Guide 버튼
    public GameObject howToPlayPanel; // HowToPlay 패널
    public Button howToPlayCloseButton; // HowToPlay 패널 닫기 버튼
    
    [Header("HowToPlay 페이지 전환")]
    public GameObject howToPlayPG1; // HowToPlay 페이지 1
    public GameObject howToPlayPG2; // HowToPlay 페이지 2
    public GameObject howToPlayPG3; // HowToPlay 페이지 3
    public GameObject howToPlayPG4; // HowToPlay 페이지 4
    public Button arrowNextButton; // ArrowNext 버튼
    public Button arrowPrevButton; // ArrowPrev 버튼
    
    private int currentHowToPlayPage = 1; // 현재 HowToPlay 페이지 (1-4)
    
    [Header("랭킹 탭 전환")]
    public GameObject soloRankingPanel; // 솔로 랭킹 패널
    public GameObject teamRankingPanel; // 팀 랭킹 패널
    public Button soloTabButton; // 솔로 랭킹 탭 버튼
    public Button teamTabButton; // 팀 랭킹 탭 버튼
    
    [Header("솔로 랭킹 ListMe UI")]
    public TextMeshProUGUI soloRankText;   // Text_Rank (내 순위)
    public TextMeshProUGUI soloNameText;   // Text_Name (내 닉네임)
    public TextMeshProUGUI soloScoreText;  // Text_Score (내 점수)
    
    [Header("팀 랭킹 ListMe UI")]
    public TextMeshProUGUI teamRankText;   // Text_Rank (내 팀 순위)
    public TextMeshProUGUI teamNameText;   // Text_Name (내 닉네임)
    public TextMeshProUGUI teamScoreText;  // Text_Score (내 팀 점수)
    
    [Header("솔로 랭킹 ScrollRect")]
    public ScrollRect soloRankingScrollRect;         // 솔로 랭킹 스크롤뷰
    public Transform soloRankingContent;             // 스크롤뷰의 Content 영역
    public GameObject soloRankingItemPrefab;         // 랭킹 아이템 프리팹
    
    [Header("팀 랭킹 ScrollRect")]
    public ScrollRect teamRankingScrollRect;         // 팀 랭킹 스크롤뷰
    public Transform teamRankingContent;             // 스크롤뷰의 Content 영역
    public GameObject teamRankingItemPrefab;         // 팀 랭킹 아이템 프리팹
    
    [Header("안내 팝업")]
    public GameObject informPopup;
    public Button informPopupCloseButton;
    private TipsPopup tipsPopup; // TipsPopup 스크립트를 제어하기 위한 변수
    
    // 현재 활성화된 랭킹 탭 (0: Solo, 1: Team)
    private int currentRankingTab = 0;
    
    // 솔로 랭킹 데이터 저장
    private List<SoloRankingData> currentSoloRankingData = new List<SoloRankingData>();
    
    // 팀 랭킹 데이터 저장
    private List<TeamRankingData> currentTeamRankingData = new List<TeamRankingData>();
    
    private GameLauncher gameLauncher;
    private List<RoomListItem> currentRoomItems = new List<RoomListItem>();
    private CharacterSelectManager characterSelectManager; // 캐릭터 선택 매니저
    
    // 방 목록 로딩 상태 관리
    private bool isRoomListLoaded = false;
    private bool isWaitingForRoomList = false;
    
    [Header("로딩 UI")]
    public GameObject loadingPanel; // 로딩 패널 (TitleManager에서 전달받을 예정)
    public UnityEngine.UI.Slider loadingSlider; // 로딩 슬라이더
    public TextMeshProUGUI loadingText; // 로딩 텍스트
    
    // 로딩 진행률 관리
    private float currentLoadingProgress = 0f;
    private System.Action onRoomListLoadComplete;
    
    private void Start()
    {
        // UI 요소들이 설정될 때까지 잠시 대기
        StartCoroutine(InitializeUIAfterDelay());
    }
    
    private System.Collections.IEnumerator InitializeUIAfterDelay()
    {
        // 한 프레임 대기 (UI 생성 완료까지)
        yield return null;
        
        // GameDataManager가 없으면 로그인 씬으로 이동 (에디터/빌드 구분 없이)
        if (GameDataManager.Instance == null)
        {
            Debug.Log("❌ 로그인되지 않은 상태 - 로그인 씬으로 이동");
            SetStatusText("로그인이 필요합니다. 로그인 씬으로 이동합니다...");
            yield return new WaitForSeconds(1f);
            UnityEngine.SceneManagement.SceneManager.LoadScene("LoginScene");
            yield break;
        }
        
        // UI 초기화
        InitializeUI();
        
        // 로딩 패널이 있으면 방 목록 로딩 대기, 없으면 바로 로비 표시
        if (loadingPanel != null && loadingPanel.activeInHierarchy)
        {
            Debug.Log("🔄 로딩 패널이 활성화되어 있어 방 목록 로딩을 기다립니다...");
            StartRoomListLoading();
        }
        else
        {
            // 로딩 패널이 없으면 바로 로비 패널 표시 (기존 방식)
            ShowLobbyPanelDirectly();
            
            // 🔥 핵심: 이미 로드된 방 목록이 있다면 즉시 표시
            StartCoroutine(CheckAndDisplayCachedRoomList());
        }

        // 안내 팝업 항상 표시
        ShowInformPopup();
    }
    
    /// <summary>
    /// UI 초기화
    /// </summary>
    private void InitializeUI()
    {
        // GameLauncher 찾기
        gameLauncher = FindFirstObjectByType<GameLauncher>();
        
        // CreateRoomPopUp 찾기 (Inspector에서 할당되지 않은 경우)
        if (createRoomPopUp == null)
        {
            createRoomPopUp = FindFirstObjectByType<CreateRoomPopUp>();
        }
        
        // JoinRoomPopUp 찾기 (Inspector에서 할당되지 않은 경우)
        if (joinRoomPopUp == null)
        {
            joinRoomPopUp = FindFirstObjectByType<JoinRoomPopUp>();
        }
        
        // 설정 관련 UI 요소들 자동 찾기
        AutoFindSettingsUI();
        
        // 게임 종료 관련 UI 요소들 자동 찾기
        AutoFindGameQuitUI();
        
        // 캐릭터 선택 관련 UI 요소들 자동 찾기
        AutoFindCharacterSelectUI();
        
        // 랭킹 관련 UI 요소들 자동 찾기
        AutoFindRankingUI();
        
        // 스토리 관련 UI 요소들 자동 찾기
        AutoFindStoryUI();
        
        // HowToPlay 관련 UI 요소들 자동 찾기
        AutoFindHowToPlayUI();
        
        // 사용자 관련 UI 요소들 자동 찾기
        AutoFindUserUI();
        
        // CharacterSelectManager 초기화
        InitializeCharacterSelectManager();
        
        // 플레이어 정보 표시
        if (playerInfoText != null && GameDataManager.Instance != null)
        {
            playerInfoText.text = GameDataManager.Instance.GetPlayerInfo();
        }
        
        // 버튼 이벤트 연결
        if (quickMatchButton != null)
        {
            quickMatchButton.onClick.RemoveAllListeners();
            quickMatchButton.onClick.AddListener(OnQuickMatchClicked);
        }
        
        if (createRoomButton != null)
        {
            createRoomButton.onClick.RemoveAllListeners();
            createRoomButton.onClick.AddListener(OnCreateRoomClicked);
        }
        
        if (joinRoomButton != null)
        {
            joinRoomButton.onClick.RemoveAllListeners();
            joinRoomButton.onClick.AddListener(OnJoinRoomClicked);
        }
        
        if (leaveRoomButton != null)
        {
            leaveRoomButton.onClick.AddListener(OnLeaveRoomClicked);
        }
        
        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(OnStartGameClicked);
        }
        
        if (buttonBack != null)
        {
            buttonBack.onClick.AddListener(OnButtonBackClicked);
        }
        
        if (logoutConfirmButton != null)
        {
            logoutConfirmButton.onClick.AddListener(OnLogoutConfirmClicked);
        }
        
        if (logoutCancelButton != null)
        {
            logoutCancelButton.onClick.AddListener(OnLogoutCancelClicked);
        }
        
        // 설정 버튼 이벤트 연결
        if (buttonSetting != null)
        {
            buttonSetting.onClick.AddListener(OnSettingsButtonClicked);
        }
        
        if (settingsCloseButton != null)
        {
            settingsCloseButton.onClick.AddListener(OnSettingsCloseClicked);
        }
        
        if (settingsCloseButton2 != null)
        {
            settingsCloseButton2.onClick.AddListener(OnSettingsCloseClicked);
        }
        
        // 이메일 변경 버튼 이벤트 연결
        if (emailChangeButton != null)
        {
            emailChangeButton.onClick.AddListener(OnEmailChangeButtonClicked);
        }
        
        if (pleaseLoginCloseButton != null)
        {
            pleaseLoginCloseButton.onClick.AddListener(OnPleaseLoginCloseClicked);
        }
        
        if (emailChangeCloseButton != null)
        {
            emailChangeCloseButton.onClick.AddListener(OnEmailChangeCloseClicked);
        }
        
        // 닉네임 변경 버튼 이벤트 연결
        if (nickNameChangeButton != null)
        {
            nickNameChangeButton.onClick.AddListener(OnNickNameChangeButtonClicked);
        }
        
        if (nickNameChangeCloseButton != null)
        {
            nickNameChangeCloseButton.onClick.AddListener(OnNickNameChangeCloseClicked);
        }
        
        // 비밀번호 변경 버튼 이벤트 연결
        if (passwordChangeButton != null)
        {
            passwordChangeButton.onClick.AddListener(OnPasswordChangeButtonClicked);
        }
        
        if (passwordChangeCloseButton != null)
        {
            passwordChangeCloseButton.onClick.AddListener(OnPasswordChangeCloseClicked);
        }
        
        // 계정 삭제 버튼 이벤트 연결
        if (deleteAccountButton != null)
        {
            deleteAccountButton.onClick.AddListener(OnDeleteAccountButtonClicked);
        }
        
        if (deleteAccountCloseButton != null)
        {
            deleteAccountCloseButton.onClick.AddListener(OnDeleteAccountCloseClicked);
        }
        
        // 설정 패널 로그아웃 버튼 이벤트 연결
        if (settingsLogoutButton != null)
        {
            settingsLogoutButton.onClick.AddListener(OnSettingsLogoutButtonClicked);
        }
        
        // 게임 종료 버튼 이벤트 연결
        if (buttonQuit != null)
        {
            buttonQuit.onClick.AddListener(OnGameQuitClicked);
        }
        
        if (quitConfirmButton != null)
        {
            quitConfirmButton.onClick.AddListener(OnGameQuitConfirmClicked);
        }
        
        if (quitCancelButton != null)
        {
            quitCancelButton.onClick.AddListener(OnGameQuitCancelClicked);
        }
        
        // 캐릭터 선택 관련 버튼 이벤트 연결
        if (buttonSelect != null)
        {
            buttonSelect.onClick.AddListener(OnButtonSelectClicked);
        }
        
        if (characterSelectConfirmButton != null && characterSelectManager != null)
        {
            characterSelectConfirmButton.onClick.AddListener(characterSelectManager.OnConfirmSelection);
        }
        
        if (characterSelectCloseButton != null)
        {
            characterSelectCloseButton.onClick.AddListener(OnCharacterSelectCloseClicked);
        }
        
        // 랭킹 관련 버튼 이벤트 연결
        if (buttonRank != null)
        {
            buttonRank.onClick.AddListener(OnButtonRankClicked);
        }
        
        if (rankingCloseButton != null)
        {
            rankingCloseButton.onClick.AddListener(OnRankingCloseClicked);
        }
        
        if (rankingCloseButton2 != null)
        {
            rankingCloseButton2.onClick.AddListener(OnRankingCloseClicked);
        }
        
        // 스토리 관련 버튼 이벤트 연결
        if (buttonStory != null)
        {
            buttonStory.onClick.AddListener(OnButtonStoryClicked);
        }
        
        if (storyCloseButton != null)
        {
            storyCloseButton.onClick.AddListener(OnStoryCloseClicked);
        }
        
        // HowToPlay 관련 버튼 이벤트 연결
        if (buttonGuide != null)
        {
            buttonGuide.onClick.AddListener(OnButtonGuideClicked);
        }
        
        if (howToPlayCloseButton != null)
        {
            howToPlayCloseButton.onClick.AddListener(OnHowToPlayCloseClicked);
        }
        
        // HowToPlay 화살표 버튼 이벤트 연결
        if (arrowNextButton != null)
        {
            arrowNextButton.onClick.AddListener(OnArrowNextClicked);
        }
        
        if (arrowPrevButton != null)
        {
            arrowPrevButton.onClick.AddListener(OnArrowPrevClicked);
        }
        
        // Button_User 이벤트 연결
        if (buttonUser != null)
        {
            buttonUser.onClick.AddListener(OnButtonUserClicked);
        }
        
        // MyPagePanel Button_Back 이벤트 연결
        if (myPageBackButton != null)
        {
            myPageBackButton.onClick.AddListener(OnMyPageBackClicked);
        }
        
        // 랭킹 탭 버튼 이벤트 연결
        if (soloTabButton != null)
        {
            soloTabButton.onClick.AddListener(OnSoloTabClicked);
        }
        
        if (teamTabButton != null)
        {
            teamTabButton.onClick.AddListener(OnTeamTabClicked);
        }
        
        // informPopup에서 TipsPopup 컴포넌트를 찾고 버튼 이벤트 연결
        if (informPopup != null)
        {
            tipsPopup = informPopup.GetComponent<TipsPopup>();
            if (informPopupCloseButton != null)
            {
                informPopupCloseButton.onClick.AddListener(HideInformPopup);
            }
        }
        
        // 초기 상태 설정
        SetStatusText("로비에 접속됨");
        
        // 모든 팝업들과 패널들 초기에는 숨김
        HideLogoutPopup();
        HideSettingsPanel();
        HideGameQuitPopUp();
        HideCharacterSelectPanel();
        HidePleaseLoginPopup();
        HideEmailChangePopup();
        HideNickNameChangePopup();
        HidePasswordChangePopup();
        HideDeleteAccountPopup();
        HideRankingPanel();
        HideStoryPanel();
        HideHowToPlayPanel();
        HideInformPopup();
        
        // 개별 랭킹 탭 패널들도 초기화
        HideSoloRankingPanel();
        HideTeamRankingPanel();
        
        // 캐릭터 선택 기능 초기화 (CharacterSelectManager 사용)
        // InitializeCharacterSelection(); // 기존 메서드는 CharacterSelectManager로 대체됨
    }
    
    /// <summary>
    /// 안내 팝업을 표시합니다.
    /// </summary>
    public void ShowInformPopup()
    {
        if (informPopup == null) return;

        // tipsPopup 참조가 아직 없으면 지금 가져옵니다.
        if (tipsPopup == null)
        {
            tipsPopup = informPopup.GetComponent<TipsPopup>();
        }

        // 이제 tipsPopup 참조가 있는지 다시 확인하고 Show()를 호출합니다.
        if (tipsPopup != null)
        {
            // TipsPopup 스크립트의 Show() 함수를 직접 호출하여 1페이지 콘텐츠를 로드합니다.
            tipsPopup.Show();
        }
        else
        {
            // 스크립트가 정말 없는 경우, 경고를 남기고 오브젝트만 활성화합니다.
            Debug.LogWarning("InformPopup GameObject에 TipsPopup 스크립트가 없습니다. Inspector를 확인해주세요.");
            informPopup.SetActive(true);
        }
    }

    /// <summary>
    /// 안내 팝업을 숨깁니다.
    /// </summary>
    public void HideInformPopup()
    {
        if (informPopup == null) return;

        // 이 시점에는 tipsPopup 참조가 있을 가능성이 높지만, 안전하게 확인합니다.
        if (tipsPopup == null)
        {
            tipsPopup = informPopup.GetComponent<TipsPopup>();
        }

        if (tipsPopup != null)
        {
            // TipsPopup 스크립트의 Hide() 함수를 직접 호출합니다.
            tipsPopup.Hide();
        }
        else
        {
            // 스크립트가 없는 경우를 대비한 예외 처리
            informPopup.SetActive(false);
        }
    }
    
    /// <summary>
    /// 로비 패널을 표시 (방 목록 로딩 완료 후)
    /// </summary>
    public void ShowLobbyPanel()
    {
        if (isWaitingForRoomList)
        {
            // 방 목록 로딩이 완료되면 자동으로 로비 패널이 표시됩니다
            Debug.Log("🔄 방 목록 로딩 중이므로 로딩 완료까지 대기합니다...");
            return;
        }
        
        ShowLobbyPanelDirectly();
    }
    
    /// <summary>
    /// 로비 패널을 바로 표시 (내부 메서드)
    /// </summary>
    private void ShowLobbyPanelDirectly()
    {
        // 로딩 패널 숨기기
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }
        
        if (lobbyPanel != null)
        {
            lobbyPanel.SetActive(true);
        }
        
        if (roomPanel != null)
        {
            roomPanel.SetActive(false);
        }
        
        // UI 상태 설정
        SetStatusText("로비에 접속됨");
        SetButtonsInteractable(true);
        
        // ScrollRect 활성화 확인
        if (roomListContent != null)
        {
            EnsureScrollRectActive();
        }
        
        Debug.Log("✅ 로비 패널 표시 완료");
        
        // 🔥 핵심: 로비 패널 표시 후 즉시 캐시된 방 목록 확인
        // 이미 CheckAndDisplayCachedRoomList가 호출되므로 중복 호출 방지
    }
    
    /// <summary>
    /// 로그아웃 팝업을 표시
    /// </summary>
    public void ShowLogoutPopup()
    {
        if (logoutPopup != null)
        {
            logoutPopup.SetActive(true);
        }
    }
    
    /// <summary>
    /// 로그아웃 팝업을 숨김
    /// </summary>
    public void HideLogoutPopup()
    {
        if (logoutPopup != null)
        {
            logoutPopup.SetActive(false);
        }
    }
    
    /// <summary>
    /// 설정 관련 UI 요소들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindSettingsUI()
    {
        // Button_Setting 찾기
        if (buttonSetting == null)
        {
            GameObject buttonSettingObj = GameObject.Find("Button_Setting");
            if (buttonSettingObj != null)
            {
                buttonSetting = buttonSettingObj.GetComponent<Button>();
                // Debug.Log("✅ Button_Setting 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Button_Setting을 찾을 수 없습니다!");
            }
        }
        
        // Settings 패널 찾기
        if (settingsPanel == null)
        {
            GameObject settingsPanelObj = GameObject.Find("Settings");
            if (settingsPanelObj != null)
            {
                settingsPanel = settingsPanelObj;
                // Debug.Log("✅ Settings 패널 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Settings 패널을 찾을 수 없습니다!");
            }
        }
        
        // Settings 닫기 버튼들 찾기
        if (settingsPanel != null)
        {
            // 모든 닫기 버튼 찾기
            Button[] allButtons = settingsPanel.GetComponentsInChildren<Button>();
            int closeButtonCount = 0;
            
            foreach (Button btn in allButtons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null && btnText.text.Contains("닫기"))
                {
                    if (closeButtonCount == 0 && settingsCloseButton == null)
                    {
                        settingsCloseButton = btn;
                        closeButtonCount++;
                        // Debug.Log("✅ Settings 닫기 버튼 1 자동 연결 완료");
                    }
                    else if (closeButtonCount == 1 && settingsCloseButton2 == null)
                    {
                        settingsCloseButton2 = btn;
                        closeButtonCount++;
                        // Debug.Log("✅ Settings 닫기 버튼 2 자동 연결 완료");
                    }
                }
            }
            
            // 설정 관련 버튼들 찾기
            AutoFindSettingsButtons();
            
            // 이름으로도 찾기 시도 (닫기 텍스트가 없는 경우)
            if (settingsCloseButton == null)
            {
                Transform closeButtonTransform = settingsPanel.transform.Find("CloseButton");
                if (closeButtonTransform == null)
                {
                    closeButtonTransform = settingsPanel.transform.Find("SettingsCloseButton");
                }
                if (closeButtonTransform == null)
                {
                    closeButtonTransform = settingsPanel.transform.Find("CloseButton1");
                }
                
                if (closeButtonTransform != null)
                {
                    settingsCloseButton = closeButtonTransform.GetComponent<Button>();
                    // Debug.Log("✅ Settings 닫기 버튼 1 (이름으로) 자동 연결 완료");
                }
            }
            
            if (settingsCloseButton2 == null)
            {
                Transform closeButton2Transform = settingsPanel.transform.Find("CloseButton2");
                if (closeButton2Transform == null)
                {
                    closeButton2Transform = settingsPanel.transform.Find("SettingsCloseButton2");
                }
                
                if (closeButton2Transform != null)
                {
                    settingsCloseButton2 = closeButton2Transform.GetComponent<Button>();
                    // Debug.Log("✅ Settings 닫기 버튼 2 (이름으로) 자동 연결 완료");
                }
            }
            
            // 경고 메시지
            if (settingsCloseButton == null)
            {
                Debug.LogWarning("⚠️ Settings 닫기 버튼 1을 찾을 수 없습니다!");
            }
            if (settingsCloseButton2 == null)
            {
                Debug.LogWarning("⚠️ Settings 닫기 버튼 2를 찾을 수 없습니다!");
            }
        }
    }
    
    /// <summary>
    /// 설정 관련 버튼들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindSettingsButtons()
    {
        if (settingsPanel == null) return;
        
        Button[] allButtons = settingsPanel.GetComponentsInChildren<Button>();
        
        foreach (Button btn in allButtons)
        {
            // 버튼 이름으로 찾기
            if (emailChangeButton == null && (btn.name.Contains("EmailChange") || btn.name.Contains("Email")))
            {
                emailChangeButton = btn;
                Debug.Log("✅ EmailChangeButton 자동 연결 완료");
            }
            else if (nickNameChangeButton == null && (btn.name.Contains("NickNameChange") || btn.name.Contains("NickName") || btn.name.Contains("Nickname")))
            {
                nickNameChangeButton = btn;
                Debug.Log("✅ NickNameChangeButton 자동 연결 완료");
            }
            else if (passwordChangeButton == null && (btn.name.Contains("PasswordChange") || btn.name.Contains("Password")))
            {
                passwordChangeButton = btn;
                Debug.Log("✅ PasswordChangeButton 자동 연결 완료");
            }
            else if (deleteAccountButton == null && (btn.name.Contains("DeleteAccount") || btn.name.Contains("Delete")))
            {
                deleteAccountButton = btn;
                Debug.Log("✅ DeleteAccountButton 자동 연결 완료");
            }
            else if (settingsLogoutButton == null && (btn.name.Contains("Logout") || btn.name.Contains("logout")))
            {
                settingsLogoutButton = btn;
                Debug.Log("✅ SettingsLogoutButton 자동 연결 완료");
            }
            
            // 버튼 텍스트로 찾기
            TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                string text = btnText.text;
                
                if (emailChangeButton == null && (text.Contains("이메일") || text.Contains("Email")))
                {
                    emailChangeButton = btn;
                    Debug.Log("✅ EmailChangeButton (텍스트로) 자동 연결 완료");
                }
                else if (nickNameChangeButton == null && (text.Contains("닉네임") || text.Contains("별명") || text.Contains("Nickname")))
                {
                    nickNameChangeButton = btn;
                    Debug.Log("✅ NickNameChangeButton (텍스트로) 자동 연결 완료");
                }
                else if (passwordChangeButton == null && (text.Contains("비밀번호") || text.Contains("패스워드") || text.Contains("Password")))
                {
                    passwordChangeButton = btn;
                    Debug.Log("✅ PasswordChangeButton (텍스트로) 자동 연결 완료");
                }
                else if (deleteAccountButton == null && (text.Contains("계정") && text.Contains("삭제") || text.Contains("Delete") && text.Contains("Account")))
                {
                    deleteAccountButton = btn;
                    Debug.Log("✅ DeleteAccountButton (텍스트로) 자동 연결 완료");
                }
                else if (settingsLogoutButton == null && (text.Contains("로그아웃") || text.Contains("Logout")))
                {
                    settingsLogoutButton = btn;
                    Debug.Log("✅ SettingsLogoutButton (텍스트로) 자동 연결 완료");
                }
            }
        }
        
        // 경고 메시지
        if (emailChangeButton == null) Debug.LogWarning("⚠️ EmailChangeButton을 찾을 수 없습니다!");
        if (nickNameChangeButton == null) Debug.LogWarning("⚠️ NickNameChangeButton을 찾을 수 없습니다!");
        if (passwordChangeButton == null) Debug.LogWarning("⚠️ PasswordChangeButton을 찾을 수 없습니다!");
        if (deleteAccountButton == null) Debug.LogWarning("⚠️ DeleteAccountButton을 찾을 수 없습니다!");
        if (settingsLogoutButton == null) Debug.LogWarning("⚠️ SettingsLogoutButton을 찾을 수 없습니다!");
        
        // PleaseLoginPopup 찾기
        if (pleaseLoginPopup == null)
        {
            GameObject pleaseLoginPopupObj = GameObject.Find("PleaseLoginPopup");
            if (pleaseLoginPopupObj == null)
            {
                pleaseLoginPopupObj = GameObject.Find("Popup_PleaseLogin");
            }
            if (pleaseLoginPopupObj == null)
            {
                pleaseLoginPopupObj = GameObject.Find("LoginRequiredPopup");
            }
            
            if (pleaseLoginPopupObj != null)
            {
                pleaseLoginPopup = pleaseLoginPopupObj;
                Debug.Log("✅ PleaseLoginPopup 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ PleaseLoginPopup을 찾을 수 없습니다!");
            }
        }
        
        // 각종 팝업들 찾기
        AutoFindSettingsPopups();
        
        // 팝업 닫기 버튼들 찾기
        AutoFindPopupCloseButtons();
    }
    
    /// <summary>
    /// 설정 관련 팝업들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindSettingsPopups()
    {
        // EmailChangePopup 찾기
        if (emailChangePopup == null)
        {
            GameObject emailChangePopupObj = GameObject.Find("EmailChangePopup");
            if (emailChangePopupObj == null)
            {
                emailChangePopupObj = GameObject.Find("Popup_EmailChange");
            }
            if (emailChangePopupObj == null)
            {
                emailChangePopupObj = GameObject.Find("ChangeEmailPopup");
            }
            
            if (emailChangePopupObj != null)
            {
                emailChangePopup = emailChangePopupObj;
                Debug.Log("✅ EmailChangePopup 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ EmailChangePopup을 찾을 수 없습니다!");
            }
        }
        
        // NickNameChangePopup 찾기
        if (nickNameChangePopup == null)
        {
            GameObject nickNameChangePopupObj = GameObject.Find("NickNameChangePopup");
            if (nickNameChangePopupObj == null)
            {
                nickNameChangePopupObj = GameObject.Find("Popup_NickNameChange");
            }
            if (nickNameChangePopupObj == null)
            {
                nickNameChangePopupObj = GameObject.Find("NicknameChangePopup");
            }
            
            if (nickNameChangePopupObj != null)
            {
                nickNameChangePopup = nickNameChangePopupObj;
                Debug.Log("✅ NickNameChangePopup 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ NickNameChangePopup을 찾을 수 없습니다!");
            }
        }
        
        // PasswordChangePopup 찾기
        if (passwordChangePopup == null)
        {
            GameObject passwordChangePopupObj = GameObject.Find("PasswordChangePopup");
            if (passwordChangePopupObj == null)
            {
                passwordChangePopupObj = GameObject.Find("Popup_PasswordChange");
            }
            if (passwordChangePopupObj == null)
            {
                passwordChangePopupObj = GameObject.Find("ChangePasswordPopup");
            }
            
            if (passwordChangePopupObj != null)
            {
                passwordChangePopup = passwordChangePopupObj;
                Debug.Log("✅ PasswordChangePopup 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ PasswordChangePopup을 찾을 수 없습니다!");
            }
        }
        
        // DeleteAccountPopup 찾기
        if (deleteAccountPopup == null)
        {
            GameObject deleteAccountPopupObj = GameObject.Find("DeleteAccountPopup");
            if (deleteAccountPopupObj == null)
            {
                deleteAccountPopupObj = GameObject.Find("Popup_DeleteAccount");
            }
            if (deleteAccountPopupObj == null)
            {
                deleteAccountPopupObj = GameObject.Find("AccountDeletePopup");
            }
            
            if (deleteAccountPopupObj != null)
            {
                deleteAccountPopup = deleteAccountPopupObj;
                Debug.Log("✅ DeleteAccountPopup 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ DeleteAccountPopup을 찾을 수 없습니다!");
            }
        }
    }
    
    /// <summary>
    /// 팝업 닫기 버튼들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindPopupCloseButtons()
    {
        // PleaseLoginPopup 닫기 버튼 찾기
        if (pleaseLoginCloseButton == null && pleaseLoginPopup != null)
        {
            Button[] buttons = pleaseLoginPopup.GetComponentsInChildren<Button>();
            foreach (Button btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null && (btnText.text.Contains("닫기") || btnText.text.Contains("확인") || btnText.text.Contains("OK")))
                {
                    pleaseLoginCloseButton = btn;
                    Debug.Log("✅ PleaseLoginPopup 닫기 버튼 자동 연결 완료");
                    break;
                }
            }
        }
        
        // EmailChangePopup 닫기 버튼 찾기
        if (emailChangeCloseButton == null && emailChangePopup != null)
        {
            Button[] buttons = emailChangePopup.GetComponentsInChildren<Button>();
            foreach (Button btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null && (btnText.text.Contains("닫기") || btnText.text.Contains("취소") || btnText.text.Contains("Close")))
                {
                    emailChangeCloseButton = btn;
                    Debug.Log("✅ EmailChangePopup 닫기 버튼 자동 연결 완료");
                    break;
                }
            }
        }
        
        // NickNameChangePopup 닫기 버튼 찾기
        if (nickNameChangeCloseButton == null && nickNameChangePopup != null)
        {
            Button[] buttons = nickNameChangePopup.GetComponentsInChildren<Button>();
            foreach (Button btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null && (btnText.text.Contains("닫기") || btnText.text.Contains("취소") || btnText.text.Contains("Close")))
                {
                    nickNameChangeCloseButton = btn;
                    Debug.Log("✅ NickNameChangePopup 닫기 버튼 자동 연결 완료");
                    break;
                }
            }
        }
        
        // PasswordChangePopup 닫기 버튼 찾기
        if (passwordChangeCloseButton == null && passwordChangePopup != null)
        {
            Button[] buttons = passwordChangePopup.GetComponentsInChildren<Button>();
            foreach (Button btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null && (btnText.text.Contains("닫기") || btnText.text.Contains("취소") || btnText.text.Contains("Close")))
                {
                    passwordChangeCloseButton = btn;
                    Debug.Log("✅ PasswordChangePopup 닫기 버튼 자동 연결 완료");
                    break;
                }
            }
        }
        
        // DeleteAccountPopup 닫기 버튼 찾기
        if (deleteAccountCloseButton == null && deleteAccountPopup != null)
        {
            Button[] buttons = deleteAccountPopup.GetComponentsInChildren<Button>();
            foreach (Button btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null && (btnText.text.Contains("닫기") || btnText.text.Contains("취소") || btnText.text.Contains("Close")))
                {
                    deleteAccountCloseButton = btn;
                    Debug.Log("✅ DeleteAccountPopup 닫기 버튼 자동 연결 완료");
                    break;
                }
            }
        }
    }
    
    /// <summary>
    /// 게임 종료 관련 UI 요소들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindGameQuitUI()
    {
        // Button_Quit 찾기
        if (buttonQuit == null)
        {
            GameObject buttonQuitObj = GameObject.Find("Button_Quit");
            if (buttonQuitObj != null)
            {
                buttonQuit = buttonQuitObj.GetComponent<Button>();
                // Debug.Log("✅ Button_Quit 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Button_Quit을 찾을 수 없습니다!");
            }
        }
        
        // GameQuitPopUp 찾기
        if (gameQuitPopUp == null)
        {
            GameObject gameQuitPopUpObj = GameObject.Find("GameQuitPopUp");
            if (gameQuitPopUpObj == null)
            {
                gameQuitPopUpObj = GameObject.Find("QuitConfirmPanel");
            }
            if (gameQuitPopUpObj == null)
            {
                gameQuitPopUpObj = GameObject.Find("PopupQuitConfirm");
            }
            
            if (gameQuitPopUpObj != null)
            {
                gameQuitPopUp = gameQuitPopUpObj;
                // Debug.Log("✅ GameQuitPopUp 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ GameQuitPopUp을 찾을 수 없습니다!");
            }
        }
        
        // GameQuitPopUp 내의 확인/취소 버튼들 찾기
        if (gameQuitPopUp != null)
        {
            Button[] allButtons = gameQuitPopUp.GetComponentsInChildren<Button>();
            
            foreach (Button btn in allButtons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    string buttonText = btnText.text.ToLower();
                    
                    // 확인 버튼 찾기
                    if ((buttonText.Contains("예") || buttonText.Contains("yes") || buttonText.Contains("확인")) && quitConfirmButton == null)
                    {
                        quitConfirmButton = btn;
                        // Debug.Log("✅ 게임 종료 확인 버튼 자동 연결 완료");
                    }
                    // 취소 버튼 찾기
                    else if ((buttonText.Contains("아니오") || buttonText.Contains("no") || buttonText.Contains("취소")) && quitCancelButton == null)
                    {
                        quitCancelButton = btn;
                        // Debug.Log("✅ 게임 종료 취소 버튼 자동 연결 완료");
                    }
                }
            }
            
            // 이름으로도 찾기 시도
            if (quitConfirmButton == null)
            {
                Transform confirmTransform = gameQuitPopUp.transform.Find("QuitYes");
                if (confirmTransform == null)
                {
                    confirmTransform = gameQuitPopUp.transform.Find("ConfirmButton");
                }
                if (confirmTransform != null)
                {
                    quitConfirmButton = confirmTransform.GetComponent<Button>();
                    // Debug.Log("✅ 게임 종료 확인 버튼 (이름으로) 자동 연결 완료");
                }
            }
            
            if (quitCancelButton == null)
            {
                Transform cancelTransform = gameQuitPopUp.transform.Find("QuitNo");
                if (cancelTransform == null)
                {
                    cancelTransform = gameQuitPopUp.transform.Find("CancelButton");
                }
                if (cancelTransform != null)
                {
                    quitCancelButton = cancelTransform.GetComponent<Button>();
                    // Debug.Log("✅ 게임 종료 취소 버튼 (이름으로) 자동 연결 완룼");
                }
            }
            
            // 경고 메시지
            if (quitConfirmButton == null)
            {
                Debug.LogWarning("⚠️ 게임 종료 확인 버튼을 찾을 수 없습니다!");
            }
            if (quitCancelButton == null)
            {
                Debug.LogWarning("⚠️ 게임 종료 취소 버튼을 찾을 수 없습니다!");
            }
        }
    }
    
    /// <summary>
    /// 캐릭터 선택 관련 UI 요소들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindCharacterSelectUI()
    {
        // Button_Select 찾기
        if (buttonSelect == null)
        {
            GameObject buttonSelectObj = GameObject.Find("Button_Select");
            if (buttonSelectObj != null)
            {
                buttonSelect = buttonSelectObj.GetComponent<Button>();
                // Debug.Log("✅ Button_Select 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Button_Select을 찾을 수 없습니다!");
            }
        }
        
        // CharacterSelect 패널 찾기
        if (characterSelectPanel == null)
        {
            GameObject characterSelectPanelObj = GameObject.Find("CharacterSelectPanel");
            if (characterSelectPanelObj == null)
            {
                characterSelectPanelObj = GameObject.Find("CharacterSelect");
            }
            if (characterSelectPanelObj == null)
            {
                characterSelectPanelObj = GameObject.Find("Character Selection Panel");
            }
            
            if (characterSelectPanelObj != null)
            {
                characterSelectPanel = characterSelectPanelObj;
                // Debug.Log("✅ CharacterSelect 패널 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ CharacterSelect 패널을 찾을 수 없습니다!");
            }
        }
        
        // CharacterSelect 패널 내의 버튼들 찾기
        if (characterSelectPanel != null)
        {
            // 캐릭터 선택 버튼들 찾기
            if (characterSelectButtons == null || characterSelectButtons.Length == 0)
            {
                Button[] allButtons = characterSelectPanel.GetComponentsInChildren<Button>();
                List<Button> characterButtons = new List<Button>();
                
                foreach (Button btn in allButtons)
                {
                    // 캐릭터 선택 버튼인지 확인 (다양한 패턴 지원)
                    if (btn.name.Contains("Character") || 
                        btn.name.Contains("Char") ||
                        btn.name.Contains("ScrollRect_CharacterSlot") ||
                        btn.name.Contains("CharacterSlot") ||
                        btn.name.Contains("Slot_"))
                    {
                        characterButtons.Add(btn);
                        Debug.Log($"✅ 캐릭터 선택 버튼 발견: {btn.name}");
                    }
                }
                
                // UI 계층 구조 순서를 유지 (정렬하지 않음)
                if (characterButtons.Count > 0)
                {
                    characterSelectButtons = characterButtons.ToArray();
                    Debug.Log($"✅ 캐릭터 선택 버튼 {characterButtons.Count}개 자동 연결 완료");
                    
                    // 추가된 슬롯에 대한 디버그 정보 출력
                    for (int i = 0; i < characterSelectButtons.Length; i++)
                    {
                        Debug.Log($"  - 슬롯 {i + 1}: {characterSelectButtons[i].name} (캐릭터 ID: {i + 1})");
                    }
                }
            }
            
            // 확정 버튼 찾기
            if (characterSelectConfirmButton == null)
            {
                Button[] allButtons = characterSelectPanel.GetComponentsInChildren<Button>();
                
                foreach (Button btn in allButtons)
                {
                    TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null)
                    {
                        string buttonText = btnText.text.ToLower();
                        
                        if ((buttonText.Contains("확정") || buttonText.Contains("confirm") || buttonText.Contains("선택완료")))
                        {
                            characterSelectConfirmButton = btn;
                            // Debug.Log("✅ 캐릭터 선택 확정 버튼 자동 연결 완료");
                            break;
                        }
                    }
                }
            }
            
            // 닫기 버튼 찾기
            if (characterSelectCloseButton == null)
            {
                Button[] allButtons = characterSelectPanel.GetComponentsInChildren<Button>();
                
                foreach (Button btn in allButtons)
                {
                    TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null)
                    {
                        string buttonText = btnText.text.ToLower();
                        
                        if ((buttonText.Contains("닫기") || buttonText.Contains("close") || buttonText.Contains("취소")))
                        {
                            characterSelectCloseButton = btn;
                            // Debug.Log("✅ 캐릭터 선택 닫기 버튼 자동 연결 완료");
                            break;
                        }
                    }
                }
            }
            
            // 경고 메시지
            if (characterSelectButtons == null || characterSelectButtons.Length == 0)
            {
                Debug.LogWarning("⚠️ 캐릭터 선택 버튼들을 찾을 수 없습니다!");
            }
            if (characterSelectConfirmButton == null)
            {
                Debug.LogWarning("⚠️ 캐릭터 선택 확정 버튼을 찾을 수 없습니다!");
            }
            if (characterSelectCloseButton == null)
            {
                Debug.LogWarning("⚠️ 캐릭터 선택 닫기 버튼을 찾을 수 없습니다!");
            }
        }
    }
    
    /// <summary>
    /// CharacterSelectManager를 초기화하고 연결합니다
    /// </summary>
    private void InitializeCharacterSelectManager()
    {
        if (characterSelectPanel == null)
        {
            Debug.LogWarning("⚠️ CharacterSelect 패널이 없어서 CharacterSelectManager를 초기화할 수 없습니다!");
            return;
        }
        
        // 이미 초기화된 경우 중복 초기화 방지
        if (characterSelectManager != null)
        {
            Debug.Log("✅ CharacterSelectManager가 이미 초기화되어 있습니다.");
            return;
        }
        
        // CharacterSelectManager 컴포넌트 가져오기 (기존 것 사용, 새로 추가하지 않음)
        characterSelectManager = characterSelectPanel.GetComponent<CharacterSelectManager>();
        if (characterSelectManager == null)
        {
            // 씬에서 기존 CharacterSelectManager 찾기
            CharacterSelectManager existingManager = FindFirstObjectByType<CharacterSelectManager>();
            if (existingManager != null)
            {
                characterSelectManager = existingManager;
                Debug.Log("✅ 기존 CharacterSelectManager 발견됨");
            }
            else
            {
                Debug.LogWarning("⚠️ CharacterSelectManager를 찾을 수 없습니다. 새로 추가하지 않습니다.");
                return;
            }
        }
        else
        {
            Debug.Log("✅ CharacterSelectManager 컴포넌트 발견됨");
        }
        
        // CharacterSelectManager에 필요한 참조들 설정
        SetupCharacterSelectManagerReferences();
        
        Debug.Log("✅ CharacterSelectManager 초기화 완료");
    }
    
    /// <summary>
    /// CharacterSelectManager에 필요한 참조들을 설정합니다
    /// </summary>
    private void SetupCharacterSelectManagerReferences()
    {
        if (characterSelectManager == null) return;
        
        // ApiConfig 찾기 (LoginScene에서 사용하는 것과 동일한 설정)
        ApiConfig apiConfig = Resources.Load<ApiConfig>("ApiConfig");
        if (apiConfig == null)
        {
            Debug.LogWarning("⚠️ ApiConfig를 찾을 수 없습니다. CharacterSelectManager는 UI만 작동합니다.");
        }
        else
        {
            Debug.Log("✅ ApiConfig 발견됨 - CharacterSelectManager에 설정합니다.");
        }
        
        // CharacterSelectManager의 필드들을 리플렉션으로 설정
        var managerType = typeof(CharacterSelectManager);
        
        // apiConfig 설정 (nullable)
        var apiConfigField = managerType.GetField("apiConfig", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (apiConfigField != null)
        {
            apiConfigField.SetValue(characterSelectManager, apiConfig);
            Debug.Log($"✅ ApiConfig 설정 완료: {(apiConfig != null ? "설정됨" : "null")}");
        }
        
        // characterSelectPanel 설정
        var panelField = managerType.GetField("characterSelectPanel", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (panelField != null)
        {
            panelField.SetValue(characterSelectManager, characterSelectPanel);
        }
        
        // characterSelectButtons 설정
        var buttonsField = managerType.GetField("characterSelectButtons", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (buttonsField != null)
        {
            buttonsField.SetValue(characterSelectManager, characterSelectButtons);
        }
        
        // confirmButton 설정
        var confirmField = managerType.GetField("confirmButton", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (confirmField != null)
        {
            confirmField.SetValue(characterSelectManager, characterSelectConfirmButton);
        }
        
        // titleManager는 LobbyScene에서는 null로 설정 (사용하지 않음)
        var titleManagerField = managerType.GetField("titleManager", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (titleManagerField != null)
        {
            titleManagerField.SetValue(characterSelectManager, null);
        }
        
        // LobbyScene 콜백 설정 (중복 설정 방지)
        var callbackField = managerType.GetField("OnCharacterSelectionConfirmed", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (callbackField != null)
        {
            // 기존 콜백이 있는지 확인
            var existingCallback = callbackField.GetValue(characterSelectManager) as System.Action<int>;
            if (existingCallback == null)
            {
                callbackField.SetValue(characterSelectManager, new System.Action<int>(OnCharacterSelectionConfirmed));
                Debug.Log("✅ OnCharacterSelectionConfirmed 콜백 설정됨");
            }
            else
            {
                Debug.Log("✅ OnCharacterSelectionConfirmed 콜백이 이미 설정되어 있음");
            }
        }
        
        Debug.Log("✅ CharacterSelectManager 참조 설정 완료");
    }
    
    /// <summary>
    /// 랭킹 관련 UI 요소들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindRankingUI()
    {
        // Button_Rank 찾기
        if (buttonRank == null)
        {
            GameObject buttonRankObj = GameObject.Find("Button_Rank");
            if (buttonRankObj != null)
            {
                buttonRank = buttonRankObj.GetComponent<Button>();
                Debug.Log("✅ Button_Rank 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Button_Rank를 찾을 수 없습니다!");
            }
        }
        
        // Ranking 패널 찾기
        if (rankingPanel == null)
        {
            GameObject rankingPanelObj = GameObject.Find("RankingPanel");
            if (rankingPanelObj == null)
            {
                rankingPanelObj = GameObject.Find("Ranking");
            }
            if (rankingPanelObj == null)
            {
                rankingPanelObj = GameObject.Find("RankPanel");
            }
            
            if (rankingPanelObj != null)
            {
                rankingPanel = rankingPanelObj;
                Debug.Log("✅ Ranking 패널 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Ranking 패널을 찾을 수 없습니다!");
            }
        }
        
        // Ranking 패널 내의 닫기 버튼 찾기
        if (rankingPanel != null && rankingCloseButton == null)
        {
            Button[] allButtons = rankingPanel.GetComponentsInChildren<Button>();
            
            foreach (Button btn in allButtons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    string buttonText = btnText.text.ToLower();
                    
                    if ((buttonText.Contains("닫기") || buttonText.Contains("close") || buttonText.Contains("취소")))
                    {
                        rankingCloseButton = btn;
                        Debug.Log("✅ 랭킹 패널 닫기 버튼 자동 연결 완료");
                        break;
                    }
                }
            }
            
            // 이름으로도 찾기 시도
            if (rankingCloseButton == null)
            {
                Transform closeTransform = rankingPanel.transform.Find("CloseButton");
                if (closeTransform == null)
                {
                    closeTransform = rankingPanel.transform.Find("RankingCloseButton");
                }
                if (closeTransform == null)
                {
                    closeTransform = rankingPanel.transform.Find("Button_Close");
                }
                
                if (closeTransform != null)
                {
                    rankingCloseButton = closeTransform.GetComponent<Button>();
                    Debug.Log("✅ 랭킹 패널 닫기 버튼 (이름으로) 자동 연결 완료");
                }
            }
            
            // 경고 메시지
            if (rankingCloseButton == null)
            {
                Debug.LogWarning("⚠️ 랭킹 패널 닫기 버튼을 찾을 수 없습니다!");
            }
        }
        
        // Ranking 패널 내의 두 번째 닫기 버튼 찾기
        if (rankingPanel != null && rankingCloseButton2 == null)
        {
            Button[] allButtons = rankingPanel.GetComponentsInChildren<Button>();
            
            // 이미 첫 번째 닫기 버튼으로 할당된 것을 제외하고 두 번째 버튼 찾기
            foreach (Button btn in allButtons)
            {
                // 첫 번째 랭킹 닫기 버튼과 다른 버튼이어야 함
                if (btn != rankingCloseButton)
                {
                    TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null)
                    {
                        string buttonText = btnText.text.ToLower();
                        
                        if ((buttonText.Contains("닫기") || buttonText.Contains("close") || buttonText.Contains("취소") || buttonText.Contains("뒤로")))
                        {
                            rankingCloseButton2 = btn;
                            Debug.Log("✅ 랭킹 패널 두 번째 닫기 버튼 자동 연결 완료");
                            break;
                        }
                    }
                }
            }
            
            // 이름으로도 찾기 시도
            if (rankingCloseButton2 == null)
            {
                Transform closeTransform = rankingPanel.transform.Find("CloseButton2");
                if (closeTransform == null)
                {
                    closeTransform = rankingPanel.transform.Find("RankingCloseButton2");
                }
                if (closeTransform == null)
                {
                    closeTransform = rankingPanel.transform.Find("Button_Close2");
                }
                if (closeTransform == null)
                {
                    closeTransform = rankingPanel.transform.Find("BackButton");
                }
                if (closeTransform == null)
                {
                    closeTransform = rankingPanel.transform.Find("Button_Back");
                }
                
                if (closeTransform != null)
                {
                    rankingCloseButton2 = closeTransform.GetComponent<Button>();
                    Debug.Log("✅ 랭킹 패널 두 번째 닫기 버튼 (이름으로) 자동 연결 완료");
                }
            }
            
            // 경고 메시지 (선택사항이므로 경고 수준을 낮춤)
            if (rankingCloseButton2 == null)
            {
                Debug.Log("ℹ️ 랭킹 패널 두 번째 닫기 버튼을 찾을 수 없습니다. (선택사항)");
            }
        }
        
        // 솔로 랭킹 패널 찾기
        if (soloRankingPanel == null && rankingPanel != null)
        {
            Transform soloTransform = rankingPanel.transform.Find("SoloRankingPanel");
            if (soloTransform == null)
            {
                soloTransform = rankingPanel.transform.Find("SoloRanking");
            }
            if (soloTransform == null)
            {
                soloTransform = rankingPanel.transform.Find("Solo");
            }
            
            if (soloTransform != null)
            {
                soloRankingPanel = soloTransform.gameObject;
                Debug.Log("✅ 솔로 랭킹 패널 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ 솔로 랭킹 패널을 찾을 수 없습니다!");
            }
        }
        
        // 팀 랭킹 패널 찾기
        if (teamRankingPanel == null && rankingPanel != null)
        {
            Transform teamTransform = rankingPanel.transform.Find("TeamRankingPanel");
            if (teamTransform == null)
            {
                teamTransform = rankingPanel.transform.Find("TeamRanking");
            }
            if (teamTransform == null)
            {
                teamTransform = rankingPanel.transform.Find("Team");
            }
            
            if (teamTransform != null)
            {
                teamRankingPanel = teamTransform.gameObject;
                Debug.Log("✅ 팀 랭킹 패널 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ 팀 랭킹 패널을 찾을 수 없습니다!");
            }
        }
        
        // 솔로 랭킹 탭 버튼 찾기
        if (soloTabButton == null && rankingPanel != null)
        {
            Button[] allButtons = rankingPanel.GetComponentsInChildren<Button>();
            
            foreach (Button btn in allButtons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    string buttonText = btnText.text.ToLower();
                    
                    if ((buttonText.Contains("솔로") || buttonText.Contains("solo") || buttonText.Contains("개인")))
                    {
                        soloTabButton = btn;
                        Debug.Log("✅ 솔로 랭킹 탭 버튼 자동 연결 완료");
                        break;
                    }
                }
            }
            
            // 이름으로도 찾기 시도
            if (soloTabButton == null)
            {
                Transform soloButtonTransform = rankingPanel.transform.Find("SoloTabButton");
                if (soloButtonTransform == null)
                {
                    soloButtonTransform = rankingPanel.transform.Find("SoloTab");
                }
                if (soloButtonTransform == null)
                {
                    soloButtonTransform = rankingPanel.transform.Find("Button_Solo");
                }
                
                if (soloButtonTransform != null)
                {
                    soloTabButton = soloButtonTransform.GetComponent<Button>();
                    Debug.Log("✅ 솔로 랭킹 탭 버튼 (이름으로) 자동 연결 완료");
                }
            }
            
            // 경고 메시지
            if (soloTabButton == null)
            {
                Debug.LogWarning("⚠️ 솔로 랭킹 탭 버튼을 찾을 수 없습니다!");
            }
        }
        
        // 팀 랭킹 탭 버튼 찾기
        if (teamTabButton == null && rankingPanel != null)
        {
            Button[] allButtons = rankingPanel.GetComponentsInChildren<Button>();
            
            foreach (Button btn in allButtons)
            {
                // 이미 솔로 탭 버튼으로 할당된 것을 제외
                if (btn != soloTabButton)
                {
                    TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null)
                    {
                        string buttonText = btnText.text.ToLower();
                        
                        if ((buttonText.Contains("팀") || buttonText.Contains("team") || buttonText.Contains("그룹")))
                        {
                            teamTabButton = btn;
                            Debug.Log("✅ 팀 랭킹 탭 버튼 자동 연결 완료");
                            break;
                        }
                    }
                }
            }
            
            // 이름으로도 찾기 시도
            if (teamTabButton == null)
            {
                Transform teamButtonTransform = rankingPanel.transform.Find("TeamTabButton");
                if (teamButtonTransform == null)
                {
                    teamButtonTransform = rankingPanel.transform.Find("TeamTab");
                }
                if (teamButtonTransform == null)
                {
                    teamButtonTransform = rankingPanel.transform.Find("Button_Team");
                }
                
                if (teamButtonTransform != null)
                {
                    teamTabButton = teamButtonTransform.GetComponent<Button>();
                    Debug.Log("✅ 팀 랭킹 탭 버튼 (이름으로) 자동 연결 완료");
                }
            }
            
            // 경고 메시지
            if (teamTabButton == null)
            {
                Debug.LogWarning("⚠️ 팀 랭킹 탭 버튼을 찾을 수 없습니다!");
            }
        }
        
        // 솔로 랭킹 ListMe의 Text 컴포넌트들 찾기
        if (soloRankingPanel != null)
        {
            // Text_Rank 찾기 (내 순위)
            if (soloRankText == null)
            {
                Transform rankTextTransform = soloRankingPanel.transform.Find("ListMe/Text_Rank");
                if (rankTextTransform == null)
                {
                    rankTextTransform = FindTextByName(soloRankingPanel, "Text_Rank");
                }
                if (rankTextTransform == null)
                {
                    rankTextTransform = FindTextByName(soloRankingPanel, "Rank");
                }
                
                if (rankTextTransform != null)
                {
                    soloRankText = rankTextTransform.GetComponent<TextMeshProUGUI>();
                    Debug.Log("✅ 솔로 랭킹 순위 텍스트 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 솔로 랭킹 순위 텍스트(Text_Rank)를 찾을 수 없습니다!");
                }
            }
            
            // Text_Name 찾기 (내 닉네임)
            if (soloNameText == null)
            {
                Transform nameTextTransform = soloRankingPanel.transform.Find("ListMe/Text_Name");
                if (nameTextTransform == null)
                {
                    nameTextTransform = FindTextByName(soloRankingPanel, "Text_Name");
                }
                if (nameTextTransform == null)
                {
                    nameTextTransform = FindTextByName(soloRankingPanel, "Name");
                }
                
                if (nameTextTransform != null)
                {
                    soloNameText = nameTextTransform.GetComponent<TextMeshProUGUI>();
                    Debug.Log("✅ 솔로 랭킹 이름 텍스트 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 솔로 랭킹 이름 텍스트(Text_Name)를 찾을 수 없습니다!");
                }
            }
            
            // Text_Score 찾기 (내 점수)
            if (soloScoreText == null)
            {
                Transform scoreTextTransform = soloRankingPanel.transform.Find("ListMe/Text_Score");
                if (scoreTextTransform == null)
                {
                    scoreTextTransform = FindTextByName(soloRankingPanel, "Text_Score");
                }
                if (scoreTextTransform == null)
                {
                    scoreTextTransform = FindTextByName(soloRankingPanel, "Score");
                }
                
                if (scoreTextTransform != null)
                {
                    soloScoreText = scoreTextTransform.GetComponent<TextMeshProUGUI>();
                    Debug.Log("✅ 솔로 랭킹 점수 텍스트 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 솔로 랭킹 점수 텍스트(Text_Score)를 찾을 수 없습니다!");
                }
            }
            
            // 솔로 랭킹 ScrollRect 찾기
            if (soloRankingScrollRect == null)
            {
                ScrollRect scrollRect = soloRankingPanel.GetComponentInChildren<ScrollRect>();
                if (scrollRect != null)
                {
                    soloRankingScrollRect = scrollRect;
                    Debug.Log("✅ 솔로 랭킹 ScrollRect 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 솔로 랭킹 ScrollRect를 찾을 수 없습니다!");
                }
            }
            
            // 솔로 랭킹 Content 찾기
            if (soloRankingContent == null && soloRankingScrollRect != null)
            {
                if (soloRankingScrollRect.content != null)
                {
                    soloRankingContent = soloRankingScrollRect.content;
                    Debug.Log("✅ 솔로 랭킹 Content 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 솔로 랭킹 ScrollRect의 Content가 할당되지 않았습니다!");
                }
            }
        }
        
        // 팀 랭킹 ListMe의 Text 컴포넌트들 찾기
        if (teamRankingPanel != null)
        {
            // Text_Rank 찾기 (내 팀 순위)
            if (teamRankText == null)
            {
                Transform rankTextTransform = teamRankingPanel.transform.Find("ListMe/Text_Rank");
                if (rankTextTransform == null)
                {
                    rankTextTransform = FindTextByName(teamRankingPanel, "Text_Rank");
                }
                if (rankTextTransform == null)
                {
                    rankTextTransform = FindTextByName(teamRankingPanel, "Rank");
                }
                
                if (rankTextTransform != null)
                {
                    teamRankText = rankTextTransform.GetComponent<TextMeshProUGUI>();
                    Debug.Log("✅ 팀 랭킹 순위 텍스트 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 팀 랭킹 순위 텍스트(Text_Rank)를 찾을 수 없습니다!");
                }
            }
            
            // Text_Name 찾기 (내 닉네임)
            if (teamNameText == null)
            {
                Transform nameTextTransform = teamRankingPanel.transform.Find("ListMe/Text_Name");
                if (nameTextTransform == null)
                {
                    nameTextTransform = FindTextByName(teamRankingPanel, "Text_Name");
                }
                if (nameTextTransform == null)
                {
                    nameTextTransform = FindTextByName(teamRankingPanel, "Name");
                }
                
                if (nameTextTransform != null)
                {
                    teamNameText = nameTextTransform.GetComponent<TextMeshProUGUI>();
                    Debug.Log("✅ 팀 랭킹 이름 텍스트 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 팀 랭킹 이름 텍스트(Text_Name)를 찾을 수 없습니다!");
                }
            }
            
            // Text_Score 찾기 (내 팀 점수)
            if (teamScoreText == null)
            {
                Transform scoreTextTransform = teamRankingPanel.transform.Find("ListMe/Text_Score");
                if (scoreTextTransform == null)
                {
                    scoreTextTransform = FindTextByName(teamRankingPanel, "Text_Score");
                }
                if (scoreTextTransform == null)
                {
                    scoreTextTransform = FindTextByName(teamRankingPanel, "Score");
                }
                
                if (scoreTextTransform != null)
                {
                    teamScoreText = scoreTextTransform.GetComponent<TextMeshProUGUI>();
                    Debug.Log("✅ 팀 랭킹 점수 텍스트 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 팀 랭킹 점수 텍스트(Text_Score)를 찾을 수 없습니다!");
                }
            }
        }
        
        // 팀 랭킹 패널의 ScrollRect와 Content 자동 찾기
        if (teamRankingPanel != null)
        {
            // 팀 랭킹 ScrollRect 찾기
            if (teamRankingScrollRect == null)
            {
                ScrollRect scrollRect = teamRankingPanel.GetComponentInChildren<ScrollRect>();
                if (scrollRect != null)
                {
                    teamRankingScrollRect = scrollRect;
                    Debug.Log("✅ 팀 랭킹 ScrollRect 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 팀 랭킹 ScrollRect를 찾을 수 없습니다!");
                }
            }
            
            // 팀 랭킹 Content 찾기
            if (teamRankingContent == null && teamRankingScrollRect != null)
            {
                if (teamRankingScrollRect.content != null)
                {
                    teamRankingContent = teamRankingScrollRect.content;
                    Debug.Log("✅ 팀 랭킹 Content 자동 연결 완료");
                }
                else
                {
                    Debug.LogWarning("⚠️ 팀 랭킹 ScrollRect의 Content가 할당되지 않았습니다!");
                }
            }
        }
    }

    /// <summary>
    /// 스토리 관련 UI 요소들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindStoryUI()
    {
        // Button_Story 찾기
        if (buttonStory == null)
        {
            GameObject buttonStoryObj = GameObject.Find("Button_Story");
            if (buttonStoryObj != null)
            {
                buttonStory = buttonStoryObj.GetComponent<Button>();
                Debug.Log("✅ Button_Story 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Button_Story를 찾을 수 없습니다!");
            }
        }
        
        // Story 패널 찾기
        if (storyPanel == null)
        {
            GameObject storyPanelObj = GameObject.Find("StoryPanel");
            if (storyPanelObj == null)
            {
                storyPanelObj = GameObject.Find("Story");
            }
            if (storyPanelObj == null)
            {
                storyPanelObj = GameObject.Find("Panel_Story");
            }
            
            if (storyPanelObj != null)
            {
                storyPanel = storyPanelObj;
                Debug.Log("✅ Story 패널 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Story 패널을 찾을 수 없습니다!");
            }
        }
        
        // Story 패널 내의 닫기 버튼 찾기
        if (storyPanel != null && storyCloseButton == null)
        {
            Button[] allButtons = storyPanel.GetComponentsInChildren<Button>();
            
            foreach (Button btn in allButtons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    string buttonText = btnText.text.ToLower();
                    
                    if ((buttonText.Contains("닫기") || buttonText.Contains("close") || buttonText.Contains("취소") || buttonText.Contains("뒤로")))
                    {
                        storyCloseButton = btn;
                        Debug.Log("✅ 스토리 패널 닫기 버튼 자동 연결 완료");
                        break;
                    }
                }
            }
            
            // 이름으로도 찾기 시도
            if (storyCloseButton == null)
            {
                Transform closeTransform = storyPanel.transform.Find("CloseButton");
                if (closeTransform == null)
                {
                    closeTransform = storyPanel.transform.Find("StoryCloseButton");
                }
                if (closeTransform == null)
                {
                    closeTransform = storyPanel.transform.Find("Button_Close");
                }
                if (closeTransform == null)
                {
                    closeTransform = storyPanel.transform.Find("BackButton");
                }
                if (closeTransform == null)
                {
                    closeTransform = storyPanel.transform.Find("Button_Back");
                }
                
                if (closeTransform != null)
                {
                    storyCloseButton = closeTransform.GetComponent<Button>();
                    Debug.Log("✅ 스토리 패널 닫기 버튼 (이름으로) 자동 연결 완료");
                }
            }
            
            // 경고 메시지
            if (storyCloseButton == null)
            {
                Debug.LogWarning("⚠️ 스토리 패널 닫기 버튼을 찾을 수 없습니다!");
            }
        }
    }
    
    /// <summary>
    /// HowToPlay 관련 UI 요소들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindHowToPlayUI()
    {
        // Button_Guide 찾기
        if (buttonGuide == null)
        {
            GameObject buttonGuideObj = GameObject.Find("Button_Guide");
            if (buttonGuideObj != null)
            {
                buttonGuide = buttonGuideObj.GetComponent<Button>();
                Debug.Log("✅ Button_Guide 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Button_Guide를 찾을 수 없습니다!");
            }
        }
        
        // HowToPlay 패널 찾기
        if (howToPlayPanel == null)
        {
            GameObject howToPlayPanelObj = GameObject.Find("HowToPlay");
            if (howToPlayPanelObj == null)
            {
                howToPlayPanelObj = GameObject.Find("HowToPlayPanel");
            }
            if (howToPlayPanelObj == null)
            {
                howToPlayPanelObj = GameObject.Find("Panel_HowToPlay");
            }
            
            if (howToPlayPanelObj != null)
            {
                howToPlayPanel = howToPlayPanelObj;
                Debug.Log("✅ HowToPlay 패널 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ HowToPlay 패널을 찾을 수 없습니다!");
            }
        }
        
        // HowToPlay 패널 내의 닫기 버튼 찾기
        if (howToPlayPanel != null && howToPlayCloseButton == null)
        {
            Button[] allButtons = howToPlayPanel.GetComponentsInChildren<Button>();
            
            foreach (Button btn in allButtons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    string buttonText = btnText.text.ToLower();
                    
                    if ((buttonText.Contains("닫기") || buttonText.Contains("close") || buttonText.Contains("취소") || buttonText.Contains("뒤로")))
                    {
                        howToPlayCloseButton = btn;
                        Debug.Log("✅ HowToPlay 패널 닫기 버튼 자동 연결 완료");
                        break;
                    }
                }
            }
            
            // 이름으로도 찾기 시도
            if (howToPlayCloseButton == null)
            {
                Transform closeTransform = howToPlayPanel.transform.Find("CloseButton");
                if (closeTransform == null)
                {
                    closeTransform = howToPlayPanel.transform.Find("HowToPlayCloseButton");
                }
                if (closeTransform == null)
                {
                    closeTransform = howToPlayPanel.transform.Find("Button_Close");
                }
                if (closeTransform == null)
                {
                    closeTransform = howToPlayPanel.transform.Find("BackButton");
                }
                if (closeTransform == null)
                {
                    closeTransform = howToPlayPanel.transform.Find("Button_Back");
                }
                
                if (closeTransform != null)
                {
                    howToPlayCloseButton = closeTransform.GetComponent<Button>();
                    Debug.Log("✅ HowToPlay 패널 닫기 버튼 (이름으로) 자동 연결 완료");
                }
            }
            
            // 경고 메시지
            if (howToPlayCloseButton == null)
            {
                Debug.LogWarning("⚠️ HowToPlay 패널 닫기 버튼을 찾을 수 없습니다!");
            }
        }
        
        // HowToPlay 페이지들 자동 찾기
        if (howToPlayPanel != null)
        {
            // HowToPlayPG1 찾기
            if (howToPlayPG1 == null)
            {
                Transform pg1Transform = howToPlayPanel.transform.Find("HowToPlayPG1");
                if (pg1Transform != null)
                {
                    howToPlayPG1 = pg1Transform.gameObject;
                    Debug.Log("✅ HowToPlayPG1 자동 연결 완료");
                }
            }
            
            // HowToPlayPG2 찾기
            if (howToPlayPG2 == null)
            {
                Transform pg2Transform = howToPlayPanel.transform.Find("HowToPlayPG2");
                if (pg2Transform != null)
                {
                    howToPlayPG2 = pg2Transform.gameObject;
                    Debug.Log("✅ HowToPlayPG2 자동 연결 완료");
                }
            }
            
            // HowToPlayPG3 찾기
            if (howToPlayPG3 == null)
            {
                Transform pg3Transform = howToPlayPanel.transform.Find("HowToPlayPG3");
                if (pg3Transform != null)
                {
                    howToPlayPG3 = pg3Transform.gameObject;
                    Debug.Log("✅ HowToPlayPG3 자동 연결 완료");
                }
            }
            
            // HowToPlayPG4 찾기
            if (howToPlayPG4 == null)
            {
                Transform pg4Transform = howToPlayPanel.transform.Find("HowToPlayPG4");
                if (pg4Transform != null)
                {
                    howToPlayPG4 = pg4Transform.gameObject;
                    Debug.Log("✅ HowToPlayPG4 자동 연결 완료");
                }
            }
            
            // ArrowNext 버튼 찾기
            if (arrowNextButton == null)
            {
                Transform arrowNextTransform = howToPlayPanel.transform.Find("ArrowNext");
                if (arrowNextTransform != null)
                {
                    arrowNextButton = arrowNextTransform.GetComponent<Button>();
                    Debug.Log("✅ ArrowNext 버튼 자동 연결 완료");
                }
            }
            
            // ArrowPrev 버튼 찾기
            if (arrowPrevButton == null)
            {
                Transform arrowPrevTransform = howToPlayPanel.transform.Find("ArrowPrev");
                if (arrowPrevTransform != null)
                {
                    arrowPrevButton = arrowPrevTransform.GetComponent<Button>();
                    Debug.Log("✅ ArrowPrev 버튼 자동 연결 완료");
                }
            }
        }
    }
    
    /// <summary>
    /// 사용자 관련 UI 요소들을 자동으로 찾아서 연결
    /// </summary>
    private void AutoFindUserUI()
    {
        // Button_User 찾기
        if (buttonUser == null)
        {
            GameObject buttonUserObj = GameObject.Find("Button_User");
            if (buttonUserObj != null)
            {
                buttonUser = buttonUserObj.GetComponent<Button>();
                Debug.Log("✅ Button_User 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ Button_User를 찾을 수 없습니다!");
            }
        }
        
        // MyPagePanel 찾기
        if (myPagePanel == null)
        {
            GameObject myPagePanelObj = GameObject.Find("MyPagePanel");
            if (myPagePanelObj == null)
            {
                myPagePanelObj = GameObject.Find("MyPage");
            }
            if (myPagePanelObj == null)
            {
                myPagePanelObj = GameObject.Find("Panel_MyPage");
            }
            
            if (myPagePanelObj != null)
            {
                myPagePanel = myPagePanelObj;
                Debug.Log("✅ MyPagePanel 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ MyPagePanel을 찾을 수 없습니다!");
            }
        }
        
        // MyPagePanel 내의 Button_Back 찾기
        if (myPagePanel != null && myPageBackButton == null)
        {
            Transform backButtonTransform = myPagePanel.transform.Find("Button_Back");
            if (backButtonTransform == null)
            {
                backButtonTransform = myPagePanel.transform.Find("BackButton");
            }
            if (backButtonTransform == null)
            {
                backButtonTransform = myPagePanel.transform.Find("ButtonBack");
            }
            
            if (backButtonTransform != null)
            {
                myPageBackButton = backButtonTransform.GetComponent<Button>();
                Debug.Log("✅ MyPagePanel Button_Back 자동 연결 완료");
            }
            else
            {
                Debug.LogWarning("⚠️ MyPagePanel 내의 Button_Back을 찾을 수 없습니다!");
            }
        }
    }
    
    /// <summary>
    /// 특정 GameObject 내에서 이름으로 TextMeshProUGUI 컴포넌트를 찾는 헬퍼 메서드
    /// </summary>
    /// <param name="parent">검색할 부모 오브젝트</param>
    /// <param name="textName">찾을 텍스트 오브젝트 이름</param>
    /// <returns>찾은 Transform (없으면 null)</returns>
    private Transform FindTextByName(GameObject parent, string textName)
    {
        TextMeshProUGUI[] allTexts = parent.GetComponentsInChildren<TextMeshProUGUI>();
        
        foreach (TextMeshProUGUI text in allTexts)
        {
            if (text.gameObject.name.Contains(textName))
            {
                return text.transform;
            }
        }
        
        return null;
    }
    
    /// <summary>
    /// 랭킹 패널을 표시 (기본적으로 솔로 랭킹 표시)
    /// </summary>
    public void ShowRankingPanel()
    {
        if (rankingPanel != null)
        {
            rankingPanel.SetActive(true);
            Debug.Log("✅ 랭킹 패널 표시");
            
            // 기본적으로 솔로 랭킹 탭을 표시
            ShowSoloRanking();
        }
        else
        {
            Debug.LogWarning("⚠️ 랭킹 패널이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 랭킹 패널을 숨김
    /// </summary>
    public void HideRankingPanel()
    {
        if (rankingPanel != null)
        {
            rankingPanel.SetActive(false);
            Debug.Log("✅ 랭킹 패널 숨김");
        }
    }

    /// <summary>
    /// 스토리 패널을 표시
    /// </summary>
    public void ShowStoryPanel()
    {
        if (storyPanel != null)
        {
            storyPanel.SetActive(true);
            Debug.Log("✅ 스토리 패널 표시");
        }
        else
        {
            Debug.LogWarning("⚠️ Story 패널이 할당되지 않았습니다!");
        }
    }

    /// <summary>
    /// 스토리 패널을 숨김
    /// </summary>
    public void HideStoryPanel()
    {
        if (storyPanel != null)
        {
            storyPanel.SetActive(false);
            Debug.Log("✅ 스토리 패널 숨김");
        }
    }
    
    /// <summary>
    /// HowToPlay 패널을 표시
    /// </summary>
    public void ShowHowToPlayPanel()
    {
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(true);
            
            // 첫 번째 페이지로 초기화
            currentHowToPlayPage = 1;
            ShowHowToPlayPage(1);
            
            Debug.Log("✅ HowToPlay 패널 표시 - 첫 번째 페이지로 초기화");
        }
        else
        {
            Debug.LogWarning("⚠️ HowToPlay 패널이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// HowToPlay 패널을 숨김
    /// </summary>
    public void HideHowToPlayPanel()
    {
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(false);
            Debug.Log("✅ HowToPlay 패널 숨김");
        }
    }
    
    /// <summary>
    /// HowToPlay 다음 페이지로 이동
    /// </summary>
    public void NextHowToPlayPage()
    {
        if (currentHowToPlayPage < 4)
        {
            currentHowToPlayPage++;
            ShowHowToPlayPage(currentHowToPlayPage);
            Debug.Log($"✅ HowToPlay 페이지 {currentHowToPlayPage}로 이동");
        }
    }
    
    /// <summary>
    /// HowToPlay 이전 페이지로 이동
    /// </summary>
    public void PrevHowToPlayPage()
    {
        if (currentHowToPlayPage > 1)
        {
            currentHowToPlayPage--;
            ShowHowToPlayPage(currentHowToPlayPage);
            Debug.Log($"✅ HowToPlay 페이지 {currentHowToPlayPage}로 이동");
        }
    }
    
    /// <summary>
    /// HowToPlay 특정 페이지를 표시
    /// </summary>
    /// <param name="pageNumber">표시할 페이지 번호 (1-4)</param>
    public void ShowHowToPlayPage(int pageNumber)
    {
        // 모든 페이지 숨기기
        if (howToPlayPG1 != null) howToPlayPG1.SetActive(false);
        if (howToPlayPG2 != null) howToPlayPG2.SetActive(false);
        if (howToPlayPG3 != null) howToPlayPG3.SetActive(false);
        if (howToPlayPG4 != null) howToPlayPG4.SetActive(false);
        
        // 해당 페이지만 표시
        switch (pageNumber)
        {
            case 1:
                if (howToPlayPG1 != null) howToPlayPG1.SetActive(true);
                break;
            case 2:
                if (howToPlayPG2 != null) howToPlayPG2.SetActive(true);
                break;
            case 3:
                if (howToPlayPG3 != null) howToPlayPG3.SetActive(true);
                break;
            case 4:
                if (howToPlayPG4 != null) howToPlayPG4.SetActive(true);
                break;
        }
        
        // 화살표 버튼 상태 업데이트
        UpdateHowToPlayArrowButtons();
    }
    
    /// <summary>
    /// HowToPlay 화살표 버튼들의 활성/비활성 상태 업데이트
    /// </summary>
    private void UpdateHowToPlayArrowButtons()
    {
        // 이전 버튼: 첫 번째 페이지가 아닐 때만 활성화
        if (arrowPrevButton != null)
        {
            arrowPrevButton.interactable = (currentHowToPlayPage > 1);
        }
        
        // 다음 버튼: 마지막 페이지가 아닐 때만 활성화
        if (arrowNextButton != null)
        {
            arrowNextButton.interactable = (currentHowToPlayPage < 4);
        }
    }
    
    /// <summary>
    /// MyPagePanel을 표시
    /// </summary>
    public void ShowMyPagePanel()
    {
        if (myPagePanel != null)
        {
            myPagePanel.SetActive(true);
            Debug.Log("✅ MyPagePanel 표시");
        }
        else
        {
            Debug.LogWarning("⚠️ MyPagePanel이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// MyPagePanel을 숨김
    /// </summary>
    public void HideMyPagePanel()
    {
        if (myPagePanel != null)
        {
            myPagePanel.SetActive(false);
            Debug.Log("✅ MyPagePanel 숨김");
        }
    }
    
    /// <summary>
    /// 솔로 랭킹 탭을 표시
    /// </summary>
    public void ShowSoloRanking()
    {
        currentRankingTab = 0;
        
        // 솔로 랭킹 패널 표시
        if (soloRankingPanel != null)
        {
            soloRankingPanel.SetActive(true);
        }
        
        // 팀 랭킹 패널 숨김
        if (teamRankingPanel != null)
        {
            teamRankingPanel.SetActive(false);
        }
        
        // 탭 버튼 상태 업데이트
        UpdateTabButtonStates();
        
        // 솔로 랭킹 데이터 로드
        LoadSoloRankingData();
        
        // 내 솔로 랭킹 정보 즉시 업데이트
        UpdateMySoloRankingInfo();
        
        Debug.Log("✅ 솔로 랭킹 탭 표시");
    }
    
    /// <summary>
    /// 팀 랭킹 탭을 표시
    /// </summary>
    public void ShowTeamRanking()
    {
        currentRankingTab = 1;
        
        // 팀 랭킹 패널 표시
        if (teamRankingPanel != null)
        {
            teamRankingPanel.SetActive(true);
        }
        
        // 솔로 랭킹 패널 숨김
        if (soloRankingPanel != null)
        {
            soloRankingPanel.SetActive(false);
        }
        
        // 탭 버튼 상태 업데이트
        UpdateTabButtonStates();
        
        // 팀 랭킹 데이터 로드
        LoadTeamRankingData();
        
        // 내 팀 랭킹 정보 즉시 업데이트
        UpdateMyTeamRankingInfo();
        
        Debug.Log("✅ 팀 랭킹 탭 표시");
    }
    
    /// <summary>
    /// 솔로 랭킹 패널을 숨김
    /// </summary>
    public void HideSoloRankingPanel()
    {
        if (soloRankingPanel != null)
        {
            soloRankingPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// 팀 랭킹 패널을 숨김
    /// </summary>
    public void HideTeamRankingPanel()
    {
        if (teamRankingPanel != null)
        {
            teamRankingPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// 탭 버튼들의 상태를 업데이트 (활성/비활성 표시)
    /// </summary>
    private void UpdateTabButtonStates()
    {
        // 솔로 탭 버튼 상태 업데이트
        if (soloTabButton != null)
        {
            var soloColors = soloTabButton.colors;
            if (currentRankingTab == 0)
            {
                // 활성화된 탭 - 더 밝은 색상
                soloColors.normalColor = Color.white;
            }
            else
            {
                // 비활성화된 탭 - 더 어두운 색상
                soloColors.normalColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            }
            soloTabButton.colors = soloColors;
        }
        
        // 팀 탭 버튼 상태 업데이트
        if (teamTabButton != null)
        {
            var teamColors = teamTabButton.colors;
            if (currentRankingTab == 1)
            {
                // 활성화된 탭 - 더 밝은 색상
                teamColors.normalColor = Color.white;
            }
            else
            {
                // 비활성화된 탭 - 더 어두운 색상
                teamColors.normalColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            }
            teamTabButton.colors = teamColors;
        }
    }
    
    /// <summary>
    /// 랭킹 데이터를 로드합니다 (기존 호환성을 위해 유지, 솔로 랭킹 로드)
    /// </summary>
    private void LoadRankingData()
    {
        LoadSoloRankingData();
    }
    
    /// <summary>
    /// 솔로 랭킹 데이터를 로드합니다
    /// </summary>
    private void LoadSoloRankingData()
    {
        Debug.Log("🔄 솔로 랭킹 데이터 로딩 시작");
        
        // 실제 API 요청 시도
        Debug.Log("🌐 실제 API 요청을 시도합니다");
        StartCoroutine(FetchSoloRankingFromAPI());
        
        // 내 솔로 랭킹 정보 업데이트
        UpdateMySoloRankingInfo();
    }
    
    /// <summary>
    /// 테스트용 데모 솔로 랭킹 데이터를 로드합니다 (API 서버가 없을 때 사용)
    /// </summary>
    private void LoadDemoSoloRankingData()
    {
        Debug.Log("🎮 데모 솔로 랭킹 데이터 로딩");
        
        string demoJson = @"{
            ""success"": true,
            ""message"": ""솔로 랭킹 조회가 성공적으로 완료되었습니다."",
            ""data"": [
                {""userId"": 1, ""nickname"": ""123"", ""score"": 1000, ""wins"": 0, ""losses"": 0, ""rank"": 1},
                {""userId"": 11, ""nickname"": ""1231"", ""score"": 1000, ""wins"": 0, ""losses"": 0, ""rank"": 2},
                {""userId"": 2, ""nickname"": ""123555"", ""score"": 1000, ""wins"": 0, ""losses"": 0, ""rank"": 3},
                {""userId"": 5, ""nickname"": ""123QW"", ""score"": 1000, ""wins"": 0, ""losses"": 0, ""rank"": 4},
                {""userId"": 6, ""nickname"": ""213@"", ""score"": 1000, ""wins"": 0, ""losses"": 0, ""rank"": 5}
            ]
        }";
        
        ProcessSoloRankingData(demoJson);
    }

    /// <summary>
    /// 테스트용 데모 팀 랭킹 데이터를 로드합니다 (API 서버가 없을 때 사용)
    /// </summary>
    private void LoadDemoTeamRankingData()
    {
        Debug.Log("🎮 데모 팀 랭킹 데이터 로딩");
        
        string demoJson = @"{
            ""success"": true,
            ""message"": ""팀 랭킹 조회가 성공적으로 완료되었습니다."",
            ""data"": [
                {""userId"": 1, ""nickname"": ""TeamAlpha"", ""score"": 1500, ""wins"": 10, ""losses"": 2, ""rank"": 1},
                {""userId"": 11, ""nickname"": ""TeamBeta"", ""score"": 1400, ""wins"": 8, ""losses"": 4, ""rank"": 2},
                {""userId"": 2, ""nickname"": ""TeamGamma"", ""score"": 1300, ""wins"": 7, ""losses"": 5, ""rank"": 3},
                {""userId"": 5, ""nickname"": ""TeamDelta"", ""score"": 1200, ""wins"": 6, ""losses"": 6, ""rank"": 4},
                {""userId"": 6, ""nickname"": ""TeamOmega"", ""score"": 1100, ""wins"": 5, ""losses"": 7, ""rank"": 5}
            ]
        }";
        
        ProcessTeamRankingData(demoJson);
    }
    
    /// <summary>
    /// 실제 API에서 솔로 랭킹 데이터를 가져오는 코루틴
    /// </summary>
    private System.Collections.IEnumerator FetchSoloRankingFromAPI()
    {
        // ApiConfig에서 서버 URL 가져오기
        string apiUrl = GetSoloRankingApiUrl();
        
        Debug.Log($"🌐 솔로 랭킹 API 요청: {apiUrl}");
        SetStatusText("솔로 랭킹 데이터를 불러오는 중...");
        
        using (UnityEngine.Networking.UnityWebRequest request = UnityEngine.Networking.UnityWebRequest.Get(apiUrl))
        {
            yield return request.SendWebRequest();
            
            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ 솔로 랭킹 API 응답 성공: {request.downloadHandler.text}");
                ProcessSoloRankingData(request.downloadHandler.text);
            }
            else
            {
                Debug.LogError($"❌ 솔로 랭킹 API 요청 실패: {request.error}");
                SetStatusText($"솔로 랭킹 로딩 실패: {request.error}");
                
                // API 실패 시 데모 데이터 사용
                Debug.Log("🔄 API 실패로 데모 데이터를 사용합니다");
                LoadDemoSoloRankingData();
            }
        }
    }

    /// <summary>
    /// 실제 API에서 팀 랭킹 데이터를 가져오는 코루틴
    /// </summary>
    private System.Collections.IEnumerator FetchTeamRankingFromAPI()
    {
        // ApiConfig에서 서버 URL 가져오기
        string apiUrl = GetTeamRankingApiUrl();
        
        Debug.Log($"🌐 팀 랭킹 API 요청: {apiUrl}");
        SetStatusText("팀 랭킹 데이터를 불러오는 중...");
        
        using (UnityEngine.Networking.UnityWebRequest request = UnityEngine.Networking.UnityWebRequest.Get(apiUrl))
        {
            yield return request.SendWebRequest();
            
            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ 팀 랭킹 API 응답 성공: {request.downloadHandler.text}");
                ProcessTeamRankingData(request.downloadHandler.text);
            }
            else
            {
                Debug.LogError($"❌ 팀 랭킹 API 요청 실패: {request.error}");
                SetStatusText($"팀 랭킹 로딩 실패: {request.error}");
                
                // API 실패 시 데모 데이터 사용
                Debug.Log("🔄 API 실패로 데모 데이터를 사용합니다");
                LoadDemoTeamRankingData();
            }
        }
    }
    
    /// <summary>
    /// ApiConfig를 사용하여 솔로 랭킹 API URL을 가져옵니다
    /// </summary>
    /// <returns>솔로 랭킹 API URL</returns>
    private string GetSoloRankingApiUrl()
    {
        // ApiConfig 로드
        ApiConfig apiConfig = Resources.Load<ApiConfig>("ApiConfig");
        
        if (apiConfig != null)
        {
            string apiUrl = apiConfig.apiBaseUrl + "/api/rank/solo";
            Debug.Log($"📋 ApiConfig에서 로드된 솔로 랭킹 URL: {apiUrl}");
            return apiUrl;
        }
        else
        {
            Debug.LogWarning("⚠️ ApiConfig를 찾을 수 없습니다! 기본 URL 사용");
            return "https://j13e204.p.ssafy.io/api/rank/solo"; // 기본값
        }
    }

    /// <summary>
    /// ApiConfig를 사용하여 팀 랭킹 API URL을 가져옵니다
    /// </summary>
    /// <returns>팀 랭킹 API URL</returns>
    private string GetTeamRankingApiUrl()
    {
        // ApiConfig 로드
        ApiConfig apiConfig = Resources.Load<ApiConfig>("ApiConfig");
        
        if (apiConfig != null)
        {
            string apiUrl = apiConfig.apiBaseUrl + "/api/rank/team";
            Debug.Log($"📋 ApiConfig에서 로드된 팀 랭킹 URL: {apiUrl}");
            return apiUrl;
        }
        else
        {
            Debug.LogWarning("⚠️ ApiConfig를 찾을 수 없습니다! 기본 URL 사용");
            return "https://j13e204.p.ssafy.io/api/rank/team"; // 기본값
        }
    }
    
    /// <summary>
    /// 팀 랭킹 데이터를 로드합니다
    /// </summary>
    private void LoadTeamRankingData()
    {
        Debug.Log("🔄 팀 랭킹 데이터 로딩 시작");
        
        // 실제 API 요청 시도
        Debug.Log("🌐 실제 API 요청을 시도합니다");
        StartCoroutine(FetchTeamRankingFromAPI());
    }
    
    /// <summary>
    /// 내 솔로 랭킹 정보를 UI에 업데이트합니다
    /// </summary>
    private void UpdateMySoloRankingInfo()
    {
        // GameDataManager에서 내 솔로 랭킹 정보 가져오기
        if (GameDataManager.Instance == null)
        {
            Debug.LogWarning("⚠️ GameDataManager가 없어서 솔로 랭킹 정보를 업데이트할 수 없습니다!");
            return;
        }
        
        // Text_Rank에 솔로 순위 할당
        if (soloRankText != null)
        {
            soloRankText.text = GameDataManager.Instance.soloRank.ToString();
        }
        else
        {
            Debug.LogWarning("⚠️ soloRankText가 할당되지 않았습니다!");
        }
        
        // Text_Name에 플레이어 닉네임 할당
        if (soloNameText != null)
        {
            soloNameText.text = GameDataManager.Instance.playerNickname;
        }
        else
        {
            Debug.LogWarning("⚠️ soloNameText가 할당되지 않았습니다!");
        }
        
        // Text_Score에 솔로 점수 할당
        if (soloScoreText != null)
        {
            soloScoreText.text = GameDataManager.Instance.soloScore.ToString();
        }
        else
        {
            Debug.LogWarning("⚠️ soloScoreText가 할당되지 않았습니다!");
        }
        
        // 순위에 따른 메달 표시
        UpdateMyRankingMedal(GameDataManager.Instance.soloRank);
    }

    /// <summary>
    /// 내 랭킹에 따른 메달을 표시합니다 (ListMe 영역)
    /// </summary>
    /// <param name="myRank">내 순위 (1위, 2위, 3위 등)</param>
    private void UpdateMyRankingMedal(int myRank)
    {
        if (soloRankingPanel == null)
        {
            Debug.LogWarning("⚠️ soloRankingPanel이 할당되지 않아 메달을 표시할 수 없습니다!");
            return;
        }

        // ListMe 영역 찾기
        Transform listMeTransform = soloRankingPanel.transform.Find("ListMe");
        if (listMeTransform == null)
        {
            // ListMe가 없으면 soloRankingPanel 자체에서 메달 찾기
            listMeTransform = soloRankingPanel.transform;
        }

        // 메달 오브젝트들 찾기
        Transform goldMedal = FindChildTransform(listMeTransform.gameObject, "Icon_Medal_Gold");
        Transform silverMedal = FindChildTransform(listMeTransform.gameObject, "Icon_Medal_Silver");
        Transform bronzeMedal = FindChildTransform(listMeTransform.gameObject, "Icon_Medal_Bronze");
        
        // 모든 메달 비활성화
        if (goldMedal != null) goldMedal.gameObject.SetActive(false);
        if (silverMedal != null) silverMedal.gameObject.SetActive(false);
        if (bronzeMedal != null) bronzeMedal.gameObject.SetActive(false);
        
        // 순위에 따라 메달 활성화
        switch (myRank)
        {
            case 1: // 1위 - 골드 메달
                if (goldMedal != null)
                {
                    goldMedal.gameObject.SetActive(true);
                    Debug.Log("🥇 1위 골드 메달 표시");
                }
                else
                {
                    Debug.LogWarning("⚠️ ListMe에서 Icon_Medal_Gold를 찾을 수 없습니다!");
                }
                break;
                
            case 2: // 2위 - 실버 메달
                if (silverMedal != null)
                {
                    silverMedal.gameObject.SetActive(true);
                    Debug.Log("🥈 2위 실버 메달 표시");
                }
                else
                {
                    Debug.LogWarning("⚠️ ListMe에서 Icon_Medal_Silver를 찾을 수 없습니다!");
                }
                break;
                
            case 3: // 3위 - 브론즈 메달
                if (bronzeMedal != null)
                {
                    bronzeMedal.gameObject.SetActive(true);
                    Debug.Log("🥉 3위 브론즈 메달 표시");
                }
                else
                {
                    Debug.LogWarning("⚠️ ListMe에서 Icon_Medal_Bronze를 찾을 수 없습니다!");
                }
                break;
                
            default: // 4위 이하 - 메달 없음
                Debug.Log($"🏃 {myRank}위 - 메달 없음");
                break;
        }
    }

    /// <summary>
    /// 내 팀 랭킹 정보를 UI에 업데이트합니다
    /// </summary>
    private void UpdateMyTeamRankingInfo()
    {
        // GameDataManager에서 내 팀 랭킹 정보 가져오기
        if (GameDataManager.Instance == null)
        {
            Debug.LogWarning("⚠️ GameDataManager가 없어서 팀 랭킹 정보를 업데이트할 수 없습니다!");
            return;
        }
        
        // Text_Rank에 팀 순위 할당
        if (teamRankText != null)
        {
            teamRankText.text = GameDataManager.Instance.teamRank.ToString();
        }
        else
        {
            Debug.LogWarning("⚠️ teamRankText가 할당되지 않았습니다!");
        }
        
        // Text_Name에 플레이어 닉네임 할당
        if (teamNameText != null)
        {
            teamNameText.text = GameDataManager.Instance.playerNickname;
        }
        else
        {
            Debug.LogWarning("⚠️ teamNameText가 할당되지 않았습니다!");
        }
        
        // Text_Score에 팀 점수 할당
        if (teamScoreText != null)
        {
            teamScoreText.text = GameDataManager.Instance.teamScore.ToString();
        }
        else
        {
            Debug.LogWarning("⚠️ teamScoreText가 할당되지 않았습니다!");
        }
        
        // 순위에 따른 메달 표시
        UpdateMyTeamRankingMedal(GameDataManager.Instance.teamRank);
    }

    /// <summary>
    /// 내 팀 랭킹에 따른 메달을 표시합니다 (팀 랭킹 ListMe 영역)
    /// </summary>
    /// <param name="myTeamRank">내 팀 순위 (1위, 2위, 3위 등)</param>
    private void UpdateMyTeamRankingMedal(int myTeamRank)
    {
        if (teamRankingPanel == null)
        {
            Debug.LogWarning("⚠️ teamRankingPanel이 할당되지 않아 팀 랭킹 메달을 표시할 수 없습니다!");
            return;
        }

        // ListMe 영역 찾기
        Transform listMeTransform = teamRankingPanel.transform.Find("ListMe");
        if (listMeTransform == null)
        {
            // ListMe가 없으면 teamRankingPanel 자체에서 메달 찾기
            listMeTransform = teamRankingPanel.transform;
        }

        // 메달 오브젝트들 찾기
        Transform goldMedal = FindChildTransform(listMeTransform.gameObject, "Icon_Medal_Gold");
        Transform silverMedal = FindChildTransform(listMeTransform.gameObject, "Icon_Medal_Silver");
        Transform bronzeMedal = FindChildTransform(listMeTransform.gameObject, "Icon_Medal_Bronze");
        
        // 모든 메달 비활성화
        if (goldMedal != null) goldMedal.gameObject.SetActive(false);
        if (silverMedal != null) silverMedal.gameObject.SetActive(false);
        if (bronzeMedal != null) bronzeMedal.gameObject.SetActive(false);
        
        // 순위에 따라 메달 활성화
        switch (myTeamRank)
        {
            case 1: // 1위 - 골드 메달
                if (goldMedal != null)
                {
                    goldMedal.gameObject.SetActive(true);
                    Debug.Log("🥇 팀 1위 골드 메달 표시");
                }
                else
                {
                    Debug.LogWarning("⚠️ 팀 랭킹 ListMe에서 Icon_Medal_Gold를 찾을 수 없습니다!");
                }
                break;
                
            case 2: // 2위 - 실버 메달
                if (silverMedal != null)
                {
                    silverMedal.gameObject.SetActive(true);
                    Debug.Log("🥈 팀 2위 실버 메달 표시");
                }
                else
                {
                    Debug.LogWarning("⚠️ 팀 랭킹 ListMe에서 Icon_Medal_Silver를 찾을 수 없습니다!");
                }
                break;
                
            case 3: // 3위 - 브론즈 메달
                if (bronzeMedal != null)
                {
                    bronzeMedal.gameObject.SetActive(true);
                    Debug.Log("🥉 팀 3위 브론즈 메달 표시");
                }
                else
                {
                    Debug.LogWarning("⚠️ 팀 랭킹 ListMe에서 Icon_Medal_Bronze를 찾을 수 없습니다!");
                }
                break;
                
            default: // 4위 이하 - 메달 없음
                Debug.Log($"🏃 팀 {myTeamRank}위 - 메달 없음");
                break;
        }
    }
    
    /// <summary>
    /// 솔로 랭킹 API 응답 데이터를 처리합니다
    /// </summary>
    /// <param name="jsonResponse">API 응답 JSON 문자열</param>
    public void ProcessSoloRankingData(string jsonResponse)
    {
        try
        {
            
            // JSON 응답 파싱
            SoloRankingResponse response = JsonUtility.FromJson<SoloRankingResponse>(jsonResponse);
            
            if (response.success && response.data != null)
            {
                // 기존 데이터 클리어
                currentSoloRankingData.Clear();
                currentSoloRankingData.AddRange(response.data);
                
                
                // ScrollRect UI 업데이트
                UpdateSoloRankingScrollRect();
            }
            else
            {
                Debug.LogWarning($"⚠️ 솔로 랭킹 API 응답 오류: {response.message}");
                SetStatusText($"솔로 랭킹 로딩 실패: {response.message}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 솔로 랭킹 데이터 파싱 오류: {e.Message}");
            SetStatusText("솔로 랭킹 데이터 처리 중 오류가 발생했습니다.");
        }
    }

    /// <summary>
    /// 팀 랭킹 API 응답 데이터를 처리합니다
    /// </summary>
    /// <param name="jsonResponse">API 응답 JSON 문자열</param>
    public void ProcessTeamRankingData(string jsonResponse)
    {
        try
        {
            // JSON 응답 파싱
            TeamRankingResponse response = JsonUtility.FromJson<TeamRankingResponse>(jsonResponse);
            
            if (response.success && response.data != null)
            {
                // 기존 데이터 클리어
                currentTeamRankingData.Clear();
                currentTeamRankingData.AddRange(response.data);
                
                // ScrollRect UI 업데이트
                UpdateTeamRankingScrollRect();
            }
            else
            {
                Debug.LogWarning($"⚠️ 팀 랭킹 API 응답 오류: {response.message}");
                SetStatusText($"팀 랭킹 로딩 실패: {response.message}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 팀 랭킹 데이터 파싱 오류: {e.Message}");
            SetStatusText("팀 랭킹 데이터 처리 중 오류가 발생했습니다.");
        }
    }
    
    /// <summary>
    /// 솔로 랭킹 ScrollRect UI를 업데이트합니다
    /// </summary>
    private void UpdateSoloRankingScrollRect()
    {
        // Content 체크
        if (soloRankingContent == null)
        {
            Debug.LogError("❌ soloRankingContent가 할당되지 않았습니다!");
            return;
        }
        
        // Prefab 체크
        // 프리팹 또는 기존 아이템 체크
        if (soloRankingItemPrefab == null)
        {
            // Content의 첫 번째 자식을 템플릿으로 사용
            if (soloRankingContent.childCount > 0)
            {
                soloRankingItemPrefab = soloRankingContent.GetChild(0).gameObject;
            }
            else
            {
                Debug.LogError("❌ soloRankingItemPrefab이 할당되지 않았고 Content에 기존 아이템도 없습니다!");
                return;
            }
        }
        
        // 데이터 개수 체크
        if (currentSoloRankingData.Count == 0)
        {
            Debug.LogWarning("⚠️ 솔로 랭킹 데이터가 없습니다!");
            return;
        }
        
        // 기존 아이템들 제거 (첫 번째 아이템은 템플릿으로 보존)
        int childCount = soloRankingContent.childCount;
        
        // 첫 번째 아이템을 제외하고 나머지 삭제
        for (int i = childCount - 1; i >= 1; i--)
        {
            Destroy(soloRankingContent.GetChild(i).gameObject);
        }
        
        // 랭킹 아이템들에 데이터 할당
        int createdCount = 0;
        for (int i = 0; i < currentSoloRankingData.Count; i++)
        {
            try
            {
                SoloRankingData rankData = currentSoloRankingData[i];
                GameObject targetItem;
                
                if (i == 0 && soloRankingContent.childCount > 0)
                {
                    // 첫 번째 데이터는 기존 첫 번째 아이템에 할당
                    targetItem = soloRankingContent.GetChild(0).gameObject;
                }
                else
                {
                    // 나머지는 새로 생성
                    targetItem = Instantiate(soloRankingItemPrefab, soloRankingContent);
                }
                
                // 투명도 문제 해결: 모든 투명도를 강제로 1로 설정
                FixItemTransparency(targetItem);
                
                UpdateRankingItemUI(targetItem, rankData);
                
                // 표시 순서에 따른 메달 시스템 적용
                ApplyMedalSystem(targetItem, i);
                
                createdCount++;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"❌ 아이템 할당 실패: {e.Message}");
            }
        }
        
        SetStatusText($"솔로 랭킹 로딩 완료 ({createdCount}명)");
    }

    /// <summary>
    /// 팀 랭킹 ScrollRect UI를 업데이트합니다
    /// </summary>
    private void UpdateTeamRankingScrollRect()
    {
        // Content 체크
        if (teamRankingContent == null)
        {
            Debug.LogError("❌ teamRankingContent가 할당되지 않았습니다!");
            return;
        }
        
        // Prefab 체크
        // 프리팹 또는 기존 아이템 체크
        if (teamRankingItemPrefab == null)
        {
            // Content의 첫 번째 자식을 템플릿으로 사용
            if (teamRankingContent.childCount > 0)
            {
                teamRankingItemPrefab = teamRankingContent.GetChild(0).gameObject;
            }
            else
            {
                Debug.LogError("❌ teamRankingItemPrefab이 할당되지 않았고 Content에 기존 아이템도 없습니다!");
                return;
            }
        }
        
        // 데이터 개수 체크
        if (currentTeamRankingData.Count == 0)
        {
            Debug.LogWarning("⚠️ 팀 랭킹 데이터가 없습니다!");
            return;
        }
        
        // 기존 아이템들 제거 (첫 번째 아이템은 템플릿으로 보존)
        int childCount = teamRankingContent.childCount;
        
        // 첫 번째 아이템을 제외하고 나머지 삭제
        for (int i = childCount - 1; i >= 1; i--)
        {
            Destroy(teamRankingContent.GetChild(i).gameObject);
        }
        
        // 랭킹 아이템들에 데이터 할당
        int createdCount = 0;
        for (int i = 0; i < currentTeamRankingData.Count; i++)
        {
            try
            {
                TeamRankingData rankData = currentTeamRankingData[i];
                GameObject targetItem;
                
                if (i == 0 && teamRankingContent.childCount > 0)
                {
                    // 첫 번째 데이터는 기존 첫 번째 아이템에 할당
                    targetItem = teamRankingContent.GetChild(0).gameObject;
                }
                else
                {
                    // 나머지는 새로 생성
                    targetItem = Instantiate(teamRankingItemPrefab, teamRankingContent);
                }
                
                // 투명도 문제 해결: 모든 투명도를 강제로 1로 설정
                FixItemTransparency(targetItem);
                
                UpdateTeamRankingItemUI(targetItem, rankData);
                
                // 표시 순서에 따른 메달 시스템 적용
                ApplyMedalSystem(targetItem, i);
                
                createdCount++;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"❌ 팀 랭킹 아이템 할당 실패: {e.Message}");
            }
        }
        
        SetStatusText($"팀 랭킹 로딩 완료 ({createdCount}명)");
    }
    
    /// <summary>
    /// 테스트용: 강제로 솔로 랭킹 데이터를 로드하고 UI를 업데이트합니다
    /// Unity Inspector에서 버튼으로 호출하거나 스크립트에서 직접 호출 가능
    /// </summary>
    [ContextMenu("테스트: 솔로 랭킹 데이터 강제 로드")]
    public void TestLoadSoloRankingData()
    {
        LoadDemoSoloRankingData();
    }

    /// <summary>
    /// 테스트용: 강제로 팀 랭킹 데이터를 로드하고 UI를 업데이트합니다
    /// Unity Inspector에서 버튼으로 호출하거나 스크립트에서 직접 호출 가능
    /// </summary>
    [ContextMenu("테스트: 팀 랭킹 데이터 강제 로드")]
    public void TestLoadTeamRankingData()
    {
        LoadDemoTeamRankingData();
    }

    /// <summary>
    /// 테스트용: 강제로 팀 랭킹 정보를 업데이트합니다
    /// Unity Inspector에서 버튼으로 호출하거나 스크립트에서 직접 호출 가능
    /// </summary>
    [ContextMenu("테스트: 팀 랭킹 정보 강제 업데이트")]
    public void TestUpdateMyTeamRankingInfo()
    {
        UpdateMyTeamRankingInfo();
    }
    
    /// <summary>
    /// 개별 랭킹 아이템의 UI를 업데이트합니다
    /// </summary>
    /// <param name="item">업데이트할 아이템 GameObject</param>
    /// <param name="rankData">할당할 랭킹 데이터</param>
    private void UpdateRankingItemUI(GameObject item, SoloRankingData rankData)
    {
        // 순위 텍스트 업데이트
        TextMeshProUGUI rankText = FindChildText(item, "Text_Rank");
        if (rankText != null)
        {
            rankText.text = rankData.rank.ToString();
        }
        else
        {
            Debug.LogWarning($"❌ Text_Rank를 찾을 수 없습니다: {item.name}");
        }
        
        // 닉네임 텍스트 업데이트
        TextMeshProUGUI nameText = FindChildText(item, "Text_Name");
        if (nameText != null)
        {
            nameText.text = rankData.nickname;
        }
        else
        {
            Debug.LogWarning($"❌ Text_Name을 찾을 수 없습니다: {item.name}");
        }
        
        // 점수 텍스트 업데이트
        TextMeshProUGUI scoreText = FindChildText(item, "Text_Score");
        if (scoreText != null)
        {
            scoreText.text = rankData.score.ToString();
        }
        else
        {
            Debug.LogWarning($"❌ Text_Score를 찾을 수 없습니다: {item.name}");
        }
    }

    /// <summary>
    /// 개별 팀 랭킹 아이템의 UI를 업데이트합니다
    /// </summary>
    /// <param name="item">업데이트할 아이템 GameObject</param>
    /// <param name="rankData">할당할 팀 랭킹 데이터</param>
    private void UpdateTeamRankingItemUI(GameObject item, TeamRankingData rankData)
    {
        // 순위 텍스트 업데이트
        TextMeshProUGUI rankText = FindChildText(item, "Text_Rank");
        if (rankText != null)
        {
            rankText.text = rankData.rank.ToString();
        }
        else
        {
            Debug.LogWarning($"❌ Text_Rank를 찾을 수 없습니다: {item.name}");
        }
        
        // 닉네임 텍스트 업데이트
        TextMeshProUGUI nameText = FindChildText(item, "Text_Name");
        if (nameText != null)
        {
            nameText.text = rankData.nickname;
        }
        else
        {
            Debug.LogWarning($"❌ Text_Name을 찾을 수 없습니다: {item.name}");
        }
        
        // 점수 텍스트 업데이트
        TextMeshProUGUI scoreText = FindChildText(item, "Text_Score");
        if (scoreText != null)
        {
            scoreText.text = rankData.score.ToString();
        }
        else
        {
            Debug.LogWarning($"❌ Text_Score를 찾을 수 없습니다: {item.name}");
        }
    }
    
    /// <summary>
    /// 표시 순서에 따라 메달을 표시하는 메서드
    /// </summary>
    /// <param name="item">랭킹 아이템 GameObject</param>
    /// <param name="displayIndex">표시 순서 (0: 첫번째, 1: 두번째, 2: 세번째...)</param>
    private void ApplyMedalSystem(GameObject item, int displayIndex)
    {
        // 메달 오브젝트들 찾기
        Transform goldMedal = FindChildTransform(item, "Icon_Medal_Gold");
        Transform silverMedal = FindChildTransform(item, "Icon_Medal_Silver");
        Transform bronzeMedal = FindChildTransform(item, "Icon_Medal_Bronze");
        
        // 모든 메달 비활성화
        if (goldMedal != null) goldMedal.gameObject.SetActive(false);
        if (silverMedal != null) silverMedal.gameObject.SetActive(false);
        if (bronzeMedal != null) bronzeMedal.gameObject.SetActive(false);
        
        // 표시 순서에 따라 메달 활성화
        switch (displayIndex)
        {
            case 0: // 첫 번째 표시 아이템
                if (goldMedal != null)
                {
                    goldMedal.gameObject.SetActive(true);
                }
                break;
                
            case 1: // 두 번째 표시 아이템
                if (silverMedal != null)
                {
                    silverMedal.gameObject.SetActive(true);
                }
                break;
                
            case 2: // 세 번째 표시 아이템
                if (bronzeMedal != null)
                {
                    bronzeMedal.gameObject.SetActive(true);
                }
                break;
        }
    }
    
    /// <summary>
    /// GameObject의 자식에서 특정 이름의 Transform을 찾는 헬퍼 메서드
    /// </summary>
    /// <param name="parent">부모 GameObject</param>
    /// <param name="childName">찾을 자식 오브젝트 이름</param>
    /// <returns>찾은 Transform (없으면 null)</returns>
    private Transform FindChildTransform(GameObject parent, string childName)
    {
        Transform[] children = parent.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child.name == childName)
            {
                return child;
            }
        }
        return null;
    }
    
    /// <summary>
    /// 생성된 아이템의 투명도 문제를 해결합니다
    /// </summary>
    /// <param name="item">수정할 아이템 GameObject</param>
    private void FixItemTransparency(GameObject item)
    {
        // 1. CanvasGroup Alpha 수정
        CanvasGroup canvasGroup = item.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1.0f;
        }
        
        // 2. 모든 Image 컴포넌트 Alpha 수정
        Image[] images = item.GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            Color imgColor = img.color;
            if (imgColor.a < 1.0f)
            {
                imgColor.a = 1.0f;
                img.color = imgColor;
            }
        }
        
        // 3. 모든 TextMeshProUGUI 컴포넌트 Alpha 수정
        TextMeshProUGUI[] texts = item.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI text in texts)
        {
            Color textColor = text.color;
            if (textColor.a < 1.0f)
            {
                textColor.a = 1.0f;
                text.color = textColor;
            }
            
            // 텍스트 색상을 하얀색으로 설정
            text.color = Color.white;
        }
        
        // 4. 아이템 자체를 활성화
        item.SetActive(true);
    }
    
    /// <summary>
    /// GameObject의 자식에서 특정 이름의 TextMeshProUGUI를 찾는 헬퍼 메서드
    /// </summary>
    /// <param name="parent">부모 GameObject</param>
    /// <param name="textName">찾을 텍스트 오브젝트 이름</param>
    /// <returns>찾은 TextMeshProUGUI (없으면 null)</returns>
    private TextMeshProUGUI FindChildText(GameObject parent, string textName)
    {
        Transform textTransform = parent.transform.Find(textName);
        if (textTransform != null)
        {
            return textTransform.GetComponent<TextMeshProUGUI>();
        }
        
        // 직접 찾기가 실패하면 모든 자식에서 이름으로 검색
        TextMeshProUGUI[] allTexts = parent.GetComponentsInChildren<TextMeshProUGUI>();
        foreach (TextMeshProUGUI text in allTexts)
        {
            if (text.gameObject.name.Contains(textName))
            {
                return text;
            }
        }
        
        Debug.LogWarning($"⚠️ {parent.name}에서 {textName}을 찾을 수 없습니다!");
        return null;
    }
    
    /// <summary>
    /// 설정 패널을 표시
    /// </summary>
    public void ShowSettingsPanel()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
            // Debug.Log("🎮 Settings 패널 열림");
        }
        else
        {
            Debug.LogWarning("⚠️ Settings 패널이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 설정 패널을 숨김
    /// </summary>
    public void HideSettingsPanel()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
            // Debug.Log("🎮 Settings 패널 닫힘");
        }
        else
        {
            Debug.LogWarning("⚠️ Settings 패널이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 설정 패널이 활성화되어 있는지 확인
    /// </summary>
    /// <returns>설정 패널 활성화 여부</returns>
    public bool IsSettingsPanelActive()
    {
        return settingsPanel != null && settingsPanel.activeInHierarchy;
    }
    
    /// <summary>
    /// 게임 종료 팝업을 표시
    /// </summary>
    public void ShowGameQuitPopUp()
    {
        if (gameQuitPopUp != null)
        {
            gameQuitPopUp.SetActive(true);
            // Debug.Log("🎮 게임 종료 팝업 열림");
        }
        else
        {
            Debug.LogWarning("⚠️ 게임 종료 팝업이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 게임 종료 팝업을 숨김
    /// </summary>
    public void HideGameQuitPopUp()
    {
        if (gameQuitPopUp != null)
        {
            gameQuitPopUp.SetActive(false);
            // Debug.Log("🎮 게임 종료 팝업 닫힘");
        }
        else
        {
            Debug.LogWarning("⚠️ 게임 종료 팝업이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 캐릭터 선택 패널을 표시
    /// </summary>
    public void ShowCharacterSelectPanel()
    {
        if (characterSelectPanel != null)
        {
            characterSelectPanel.SetActive(true);
            Debug.Log("🎮 캐릭터 선택 패널 열림");
            
            // CharacterSelectManager를 통해 패널 표시
            if (characterSelectManager != null)
            {
                // CharacterSelectManager의 유효성 검사
                var characterSelectButtons = characterSelectManager.GetType().GetField("characterSelectButtons", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.GetValue(characterSelectManager) as Button[];
                
                if (characterSelectButtons == null || characterSelectButtons.Length == 0)
                {
                    Debug.LogError("❌ CharacterSelectManager의 characterSelectButtons가 설정되지 않았습니다!");
                    SetStatusText("캐릭터 선택 버튼이 설정되지 않았습니다");
                    return;
                }
                
                // null 버튼 검사
                bool hasNullButton = false;
                for (int i = 0; i < characterSelectButtons.Length; i++)
                {
                    if (characterSelectButtons[i] == null)
                    {
                        Debug.LogError($"❌ characterSelectButtons[{i}]가 null입니다!");
                        hasNullButton = true;
                    }
                }
                
                if (hasNullButton)
                {
                    SetStatusText("캐릭터 선택 버튼 설정에 문제가 있습니다");
                    return;
                }
                
                // 현재 선택된 캐릭터 정보 표시
                if (GameDataManager.Instance != null && GameDataManager.Instance.selectedCharacterId > 0)
                {
                    SetStatusText($"현재 선택된 캐릭터: {GameDataManager.Instance.selectedCharacterId}번");
                    
                    // CharacterSelectManager의 StageCharacter를 호출하여 시각적 업데이트
                    var stageCharacterMethod = typeof(CharacterSelectManager).GetMethod("StageCharacter", 
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                    if (stageCharacterMethod != null)
                    {
                        try
                        {
                            stageCharacterMethod.Invoke(characterSelectManager, new object[] { GameDataManager.Instance.selectedCharacterId });
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"❌ StageCharacter 호출 중 오류 발생: {ex.Message}");
                            if (ex.InnerException != null)
                            {
                                Debug.LogError($"   내부 오류: {ex.InnerException.Message}");
                            }
                            SetStatusText("캐릭터 선택 중 오류가 발생했습니다");
                        }
                    }
                }
                else
                {
                    SetStatusText("캐릭터를 선택해주세요");
                }
            }
            else
            {
                Debug.LogWarning("⚠️ CharacterSelectManager가 초기화되지 않았습니다!");
                SetStatusText("캐릭터 선택 기능을 사용할 수 없습니다");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ 캐릭터 선택 패널이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 캐릭터 선택 패널을 숨김
    /// </summary>
    public void HideCharacterSelectPanel()
    {
        if (characterSelectPanel != null)
        {
            characterSelectPanel.SetActive(false);
            // Debug.Log("🎮 캐릭터 선택 패널 닫힘");
            SetStatusText("로비에 접속됨");
        }
        else
        {
            Debug.LogWarning("⚠️ 캐릭터 선택 패널이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 방 생성 팝업을 표시
    /// </summary>
    public void ShowCreateRoomPopup()
    {
        if (createRoomPopUp != null)
        {
            createRoomPopUp.ShowPopup();
        }
    }
    
    /// <summary>
    /// 방 생성 팝업을 숨김
    /// </summary>
    public void HideCreateRoomPopup()
    {
        if (createRoomPopUp != null)
        {
            createRoomPopUp.HidePopup();
        }
    }
    
    /// <summary>
    /// 방 참여 팝업을 표시
    /// </summary>
    public void ShowJoinRoomPopup()
    {
        if (joinRoomPopUp != null)
        {
            joinRoomPopUp.ShowPopup();
        }
    }
    
    /// <summary>
    /// 방 참여 팝업을 숨김
    /// </summary>
    public void HideJoinRoomPopup()
    {
        if (joinRoomPopUp != null)
        {
            joinRoomPopUp.HidePopup();
        }
    }
    
    /// <summary>
    /// 룸 패널을 표시
    /// </summary>
    public void ShowRoomPanel()
    {
        if (lobbyPanel != null)
        {
            lobbyPanel.SetActive(false);
        }
        
        if (roomPanel != null)
        {
            roomPanel.SetActive(true);
        }
        
        // 룸 정보 업데이트
        UpdateRoomInfo();
    }
    
    /// <summary>
    /// 룸 정보를 업데이트
    /// </summary>
    private void UpdateRoomInfo()
    {
        if (roomInfoText != null && GameDataManager.Instance != null)
        {
            roomInfoText.text = $"룸: {GameDataManager.Instance.roomName}\n최대 인원: {GameDataManager.Instance.maxPlayers}명";
        }
        
        if (playerListText != null)
        {
            playerListText.text = "플레이어 목록:\n- " + (GameDataManager.Instance?.playerNickname ?? "Unknown");
        }
    }
    
    /// <summary>
    /// 상태 텍스트를 설정
    /// </summary>
    /// <param name="message">표시할 메시지</param>
    public void SetStatusText(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        // Debug.Log($"🎮 {message}");
    }
    
    /// <summary>
    /// 버튼들의 상호작용 가능 여부를 설정
    /// </summary>
    /// <param name="interactable">상호작용 가능 여부</param>
    public void SetButtonsInteractable(bool interactable)
    {
        if (quickMatchButton != null)
        {
            quickMatchButton.interactable = interactable;
        }
        
        if (createRoomButton != null)
        {
            createRoomButton.interactable = interactable;
        }
        
        if (joinRoomButton != null)
        {
            joinRoomButton.interactable = interactable;
        }
    }
    
    // 버튼 클릭 이벤트 핸들러들
    private void OnQuickMatchClicked()
    {
        Debug.Log("🎮 빠른 매칭 버튼 클릭");
        if (gameLauncher != null)
        {
            gameLauncher.OnQuickMatchClicked();
        }
    }
    
    private void OnCreateRoomClicked()
    {
        Debug.Log("🎮 방 생성 버튼 클릭");
        
        // CreateRoomPopUp 표시
        if (createRoomPopUp != null)
        {
            createRoomPopUp.ShowPopup();
        }
        else
        {
            Debug.LogError("❌ CreateRoomPopUp을 찾을 수 없습니다!");
        }
    }
    
    private void OnJoinRoomClicked()
    {
        Debug.Log("🎮 방 참여 버튼 클릭");
        
        // JoinRoomPopUp 표시
        if (joinRoomPopUp != null)
        {
            joinRoomPopUp.ShowPopup();
        }
        else
        {
            Debug.LogError("❌ JoinRoomPopUp을 찾을 수 없습니다!");
        }
    }
    
    private void OnLeaveRoomClicked()
    {
        Debug.Log("🎮 방 나가기 버튼 클릭");
        ShowLobbyPanel();
        SetStatusText("로비로 돌아왔습니다");
    }
    
    private void OnStartGameClicked()
    {
        Debug.Log("🎮 게임 시작 버튼 클릭");
        // TODO: 게임 씬으로 이동
        UnityEngine.SceneManagement.SceneManager.LoadScene(gameSceneName);
    }
    
    private void OnButtonBackClicked()
    {
        Debug.Log("🎮 뒤로가기 버튼 클릭 - 로그아웃 팝업 표시");
        ShowLogoutPopup();
    }
    
    private void OnLogoutConfirmClicked()
    {
        Debug.Log("🎮 로그아웃 확인 버튼 클릭");
        HideLogoutPopup();
        
        // 포톤 서버 연결 해제 및 로그아웃 처리
        StartCoroutine(LogoutAndDisconnect());
    }
    
    /// <summary>
    /// 포톤 서버 연결 해제 및 로그아웃을 처리하는 코루틴
    /// </summary>
    private System.Collections.IEnumerator LogoutAndDisconnect()
    {
        SetStatusText("로그아웃 처리 중...");
        
        // 1. 포톤 서버 연결 해제
        Debug.Log("🔌 포톤 서버 연결 해제 중...");
        SetStatusText("포톤 서버 연결 해제 중...");
        
        // 씬의 모든 NetworkRunner 찾기
        NetworkRunner[] allRunners = FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None);
        Debug.Log($"🔍 발견된 NetworkRunner 개수: {allRunners.Length}");
        
        // 모든 NetworkRunner에 대해 Shutdown 호출 및 완전 정리
        foreach (var runner in allRunners)
        {
            if (runner != null)
            {
                Debug.Log($"🔌 NetworkRunner Shutdown 호출: {runner.name}");
                if (runner.IsRunning)
                {
                    runner.Shutdown();
                }
                // NetworkRunner 오브젝트 완전 삭제
                DestroyImmediate(runner.gameObject);
            }
        }
        
        // GameLauncher를 통한 추가 정리
        GameLauncher gameLauncher = FindFirstObjectByType<GameLauncher>();
        if (gameLauncher != null)
        {
            gameLauncher.DisconnectFromPhoton();
        }
        
        // TitleManager의 NetworkRunner 정리 메서드 호출
        TitleManager.CleanupAllNetworkRunners();
        
        Debug.Log("✅ 포톤 서버 연결 해제 완료");
        
        // 2. 플레이어 정보 초기화
        if (GameDataManager.Instance != null)
        {
            bool wasGuestLogin = GameDataManager.Instance.isGuestLogin;
            
            // 모든 플레이어 정보 초기화
            GameDataManager.Instance.playerNickname = "";
            GameDataManager.Instance.isGuestLogin = true; // 기본값으로 설정
            GameDataManager.Instance.playerId = 0;
            GameDataManager.Instance.playerUUID = "";
            GameDataManager.Instance.soloScore = 0;
            GameDataManager.Instance.soloWins = 0;
            GameDataManager.Instance.soloLosses = 0;
            GameDataManager.Instance.soloRank = 0;
            GameDataManager.Instance.teamScore = 0;
            GameDataManager.Instance.teamWins = 0;
            GameDataManager.Instance.teamLosses = 0;
            GameDataManager.Instance.teamRank = 0;
            GameDataManager.Instance.SetSelectedCharacterId(0);
            GameDataManager.Instance.roomName = "";
            GameDataManager.Instance.maxPlayers = 2;
            GameDataManager.Instance.isPrivateRoom = false;
            
            // 방 목록 캐시도 정리
            GameDataManager.Instance.ClearRoomListCache();
            
            // 게스트 로그인과 일반 로그인을 다르게 처리
            if (wasGuestLogin)
            {
                SetStatusText("게스트 모드를 종료합니다. 로그인 씬으로 이동합니다...");
                Debug.Log("✅ 게스트 모드 종료 - 모든 플레이어 정보 초기화됨");
            }
            else
            {
                SetStatusText("로그아웃되었습니다. 로그인 씬으로 이동합니다...");
                Debug.Log("✅ 로그아웃 완료 - 모든 플레이어 정보 초기화됨");
            }
        }
        
        // 3. 잠시 대기 후 로그인 씬으로 이동
        yield return new WaitForSeconds(1.5f);
        UnityEngine.SceneManagement.SceneManager.LoadScene("LoginScene");
    }
    
    /// <summary>
    /// 지연 후 로그인 씬으로 이동하는 코루틴
    /// </summary>
    /// <param name="delay">지연 시간</param>
    private System.Collections.IEnumerator LoadLoginSceneAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        UnityEngine.SceneManagement.SceneManager.LoadScene("LoginScene");
    }
    
    private void OnLogoutCancelClicked()
    {
        Debug.Log("🎮 로그아웃 취소 버튼 클릭");
        HideLogoutPopup();
    }
    
    private void OnSettingsButtonClicked()
    {
        Debug.Log("🎮 설정 버튼 클릭");
        ShowSettingsPanel();
    }
    
    private void OnSettingsCloseClicked()
    {
        Debug.Log("🎮 설정 패널 닫기 버튼 클릭");
        HideSettingsPanel();
    }
    
    private void OnGameQuitClicked()
    {
        Debug.Log("🎮 게임 종료 버튼 클릭");
        ShowGameQuitPopUp();
    }
    
    private void OnGameQuitConfirmClicked()
    {
        Debug.Log("🎮 게임 종료 확인 버튼 클릭 - 게임 종료");
        
        // 게임 종료
        Application.Quit(); // 빌드된 게임(.exe)을 종료합니다.
        
        // 유니티 에디터에서 테스트할 때 플레이 모드를 중지
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
    
    private void OnGameQuitCancelClicked()
    {
        Debug.Log("🎮 게임 종료 취소 버튼 클릭");
        HideGameQuitPopUp();
    }
    
    private void OnButtonSelectClicked()
    {
        Debug.Log("🎮 캐릭터 선택 버튼 클릭");
        ShowCharacterSelectPanel();
    }
    
    private void OnCharacterSelectCloseClicked()
    {
        Debug.Log("🎮 캐릭터 선택 패널 닫기 버튼 클릭");
        HideCharacterSelectPanel();
    }
    
    /// <summary>
    /// 랭킹 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnButtonRankClicked()
    {
        Debug.Log("🎮 랭킹 버튼 클릭");
        
        // GameDataManager가 없으면 로그인되지 않은 상태로 간주
        if (GameDataManager.Instance == null)
        {
            Debug.Log("❌ GameDataManager가 없음 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
            return;
        }
        
        // 게스트 로그인 상태 확인
        if (GameDataManager.Instance.isGuestLogin)
        {
            Debug.Log("🎮 게스트 로그인 상태 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
        }
        else
        {
            Debug.Log("🎮 일반 회원 로그인 상태 - 랭킹 패널 표시");
            ShowRankingPanel();
        }
    }
    
    /// <summary>
    /// 랭킹 패널 닫기 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnRankingCloseClicked()
    {
        Debug.Log("🎮 랭킹 패널 닫기 버튼 클릭");
        HideRankingPanel();
    }

    /// <summary>
    /// 스토리 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnButtonStoryClicked()
    {
        Debug.Log("🎮 스토리 버튼 클릭");
        ShowStoryPanel();
    }

    /// <summary>
    /// 스토리 패널 닫기 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnStoryCloseClicked()
    {
        Debug.Log("🎮 스토리 패널 닫기 버튼 클릭");
        HideStoryPanel();
    }
    
    /// <summary>
    /// 게임 가이드 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnButtonGuideClicked()
    {
        Debug.Log("🎮 게임 가이드 버튼 클릭");
        ShowHowToPlayPanel();
    }
    
    /// <summary>
    /// HowToPlay 패널 닫기 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnHowToPlayCloseClicked()
    {
        Debug.Log("🎮 HowToPlay 패널 닫기 버튼 클릭");
        HideHowToPlayPanel();
    }
    
    /// <summary>
    /// HowToPlay ArrowNext 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnArrowNextClicked()
    {
        Debug.Log("🎮 HowToPlay ArrowNext 버튼 클릭");
        NextHowToPlayPage();
    }
    
    /// <summary>
    /// HowToPlay ArrowPrev 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnArrowPrevClicked()
    {
        Debug.Log("🎮 HowToPlay ArrowPrev 버튼 클릭");
        PrevHowToPlayPage();
    }
    
    /// <summary>
    /// Button_User 클릭 이벤트 핸들러
    /// </summary>
    private void OnButtonUserClicked()
    {
        Debug.Log("🎮 Button_User 클릭");
        
        // GameDataManager가 없으면 로그인되지 않은 상태로 간주
        if (GameDataManager.Instance == null)
        {
            Debug.Log("❌ GameDataManager가 없음 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
            return;
        }
        
        // 게스트 로그인 상태 확인
        if (GameDataManager.Instance.isGuestLogin)
        {
            Debug.Log("🎮 게스트 로그인 상태 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
        }
        else
        {
            Debug.Log("🎮 일반 회원 로그인 상태 - MyPagePanel 표시");
            ShowMyPagePanel();
        }
    }
    
    /// <summary>
    /// MyPagePanel의 Button_Back 클릭 이벤트 핸들러
    /// </summary>
    private void OnMyPageBackClicked()
    {
        Debug.Log("🎮 MyPagePanel Button_Back 클릭 - 로비로 돌아가기");
        HideMyPagePanel();
    }
    
    /// <summary>
    /// 솔로 랭킹 탭 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnSoloTabClicked()
    {
        Debug.Log("🎮 솔로 랭킹 탭 클릭");
        ShowSoloRanking();
    }
    
    /// <summary>
    /// 팀 랭킹 탭 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnTeamTabClicked()
    {
        Debug.Log("🎮 팀 랭킹 탭 클릭");
        ShowTeamRanking();
    }
    
    /// <summary>
    /// 이메일 변경 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnEmailChangeButtonClicked()
    {
        Debug.Log("🎮 이메일 변경 버튼 클릭");
        
        // GameDataManager가 없으면 로그인되지 않은 상태로 간주
        if (GameDataManager.Instance == null)
        {
            Debug.Log("❌ GameDataManager가 없음 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
            return;
        }
        
        // 게스트 로그인 상태 확인
        if (GameDataManager.Instance.isGuestLogin)
        {
            Debug.Log("🎮 게스트 로그인 상태 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
        }
        else
        {
            Debug.Log("🎮 일반 회원 로그인 상태 - 이메일 변경 팝업 표시");
            ShowEmailChangePopup();
        }
    }
    
    /// <summary>
    /// 로그인 필요 팝업 닫기 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnPleaseLoginCloseClicked()
    {
        Debug.Log("🎮 로그인 필요 팝업 닫기 버튼 클릭");
        HidePleaseLoginPopup();
    }
    
    /// <summary>
    /// 이메일 변경 팝업 닫기 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnEmailChangeCloseClicked()
    {
        Debug.Log("🎮 이메일 변경 팝업 닫기 버튼 클릭");
        HideEmailChangePopup();
    }
    
    /// <summary>
    /// 로그인 필요 팝업을 표시
    /// </summary>
    public void ShowPleaseLoginPopup()
    {
        if (pleaseLoginPopup != null)
        {
            pleaseLoginPopup.SetActive(true);
            Debug.Log("✅ 로그인 필요 팝업 표시");
        }
        else
        {
            Debug.LogWarning("⚠️ PleaseLoginPopup이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 로그인 필요 팝업을 숨김
    /// </summary>
    public void HidePleaseLoginPopup()
    {
        if (pleaseLoginPopup != null)
        {
            pleaseLoginPopup.SetActive(false);
            Debug.Log("✅ 로그인 필요 팝업 숨김");
        }
    }
    
    /// <summary>
    /// 이메일 변경 팝업을 표시
    /// </summary>
    public void ShowEmailChangePopup()
    {
        if (emailChangePopup != null)
        {
            emailChangePopup.SetActive(true);
            Debug.Log("✅ 이메일 변경 팝업 표시");
        }
        else
        {
            Debug.LogWarning("⚠️ EmailChangePopup이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 이메일 변경 팝업을 숨김
    /// </summary>
    public void HideEmailChangePopup()
    {
        if (emailChangePopup != null)
        {
            emailChangePopup.SetActive(false);
            Debug.Log("✅ 이메일 변경 팝업 숨김");
        }
    }
    
    // ===== 닉네임 변경 관련 메서드들 =====
    
    /// <summary>
    /// 닉네임 변경 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnNickNameChangeButtonClicked()
    {
        Debug.Log("🎮 닉네임 변경 버튼 클릭");
        
        // GameDataManager가 없으면 로그인되지 않은 상태로 간주
        if (GameDataManager.Instance == null)
        {
            Debug.Log("❌ GameDataManager가 없음 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
            return;
        }
        
        // 게스트 로그인 상태 확인
        if (GameDataManager.Instance.isGuestLogin)
        {
            Debug.Log("🎮 게스트 로그인 상태 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
        }
        else
        {
            Debug.Log("🎮 일반 회원 로그인 상태 - 닉네임 변경 팝업 표시");
            ShowNickNameChangePopup();
        }
    }
    
    /// <summary>
    /// 닉네임 변경 팝업 닫기 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnNickNameChangeCloseClicked()
    {
        Debug.Log("🎮 닉네임 변경 팝업 닫기 버튼 클릭");
        HideNickNameChangePopup();
    }
    
    /// <summary>
    /// 닉네임 변경 팝업을 표시
    /// </summary>
    public void ShowNickNameChangePopup()
    {
        if (nickNameChangePopup != null)
        {
            nickNameChangePopup.SetActive(true);
            Debug.Log("✅ 닉네임 변경 팝업 표시");
        }
        else
        {
            Debug.LogWarning("⚠️ NickNameChangePopup이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 닉네임 변경 팝업을 숨김
    /// </summary>
    public void HideNickNameChangePopup()
    {
        if (nickNameChangePopup != null)
        {
            nickNameChangePopup.SetActive(false);
            Debug.Log("✅ 닉네임 변경 팝업 숨김");
        }
    }
    
    // ===== 비밀번호 변경 관련 메서드들 =====
    
    /// <summary>
    /// 비밀번호 변경 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnPasswordChangeButtonClicked()
    {
        Debug.Log("🎮 비밀번호 변경 버튼 클릭");
        
        // GameDataManager가 없으면 로그인되지 않은 상태로 간주
        if (GameDataManager.Instance == null)
        {
            Debug.Log("❌ GameDataManager가 없음 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
            return;
        }
        
        // 게스트 로그인 상태 확인
        if (GameDataManager.Instance.isGuestLogin)
        {
            Debug.Log("🎮 게스트 로그인 상태 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
        }
        else
        {
            Debug.Log("🎮 일반 회원 로그인 상태 - 비밀번호 변경 팝업 표시");
            ShowPasswordChangePopup();
        }
    }
    
    /// <summary>
    /// 비밀번호 변경 팝업 닫기 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnPasswordChangeCloseClicked()
    {
        Debug.Log("🎮 비밀번호 변경 팝업 닫기 버튼 클릭");
        HidePasswordChangePopup();
    }
    
    /// <summary>
    /// 비밀번호 변경 팝업을 표시
    /// </summary>
    public void ShowPasswordChangePopup()
    {
        if (passwordChangePopup != null)
        {
            passwordChangePopup.SetActive(true);
            Debug.Log("✅ 비밀번호 변경 팝업 표시");
        }
        else
        {
            Debug.LogWarning("⚠️ PasswordChangePopup이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 비밀번호 변경 팝업을 숨김
    /// </summary>
    public void HidePasswordChangePopup()
    {
        if (passwordChangePopup != null)
        {
            passwordChangePopup.SetActive(false);
            Debug.Log("✅ 비밀번호 변경 팝업 숨김");
        }
    }
    
    // ===== 계정 삭제 관련 메서드들 =====
    
    /// <summary>
    /// 계정 삭제 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnDeleteAccountButtonClicked()
    {
        Debug.Log("🎮 계정 삭제 버튼 클릭");
        
        // GameDataManager가 없으면 로그인되지 않은 상태로 간주
        if (GameDataManager.Instance == null)
        {
            Debug.Log("❌ GameDataManager가 없음 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
            return;
        }
        
        // 게스트 로그인 상태 확인
        if (GameDataManager.Instance.isGuestLogin)
        {
            Debug.Log("🎮 게스트 로그인 상태 - 로그인 필요 팝업 표시");
            ShowPleaseLoginPopup();
        }
        else
        {
            Debug.Log("🎮 일반 회원 로그인 상태 - 계정 삭제 팝업 표시");
            ShowDeleteAccountPopup();
        }
    }
    
    /// <summary>
    /// 계정 삭제 팝업 닫기 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnDeleteAccountCloseClicked()
    {
        Debug.Log("🎮 계정 삭제 팝업 닫기 버튼 클릭");
        HideDeleteAccountPopup();
    }
    
    /// <summary>
    /// 계정 삭제 팝업을 표시
    /// </summary>
    public void ShowDeleteAccountPopup()
    {
        if (deleteAccountPopup != null)
        {
            deleteAccountPopup.SetActive(true);
            Debug.Log("✅ 계정 삭제 팝업 표시");
        }
        else
        {
            Debug.LogWarning("⚠️ DeleteAccountPopup이 할당되지 않았습니다!");
        }
    }
    
    /// <summary>
    /// 계정 삭제 팝업을 숨김
    /// </summary>
    public void HideDeleteAccountPopup()
    {
        if (deleteAccountPopup != null)
        {
            deleteAccountPopup.SetActive(false);
            Debug.Log("✅ 계정 삭제 팝업 숨김");
        }
    }
    
    /// <summary>
    /// 설정 패널의 로그아웃 버튼 클릭 이벤트 핸들러
    /// Button_Back과 동일한 동작을 수행합니다
    /// </summary>
    private void OnSettingsLogoutButtonClicked()
    {
        Debug.Log("🎮 설정 패널 로그아웃 버튼 클릭 - 로그아웃 팝업 표시");
        ShowLogoutPopup();
    }
    
    /// <summary>
    /// CharacterSelectManager의 OnConfirmSelection을 LobbyScene에 맞게 처리합니다
    /// </summary>
    public void OnCharacterSelectionConfirmed(int selectedCharacterId)
    {
        // 캐릭터 ID 유효성 검사
        if (selectedCharacterId < 1)
        {
            Debug.LogWarning($"⚠️ 잘못된 캐릭터 ID: {selectedCharacterId}");
            return;
        }

        Debug.Log($"✅ LobbyScene에서 캐릭터 {selectedCharacterId}번 선택 확정");
        
        // GameDataManager에 선택된 캐릭터 저장 (이미 CharacterSelectManager에서 처리됨)
        if (GameDataManager.Instance != null)
        {
            // 현재 값과 새 값을 로그로 출력
            Debug.Log($"🔍 현재 GameDataManager.selectedCharacterId: {GameDataManager.Instance.selectedCharacterId}");
            Debug.Log($"🔍 새로 설정할 selectedCharacterId: {selectedCharacterId}");
            
            // 중복 저장이지만 안전성을 위해 한 번 더 확인
            if (GameDataManager.Instance.selectedCharacterId != selectedCharacterId)
            {
                GameDataManager.Instance.SetSelectedCharacterId(selectedCharacterId);
                Debug.Log($"🔄 GameDataManager.selectedCharacterId 업데이트: {selectedCharacterId}");
            }
            else
            {
                Debug.Log($"✅ GameDataManager.selectedCharacterId가 이미 {selectedCharacterId}로 설정되어 있음");
            }

            // 설정 후 값 확인
            Debug.Log($"🔍 설정 후 GameDataManager.selectedCharacterId: {GameDataManager.Instance.selectedCharacterId}");
            
            // 사용자 유형에 따른 피드백 메시지
            if (GameDataManager.Instance.isGuestLogin)
            {
                SetStatusText($"캐릭터 {selectedCharacterId}번이 선택되었습니다 (게스트)");
            }
            else
            {
                SetStatusText($"캐릭터 {selectedCharacterId}번이 서버에 저장되었습니다");
            }
        }
        
        // 캐릭터 선택 패널 닫기
        HideCharacterSelectPanel();
        
        // 로비 패널로 돌아가기
        ShowLobbyPanel();
        Debug.Log("🏠 로비 패널로 돌아갔습니다");
        
        // 플레이어 정보 업데이트
        if (GameDataManager.Instance == null)
        {
            Debug.LogError("❌ GameDataManager.Instance가 null입니다! GameDataManager를 찾는 중...");
            
            // GameDataManager를 찾아서 초기화 시도
            GameDataManager gameDataManager = FindFirstObjectByType<GameDataManager>();
            if (gameDataManager != null)
            {
                Debug.Log("✅ GameDataManager를 찾았습니다.");
            }
            else
            {
                Debug.LogError("❌ GameDataManager를 씬에서 찾을 수 없습니다!");
                return;
            }
        }
        
        // playerInfoText가 null인 경우 자동으로 찾기
        if (playerInfoText == null)
        {
            Debug.LogWarning("⚠️ playerInfoText가 null입니다. 자동으로 찾는 중...");
            AutoFindPlayerInfoText();
        }
        
        if (playerInfoText != null && GameDataManager.Instance != null)
        {
            string playerInfo = GameDataManager.Instance.GetPlayerInfo();
            playerInfoText.text = playerInfo;
            Debug.Log($"🔄 플레이어 정보 UI 업데이트: {playerInfo}");
            Debug.Log($"🔍 현재 GameDataManager.selectedCharacterId: {GameDataManager.Instance.selectedCharacterId}");
        }
        else
        {
            if (playerInfoText == null)
            {
                Debug.LogError("❌ playerInfoText를 찾을 수 없습니다!");
            }
            if (GameDataManager.Instance == null)
            {
                Debug.LogError("❌ GameDataManager.Instance가 여전히 null입니다!");
            }
        }
        
        // 확정 버튼 다시 활성화 (다음 선택을 위해)
        if (characterSelectConfirmButton != null)
        {
            characterSelectConfirmButton.interactable = true;
        }
    }
    
    /// <summary>
    /// playerInfoText를 자동으로 찾아서 설정하는 메서드
    /// </summary>
    private void AutoFindPlayerInfoText()
    {
        if (playerInfoText != null)
        {
            Debug.Log("✅ playerInfoText가 이미 할당되어 있습니다.");
            return;
        }
        
        // 다양한 이름 패턴으로 playerInfoText 찾기
        string[] possibleNames = {
            "PlayerInfoText",
            "PlayerInfo",
            "Text_PlayerInfo",
            "Text_Player",
            "PlayerText",
            "InfoText"
        };
        
        foreach (string name in possibleNames)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null)
            {
                TextMeshProUGUI textComponent = obj.GetComponent<TextMeshProUGUI>();
                if (textComponent != null)
                {
                    playerInfoText = textComponent;
                    Debug.Log($"✅ playerInfoText 자동 연결 완료: {name}");
                    return;
                }
            }
        }
        
        // 이름으로 찾지 못한 경우, 모든 TextMeshProUGUI 컴포넌트 검색
        TextMeshProUGUI[] allTexts = FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None);
        foreach (TextMeshProUGUI text in allTexts)
        {
            if (text.name.ToLower().Contains("player") || 
                text.name.ToLower().Contains("info") ||
                text.name.ToLower().Contains("nickname"))
            {
                playerInfoText = text;
                Debug.Log($"✅ playerInfoText 자동 연결 완료: {text.name}");
                return;
            }
        }
        
        Debug.LogError("❌ playerInfoText를 찾을 수 없습니다. Inspector에서 수동으로 할당해주세요.");
    }
    
    /// <summary>
    /// CharacterSelectManager에서 요청받아 서버에 캐릭터 정보를 업데이트하는 메서드
    /// </summary>
    /// <param name="characterId">선택된 캐릭터 ID</param>
    /// <param name="apiUrl">API URL</param>
    public void UpdateCharacterOnServer(int characterId, string apiUrl)
    {
        Debug.Log($"🌐 LobbyUIManager에서 서버 업데이트 처리: 캐릭터 {characterId}");
        StartCoroutine(UpdateCharacterOnServerCoroutine(characterId, apiUrl));
    }
    
    /// <summary>
    /// 서버에 캐릭터 정보를 업데이트하는 코루틴
    /// </summary>
    /// <param name="characterId">선택된 캐릭터 ID</param>
    /// <param name="apiUrl">API URL</param>
    private System.Collections.IEnumerator UpdateCharacterOnServerCoroutine(int characterId, string apiUrl)
    {
        // API URL 확인
        if (string.IsNullOrEmpty(apiUrl))
        {
            Debug.LogWarning("⚠️ API URL이 설정되지 않았습니다. 서버 업데이트를 건너뜁니다.");
            yield break;
        }
        
        // 캐릭터 선택 요청 데이터
        var requestData = new { character = characterId };
        string jsonBody = Newtonsoft.Json.JsonConvert.SerializeObject(requestData);
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);

        string accessToken = AuthManager.Instance?.AccessToken;

        if (string.IsNullOrEmpty(accessToken))
        {
            Debug.LogError("❌ 액세스 토큰이 없습니다. 서버 업데이트를 건너뜁니다.");
            yield break;
        }

        Debug.Log($"🌐 서버에 캐릭터 선택 업데이트 요청: ID {characterId}");
        SetStatusText($"캐릭터 {characterId}번 정보를 서버에 저장 중...");

        using (UnityEngine.Networking.UnityWebRequest www = new UnityEngine.Networking.UnityWebRequest(apiUrl, "POST"))
        {
            www.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.SetRequestHeader("Authorization", "Bearer " + accessToken);

            yield return www.SendWebRequest();

            if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.Log("✅ 서버에 캐릭터 정보 업데이트 성공!");
                SetStatusText($"캐릭터 {characterId}번이 서버에 저장되었습니다");
                
                // GameDataManager에 변경사항 반영 (이미 되어있지만 안전장치)
                if (GameDataManager.Instance != null)
                {
                    GameDataManager.Instance.SetSelectedCharacterId(characterId);
                }
            }
            else
            {
                Debug.LogError($"❌ 서버 캐릭터 업데이트 실패: {www.error}");
                Debug.LogError($"응답 코드: {www.responseCode}");
                if (www.downloadHandler != null)
                {
                    Debug.LogError($"응답 내용: {www.downloadHandler.text}");
                }
                
                SetStatusText($"캐릭터 {characterId}번 서버 저장에 실패했습니다");
                
                // 실패해도 로컬에는 선택된 상태로 유지
                if (GameDataManager.Instance != null)
                {
                    GameDataManager.Instance.SetSelectedCharacterId(characterId);
                }
            }
        }
    }
    
    // 캐릭터 선택 관련 메서드들은 CharacterSelectManager로 위임됨
    // 기존 메서드들은 제거되었습니다.
    
    // ===== 방 목록 로딩 관련 메서드들 =====
    
    /// <summary>
    /// 방 목록 로딩을 시작합니다
    /// </summary>
    public void StartRoomListLoading()
    {
        Debug.Log("🔄 방 목록 로딩 시작");
        isWaitingForRoomList = true;
        isRoomListLoaded = false;
        currentLoadingProgress = 80f; // 기본 로딩은 80%까지 완료된 상태
        
        // 로딩 UI 업데이트
        UpdateLoadingUI("방 목록을 불러오는 중...", currentLoadingProgress);
        
        // GameLauncher에서 방 목록 로딩을 요청
        if (gameLauncher != null)
        {
            // GameLauncher가 이미 Photon에 연결되어 있다면 방 목록 요청
            StartCoroutine(WaitForRoomListLoading());
        }
        else
        {
            Debug.LogError("❌ GameLauncher를 찾을 수 없어 방 목록을 로딩할 수 없습니다!");
            OnRoomListLoadingFailed("GameLauncher를 찾을 수 없습니다");
        }
    }
    
    /// <summary>
    /// 방 목록 로딩을 기다리는 코루틴
    /// </summary>
    private System.Collections.IEnumerator WaitForRoomListLoading()
    {
        float timeoutTime = 10f; // 10초 타임아웃
        float startTime = Time.time;
        
        // 80%에서 95%까지 천천히 증가
        while (isWaitingForRoomList && !isRoomListLoaded)
        {
            float elapsedTime = Time.time - startTime;
            
            // 타임아웃 체크
            if (elapsedTime > timeoutTime)
            {
                Debug.LogWarning("⚠️ 방 목록 로딩 타임아웃 - 기본 로비로 진입합니다");
                OnRoomListLoadingComplete();
                yield break;
            }
            
            // 진행률을 80%에서 95%까지 천천히 증가
            float progress = 80f + (elapsedTime / timeoutTime) * 15f;
            progress = Mathf.Min(progress, 95f);
            
            UpdateLoadingUI("방 목록을 불러오는 중...", progress);
            
            yield return new WaitForSeconds(0.1f);
        }
        
        // 로딩 완료 처리
        if (isRoomListLoaded)
        {
            OnRoomListLoadingComplete();
        }
    }
    
    /// <summary>
    /// 방 목록 로딩이 완료되었을 때 호출
    /// </summary>
    public void OnRoomListLoadingComplete()
    {
        Debug.Log("✅ 방 목록 로딩 완료");
        isWaitingForRoomList = false;
        isRoomListLoaded = true;
        
        // 로딩 완료 - 100%
        UpdateLoadingUI("로비 진입 중...", 100f);
        
        // 잠시 후 로비 패널 표시
        StartCoroutine(ShowLobbyAfterDelay(0.5f));
    }
    
    /// <summary>
    /// 방 목록 로딩이 실패했을 때 호출
    /// </summary>
    public void OnRoomListLoadingFailed(string reason)
    {
        Debug.LogError($"❌ 방 목록 로딩 실패: {reason}");
        isWaitingForRoomList = false;
        isRoomListLoaded = false;
        
        // 실패해도 로비로 진입
        UpdateLoadingUI("로비 진입 중...", 100f);
        StartCoroutine(ShowLobbyAfterDelay(1f));
    }
    
    /// <summary>
    /// 지연 후 로비 패널을 표시하는 코루틴
    /// </summary>
    private System.Collections.IEnumerator ShowLobbyAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowLobbyPanelDirectly();
        
        // 완료 콜백 호출
        onRoomListLoadComplete?.Invoke();
    }
    
    /// <summary>
    /// 로딩 UI를 업데이트합니다
    /// </summary>
    private void UpdateLoadingUI(string message, float progress)
    {
        progress = Mathf.Clamp01(progress / 100f);
        
        if (loadingSlider != null)
        {
            loadingSlider.value = progress;
        }
        
        if (loadingText != null)
        {
            loadingText.text = $"{message} {Mathf.RoundToInt(progress * 100)}%";
        }
        
        Debug.Log($"🔄 로딩 UI 업데이트: {message} ({Mathf.RoundToInt(progress * 100)}%)");
    }
    
    /// <summary>
    /// TitleManager에서 호출할 수 있는 로딩 패널 설정 메서드
    /// </summary>
    public void SetupLoadingUI(GameObject loadingPanelRef, UnityEngine.UI.Slider sliderRef, TextMeshProUGUI textRef)
    {
        loadingPanel = loadingPanelRef;
        loadingSlider = sliderRef;
        loadingText = textRef;
        
        Debug.Log("✅ LobbyUIManager에 로딩 UI 참조가 설정되었습니다");
    }
    
    /// <summary>
    /// 로딩 완료 콜백을 설정합니다
    /// </summary>
    public void SetRoomListLoadCompleteCallback(System.Action callback)
    {
        onRoomListLoadComplete = callback;
    }
    
    // ===== 방 목록 관련 메서드들 =====
    
    /// <summary>
    /// 방 목록을 업데이트합니다
    /// </summary>
    /// <param name="sessionList">Photon에서 받아온 세션 목록</param>
    public void UpdateRoomList(List<SessionInfo> sessionList)
    {
        Debug.Log($"🏠 [LobbyUIManager] 방 목록 업데이트 호출됨: {sessionList?.Count ?? 0}개의 방");
        
        // 방 목록 로딩이 진행 중이었다면 완료 처리
        if (isWaitingForRoomList && !isRoomListLoaded)
        {
            Debug.Log("✅ 방 목록 로딩 완료 - 로비 진입 준비");
            isRoomListLoaded = true;
            OnRoomListLoadingComplete();
        }
        
        // roomListContent 자동 찾기 (강화된 버전)
        if (roomListContent == null)
        {
            Debug.Log("🔍 [LobbyUIManager] roomListContent가 null이므로 자동 탐지 시도");
            TryFindRoomListContent();
            
            // 여전히 null이면 에러 처리
            if (roomListContent == null)
            {
                Debug.LogError("❌ [LobbyUIManager] roomListContent를 찾을 수 없습니다! 방 목록을 표시할 수 없습니다.");
                SetStatusText("방 목록 UI를 찾을 수 없습니다.");
                return;
            }
        }
        else
        {
            Debug.Log($"✅ [LobbyUIManager] roomListContent 확인됨: {roomListContent.name}");
        }
        
        // ScrollRect 활성화 확인 (강화된 버전)
        EnsureScrollRectActive();
        
        // Lobby 패널이 활성화되어 있는지 확인
        if (lobbyPanel != null && !lobbyPanel.activeInHierarchy)
        {
            Debug.Log("🔧 [LobbyUIManager] Lobby 패널이 비활성화되어 있어 활성화합니다.");
            lobbyPanel.SetActive(true);
        }
        
        // 기존 방 목록 아이템들 제거
        ClearRoomList();
        
        if (sessionList == null || sessionList.Count == 0)
        {
            Debug.Log("📋 현재 로비에 활성화된 방이 없습니다.");
            // 로딩 중이 아닐 때만 상태 텍스트 업데이트
            if (!isWaitingForRoomList)
            {
                SetStatusText("로비에 활성화된 방이 없습니다.");
            }
            return;
        }
        
        // 새로운 방 목록 아이템들 생성
        Debug.Log($"🔧 [LobbyUIManager] {sessionList.Count}개의 방 아이템 생성 시작");
        for (int i = 0; i < sessionList.Count; i++)
        {
            var session = sessionList[i];
            Debug.Log($"🏠 [LobbyUIManager] 방 {i+1} 생성 중: {session.Name} ({session.PlayerCount}/{session.MaxPlayers})");
            CreateRoomListItem(session);
        }
        
        // UI 강제 새로고침
        StartCoroutine(ForceUIRefresh());
        
        // 로딩 중이 아닐 때만 상태 텍스트 업데이트
        if (!isWaitingForRoomList)
        {
            SetStatusText($"로비에 {sessionList.Count}개의 방이 있습니다.");
        }
        
        Debug.Log($"✅ [LobbyUIManager] 방 목록 업데이트 완료: {sessionList.Count}개 방 표시됨");
    }
    
    /// <summary>
    /// 기존 방 목록을 모두 제거합니다
    /// </summary>
    private void ClearRoomList()
    {
        // 기존 아이템들 삭제
        foreach (var item in currentRoomItems)
        {
            if (item != null && item.gameObject != null)
            {
                DestroyImmediate(item.gameObject);
            }
        }
        currentRoomItems.Clear();
        
        // Content의 모든 자식들도 제거 (안전장치)
        if (roomListContent != null)
        {
            for (int i = roomListContent.childCount - 1; i >= 0; i--)
            {
                var child = roomListContent.GetChild(i);
                if (child != null)
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }
    }
    
    /// <summary>
    /// 새로운 방 목록 아이템을 생성합니다
    /// </summary>
    /// <param name="session">방 세션 정보</param>
    private void CreateRoomListItem(SessionInfo session)
    {
        Debug.Log($"🔧 [CreateRoomListItem] 방 아이템 생성 시작: {session.Name}");
        
        if (roomListContent == null)
        {
            Debug.LogError("❌ [CreateRoomListItem] roomListContent가 설정되지 않았습니다!");
            return;
        }
        
        Debug.Log($"📍 [CreateRoomListItem] roomListContent: {roomListContent.name}, 자식 수: {roomListContent.childCount}");
        
        GameObject itemObj = null;
        
        // 프리팹이 설정되어 있으면 프리팹 사용
        if (roomListItemPrefab != null)
        {
            Debug.Log($"✅ [CreateRoomListItem] 프리팹 사용: {roomListItemPrefab.name}");
            itemObj = Instantiate(roomListItemPrefab, roomListContent);
        }
        else
        {
            // 프리팹이 없으면 기존 List 오브젝트를 템플릿으로 사용
            Debug.Log("🔧 [CreateRoomListItem] roomListItemPrefab이 설정되지 않아 기존 List 오브젝트를 템플릿으로 사용합니다.");
            
            // Content의 모든 자식에서 List 오브젝트 찾기
            if (roomListContent.childCount > 0)
            {
                GameObject templateObj = null;
                
                // 모든 자식을 검사해서 List 오브젝트 찾기
                for (int i = 0; i < roomListContent.childCount; i++)
                {
                    GameObject child = roomListContent.GetChild(i).gameObject;
                    Debug.Log($"🔍 [CreateRoomListItem] 자식 {i} 검사: {child.name}");
                    
                    if (child.name.Contains("List") || child.name.Contains("list"))
                    {
                        templateObj = child;
                        Debug.Log($"✅ [CreateRoomListItem] List 오브젝트 발견: {child.name}");
                        break;
                    }
                }
                
                // List 오브젝트를 찾았으면 복사
                if (templateObj != null)
                {
                    itemObj = Instantiate(templateObj, roomListContent);
                    Debug.Log($"✅ [CreateRoomListItem] 템플릿 오브젝트 '{templateObj.name}'을 복사하여 생성했습니다.");
                }
                else
                {
                    Debug.LogWarning($"⚠️ [CreateRoomListItem] Content의 {roomListContent.childCount}개 자식 중에 List 오브젝트를 찾지 못했습니다.");
                    
                    // 만약 List 오브젝트가 없다면 첫 번째 자식을 사용
                    if (roomListContent.childCount > 0)
                    {
                        templateObj = roomListContent.GetChild(0).gameObject;
                        itemObj = Instantiate(templateObj, roomListContent);
                        Debug.Log($"🔧 [CreateRoomListItem] 대신 첫 번째 자식 '{templateObj.name}'을 템플릿으로 사용했습니다.");
                    }
                }
            }
            else
            {
                Debug.LogWarning("⚠️ [CreateRoomListItem] roomListContent에 자식 오브젝트가 없습니다.");
                
                // 비상 계획: 간단한 Text UI 생성
                CreateSimpleTextItem(session);
                return;
            }
            
            // 템플릿 오브젝트도 없으면 에러
            if (itemObj == null)
            {
                Debug.LogError("❌ [CreateRoomListItem] roomListItemPrefab이 설정되지 않았고, 템플릿으로 사용할 List 오브젝트도 찾을 수 없습니다!");
                return;
            }
        }
        
        if (itemObj != null)
        {
            Debug.Log($"✅ [CreateRoomListItem] 아이템 오브젝트 생성 성공: {itemObj.name}");
        }
        
        // RoomListItem 컴포넌트 가져오기 또는 추가
        RoomListItem roomItem = itemObj.GetComponent<RoomListItem>();
        if (roomItem == null)
        {
            roomItem = itemObj.AddComponent<RoomListItem>();
        }
        
        // UI 요소들 자동으로 찾기
        SetupRoomItemComponents(roomItem, itemObj);
        
        // 방 정보 설정
        roomItem.SetupRoomInfo(session, OnJoinRoomRequested);
        
        // 리스트에 추가
        currentRoomItems.Add(roomItem);
        
        Debug.Log($"✅ 방 목록 아이템 생성: {session.Name} ({session.PlayerCount}/{session.MaxPlayers})");
    }
    
    /// <summary>
    /// RoomListItem의 UI 컴포넌트들을 자동으로 설정합니다
    /// </summary>
    /// <param name="roomItem">설정할 RoomListItem</param>
    /// <param name="itemObj">아이템 게임오브젝트</param>
    private void SetupRoomItemComponents(RoomListItem roomItem, GameObject itemObj)
    {
        // Text_Name 찾기
        Transform textNameTransform = itemObj.transform.Find("Text_Name");
        if (textNameTransform != null)
        {
            roomItem.roomNameText = textNameTransform.GetComponent<TextMeshProUGUI>();
        }
        
        // Text_Score 찾기 (플레이어 수 표시용)
        Transform textScoreTransform = itemObj.transform.Find("Text_Score");
        if (textScoreTransform != null)
        {
            roomItem.playerCountText = textScoreTransform.GetComponent<TextMeshProUGUI>();
        }
        
        // Bg 버튼 찾기 (클릭 가능한 배경)
        Transform bgTransform = itemObj.transform.Find("Bg");
        if (bgTransform != null)
        {
            Button bgButton = bgTransform.GetComponent<Button>();
            if (bgButton == null)
            {
                bgButton = bgTransform.gameObject.AddComponent<Button>();
            }
            
            // 버튼 색상 설정 (RoomListItem에서 애니메이션으로 처리)
            var colors = bgButton.colors;
            colors.normalColor = new Color(1, 1, 1, 0); // 투명한 색상
            colors.highlightedColor = new Color(1, 1, 1, 0); // 애니메이션으로 처리
            colors.pressedColor = new Color(1, 1, 1, 0); // 애니메이션으로 처리
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.3f); // 비활성화 시 반투명 회색
            colors.colorMultiplier = 1;
            colors.fadeDuration = 0.1f;
            bgButton.colors = colors;
            
            // Image 컴포넌트 초기 색상 설정
            Image buttonImage = bgButton.GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.color = new Color(1, 1, 1, 0); // 투명으로 시작
            }
            
            Debug.Log($"🎨 [LobbyUIManager] 버튼 애니메이션 설정 완료: {itemObj.name}");
            
            roomItem.joinButton = bgButton;
        }
        else
        {
            // Bg가 없으면 아이템 자체에 버튼 추가
            Button itemButton = itemObj.GetComponent<Button>();
            if (itemButton == null)
            {
                itemButton = itemObj.AddComponent<Button>();
            }
            roomItem.joinButton = itemButton;
        }
    }
    
    /// <summary>
    /// 방 참여 요청이 들어왔을 때 호출되는 콜백
    /// </summary>
    /// <param name="session">참여할 방의 세션 정보</param>
    private void OnJoinRoomRequested(SessionInfo session)
    {
        Debug.Log($"🎮 방 참여 요청: {session.Name}");
        
        // GameLauncher를 통해 방 참여 시도
        if (gameLauncher != null)
        {
            gameLauncher.JoinSpecificRoom(session);
        }
        else
        {
            Debug.LogError("❌ GameLauncher를 찾을 수 없습니다!");
        }
    }
    
    /// <summary>
    /// 외부에서 방 목록을 업데이트하기 위한 공개 메서드
    /// GameLauncher에서 OnSessionListUpdated 콜백에서 호출할 예정
    /// </summary>
    /// <param name="sessionList">세션 목록</param>
    public void OnSessionListUpdated(List<SessionInfo> sessionList)
    {
        Debug.Log($"🏠 [OnSessionListUpdated] 호출됨 - {sessionList?.Count ?? 0}개의 세션");
        UpdateRoomList(sessionList);
    }
    
    /// <summary>
    /// 강제로 ScrollRect를 활성화하는 공개 메서드 (인스펙터에서 호출 가능)
    /// </summary>
    public void ForceActivateScrollRect()
    {
        Debug.Log("🔧 [ForceActivateScrollRect] 강제 ScrollRect 활성화 호출");
        
        if (roomListContent == null)
        {
            TryFindRoomListContent();
        }
        
        EnsureScrollRectActive();
        
        // Lobby 패널도 활성화
        if (lobbyPanel != null && !lobbyPanel.activeInHierarchy)
        {
            Debug.Log("🔧 [ForceActivateScrollRect] Lobby 패널 활성화");
            lobbyPanel.SetActive(true);
        }
    }
    
    /// <summary>
    /// 테스트용: 더미 방 목록을 생성해서 UI를 테스트
    /// </summary>
    [System.Obsolete("테스트용 메서드입니다.")]
    public void TestCreateDummyRooms()
    {
        Debug.Log("🧪 [TestCreateDummyRooms] 더미 방 목록 생성 테스트");
        
        // 더미 SessionInfo 리스트 생성 (실제로는 SessionInfo를 생성할 수 없으므로 빈 리스트로 테스트)
        var dummyList = new List<SessionInfo>();
        
        // 대신 직접 UI 오브젝트를 생성해서 테스트
        if (roomListContent == null)
        {
            TryFindRoomListContent();
        }
        
        if (roomListContent != null)
        {
            Debug.Log($"✅ [TestCreateDummyRooms] roomListContent 찾음: {roomListContent.name}");
            Debug.Log($"📍 [TestCreateDummyRooms] 현재 자식 수: {roomListContent.childCount}");
            
            // 기존 자식들 나열
            for (int i = 0; i < roomListContent.childCount; i++)
            {
                var child = roomListContent.GetChild(i);
                Debug.Log($"  자식 {i}: {child.name}");
            }
        }
        else
        {
            Debug.LogError("❌ [TestCreateDummyRooms] roomListContent를 찾을 수 없습니다!");
        }
    }
    
    /// <summary>
    /// roomListContent를 자동으로 찾는 메서드
    /// </summary>
    private void TryFindRoomListContent()
    {
        Debug.Log("🔍 roomListContent를 자동으로 찾는 중...");
        
        // Lobby 패널 찾기
        if (lobbyPanel != null)
        {
            // Lobby 패널에서 ScrollRect 찾기 (비활성화된 것도 포함)
            ScrollRect scrollRect = lobbyPanel.GetComponentInChildren<ScrollRect>(true);
            if (scrollRect != null)
            {
                // ScrollRect가 비활성화되어 있으면 활성화
                if (!scrollRect.gameObject.activeInHierarchy)
                {
                    Debug.Log($"⚠️ ScrollRect '{scrollRect.name}'이 비활성화되어 있어 활성화합니다.");
                    scrollRect.gameObject.SetActive(true);
                }
                
                // ScrollRect 컴포넌트가 비활성화되어 있으면 활성화
                if (!scrollRect.enabled)
                {
                    Debug.Log($"⚠️ ScrollRect 컴포넌트가 비활성화되어 있어 활성화합니다.");
                    scrollRect.enabled = true;
                }
                
                // ScrollRect의 content 가져오기
                roomListContent = scrollRect.content;
                Debug.Log($"✅ roomListContent 자동 탐지 성공: {roomListContent.name}");
                return;
            }
        }
        
        // lobbyPanel이 없으면 전체에서 찾기
        ScrollRect[] allScrollRects = FindObjectsByType<ScrollRect>(FindObjectsSortMode.None);
        foreach (var scrollRect in allScrollRects)
        {
            // Lobby 관련 오브젝트에서 ScrollRect 찾기
            if (scrollRect.transform.IsChildOf(transform.root) && 
                (scrollRect.name.Contains("ScrollRect") || scrollRect.transform.parent.name.Contains("Lobby")))
            {
                roomListContent = scrollRect.content;
                Debug.Log($"✅ roomListContent 자동 탐지 성공 (전체 검색): {roomListContent.name}");
                return;
            }
        }
        
        Debug.LogWarning("⚠️ roomListContent를 자동으로 찾지 못했습니다. Inspector에서 수동으로 설정해주세요.");
    }
    
    /// <summary>
    /// 비상 계획: 간단한 텍스트 UI 아이템 생성
    /// </summary>
    /// <param name="session">방 세션 정보</param>
    private void CreateSimpleTextItem(SessionInfo session)
    {
        Debug.Log($"🆘 [CreateSimpleTextItem] 비상 계획으로 간단한 텍스트 UI 생성: {session.Name}");
        
        // GameObject 생성
        GameObject itemObj = new GameObject($"Room_{session.Name}");
        itemObj.transform.SetParent(roomListContent, false);
        
        // RectTransform 추가
        RectTransform rectTransform = itemObj.AddComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(800, 60);
        
        // Text 컴포넌트 추가
        TMPro.TextMeshProUGUI textComponent = itemObj.AddComponent<TMPro.TextMeshProUGUI>();
        textComponent.text = $"🏠 {session.Name} ({session.PlayerCount}/{session.MaxPlayers})";
        textComponent.fontSize = 24;
        textComponent.color = UnityEngine.Color.white;
        textComponent.alignment = TMPro.TextAlignmentOptions.Center;
        
        // Button 컴포넌트 추가
        Button buttonComponent = itemObj.AddComponent<Button>();
        
        // Image 컴포넌트 추가 (Button에 필요)
        UnityEngine.UI.Image imageComponent = itemObj.AddComponent<UnityEngine.UI.Image>();
        imageComponent.color = new UnityEngine.Color(0.2f, 0.2f, 0.2f, 0.8f);
        
        // RoomListItem 컴포넌트 추가
        RoomListItem roomItem = itemObj.AddComponent<RoomListItem>();
        roomItem.roomNameText = textComponent;
        roomItem.playerCountText = textComponent; // 같은 텍스트 사용
        roomItem.joinButton = buttonComponent;
        
        // 방 정보 설정
        roomItem.SetupRoomInfo(session, OnJoinRoomRequested);
        
        // 리스트에 추가
        currentRoomItems.Add(roomItem);
        
        Debug.Log($"✅ [CreateSimpleTextItem] 간단한 텍스트 UI 생성 완료: {session.Name}");
    }
    
    /// <summary>
    /// ScrollRect가 활성화되어 있는지 확인하고 활성화
    /// </summary>
    private void EnsureScrollRectActive()
    {
        if (roomListContent == null) return;
        
        // Content의 부모들을 거슬러 올라가면서 ScrollRect 찾기
        Transform current = roomListContent.transform;
        while (current != null)
        {
            ScrollRect scrollRect = current.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                // GameObject가 비활성화되어 있으면 활성화
                if (!scrollRect.gameObject.activeInHierarchy)
                {
                    Debug.Log($"🔧 [EnsureScrollRectActive] ScrollRect GameObject '{scrollRect.name}' 활성화");
                    scrollRect.gameObject.SetActive(true);
                }
                
                // ScrollRect 컴포넌트가 비활성화되어 있으면 활성화
                if (!scrollRect.enabled)
                {
                    Debug.Log($"🔧 [EnsureScrollRectActive] ScrollRect 컴포넌트 활성화");
                    scrollRect.enabled = true;
                }
                
                // Viewport도 확인
                if (scrollRect.viewport != null && !scrollRect.viewport.gameObject.activeInHierarchy)
                {
                    Debug.Log($"🔧 [EnsureScrollRectActive] Viewport '{scrollRect.viewport.name}' 활성화");
                    scrollRect.viewport.gameObject.SetActive(true);
                }
                
                // Content도 확인
                if (scrollRect.content != null && !scrollRect.content.gameObject.activeInHierarchy)
                {
                    Debug.Log($"🔧 [EnsureScrollRectActive] Content '{scrollRect.content.name}' 활성화");
                    scrollRect.content.gameObject.SetActive(true);
                }
                
                Debug.Log($"✅ [EnsureScrollRectActive] ScrollRect 활성화 확인 완료");
                return;
            }
            current = current.parent;
        }
        
        Debug.LogWarning("⚠️ [EnsureScrollRectActive] ScrollRect를 찾을 수 없습니다.");
    }
    
    /// <summary>
    /// UI 강제 새로고침을 위한 코루틴
    /// </summary>
    private System.Collections.IEnumerator ForceUIRefresh()
    {
        Debug.Log("🔄 [ForceUIRefresh] UI 강제 새로고침 시작");
        
        // 잠시 대기
        yield return new WaitForEndOfFrame();
        
        // Canvas 강제 새로고침
        Canvas.ForceUpdateCanvases();
        
        // Layout 강제 새로고침
        if (roomListContent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(roomListContent.GetComponent<RectTransform>());
        }
        
        // ScrollRect 강제 새로고침
        if (roomListContent != null)
        {
            Transform current = roomListContent.transform;
            while (current != null)
            {
                ScrollRect scrollRect = current.GetComponent<ScrollRect>();
                if (scrollRect != null)
                {
                    scrollRect.verticalNormalizedPosition = 1f; // 맨 위로 스크롤
                    break;
                }
                current = current.parent;
            }
        }
        
        Debug.Log("✅ [ForceUIRefresh] UI 강제 새로고침 완료");
    }
    
    /// <summary>
    /// 캐시된 방 목록을 확인하고 즉시 표시하는 코루틴
    /// </summary>
    private System.Collections.IEnumerator CheckAndDisplayCachedRoomList()
    {
        Debug.Log("🔍 [CheckAndDisplayCachedRoomList] 캐시된 방 목록 확인 시작");
        
        // UI가 완전히 초기화될 때까지 잠시 대기
        yield return new WaitForSeconds(0.2f);
        
        // GameDataManager에서 캐시된 방 목록 확인
        if (GameDataManager.Instance != null && GameDataManager.Instance.IsRoomListLoaded())
        {
            List<SessionInfo> cachedRooms = GameDataManager.Instance.GetCachedRoomList();
            Debug.Log($"✅ [CheckAndDisplayCachedRoomList] 캐시된 방 목록 발견: {cachedRooms.Count}개");
            
            if (cachedRooms.Count > 0)
            {
                // 캐시된 방 목록을 즉시 UI에 표시
                Debug.Log("🚀 [CheckAndDisplayCachedRoomList] 캐시된 방 목록을 즉시 표시합니다");
                UpdateRoomList(cachedRooms);
                
                // UI 강제 새로고침
                yield return StartCoroutine(ForceUIRefresh());
                
                Debug.Log("✅ [CheckAndDisplayCachedRoomList] 캐시된 방 목록 표시 완료");
            }
            else
            {
                Debug.Log("📋 [CheckAndDisplayCachedRoomList] 캐시된 방 목록이 비어있습니다");
            }
        }
        else
        {
            Debug.Log("❌ [CheckAndDisplayCachedRoomList] 캐시된 방 목록이 없습니다");
        }
        
        // GameLauncher에서도 캐시된 방 목록 확인
        if (gameLauncher != null)
        {
            var existingRooms = gameLauncher.GetExistingRoomNames();
            if (existingRooms.Count > 0)
            {
                Debug.Log($"🔍 [CheckAndDisplayCachedRoomList] GameLauncher에서 {existingRooms.Count}개의 방 발견");
                // GameLauncher의 캐시된 세션 목록을 가져와서 표시
                // 이는 내부적으로 처리되므로 별도 작업 불필요
            }
        }
    }
    
}