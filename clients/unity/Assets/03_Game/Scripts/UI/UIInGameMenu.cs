// Scripts/UI/UIInGameMenu.cs
using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;

/// <summary>
/// 인게임 ESC 메뉴 관리 (일시정지, 설정, 연결 해제 등)
/// </summary>
public class UIInGameMenu : MonoBehaviour
{
    public static UIInGameMenu Instance { get; private set; }

    [Header("Menu Panels")]
    public GameObject menuPanel;
    public GameObject settingsPanel;

    [Header("Buttons")]
    public Button resumeButton;
    public Button settingsButton;
    public Button disconnectButton;
    public Button backToMenuButton;

    [Header("Settings")]
    public Button settingsBackButton;

    private bool isMenuOpen = false;
    private Starter.UIGameMenu gameMenuReference;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // UIGameMenu 참조 찾기
        gameMenuReference = FindFirstObjectByType<Starter.UIGameMenu>();

        SetupButtons();
        HideMenu();
    }

    private void SetupButtons()
    {
        if (resumeButton != null)
            resumeButton.onClick.AddListener(OnResumeButtonClicked);

        if (settingsButton != null)
            settingsButton.onClick.AddListener(ShowSettings);

        if (disconnectButton != null)
            disconnectButton.onClick.AddListener(DisconnectGame);

        if (backToMenuButton != null)
            backToMenuButton.onClick.AddListener(BackToMainMenu);

        if (settingsBackButton != null)
            settingsBackButton.onClick.AddListener(HideSettings);
    }

    private void Update()
    {
        // ESC 키 처리는 InputManager에서 담당
    }

    /// <summary>
    /// 메뉴 토글
    /// </summary>
    public void ToggleMenu()
    {
        if (isMenuOpen)
        {
            HideMenu();
        }
        else
        {
            ShowMenu();
        }
    }

    /// <summary>
    /// 메뉴 표시
    /// </summary>
    public void ShowMenu()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(true);
            isMenuOpen = true;

            // 커서 표시 및 잠금 해제 (InputManager에서 제어)
            // Cursor.lockState = CursorLockMode.None;
            // Cursor.visible = true;

            // 게임 일시정지 제거 - 캐릭터 모션 유지

            // 이벤트 알림
            GameEvents.MenuOpened();
            GameEvents.GamePaused();
        }
    }

    /// <summary>
    /// 메뉴 숨기기
    /// </summary>
    public void HideMenu()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
            isMenuOpen = false;

            // 설정 패널도 함께 숨기기
            if (settingsPanel != null)
                settingsPanel.SetActive(false);

            // 커서 숨기기 및 잠금 (InputManager에서 제어)
            // Cursor.lockState = CursorLockMode.Locked;
            // Cursor.visible = false;

            // 게임 재개 - Time.timeScale 설정 제거

            // 이벤트 알림
            GameEvents.MenuClosed();
            GameEvents.GameResumed();
        }
    }

    /// <summary>
    /// 메뉴가 현재 열려있는지 확인
    /// </summary>
    /// <returns>메뉴 열림 상태</returns>
    public bool IsMenuOpen()
    {
        return isMenuOpen;
    }

    /// <summary>
    /// 게임 재개
    /// </summary>
    public void ResumeGame()
    {
        HideMenu();
    }

    /// <summary>
    /// 설정 메뉴 표시
    /// </summary>
    public void ShowSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
            GameEvents.SettingsOpened();
        }
    }

    /// <summary>
    /// 설정 메뉴 숨기기
    /// </summary>
    public void HideSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
            GameEvents.SettingsClosed();
        }
    }

    /// <summary>
    /// 게임 연결 해제
    /// </summary>
    public async void DisconnectGame()
    {
        if (gameMenuReference != null)
        {
            await gameMenuReference.Disconnect();
        }
        else
        {
            Debug.LogWarning("UIGameMenu 참조를 찾을 수 없습니다.");
        }
    }

    /// <summary>
    /// 메인 메뉴로 돌아가기
    /// </summary>
    public void BackToMainMenu()
    {
        if (gameMenuReference != null)
        {
            gameMenuReference.BackToMenu();
        }
        else
        {
            Debug.LogWarning("UIGameMenu 참조를 찾을 수 없습니다.");
        }
    }

    private void OnDestroy()
    {
        // OnDestroy에서는 Time.timeScale 설정 제거
    }

    /// <summary>
    /// '게임으로 돌아가기' 버튼 클릭 시 호출될 함수
    /// </summary>
    public void OnResumeButtonClicked()
    {
        // 지휘관인 InputManager에게 ESC 키를 누른 것과 똑같은 행동을 하도록 요청합니다.
        if (Starter.InputManager.Instance != null)
        {
            Starter.InputManager.Instance.HandleEscapeKey();
        }
    }
}