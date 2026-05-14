// Scripts/UI/UIGameManager.cs
using UnityEngine;

/// <summary>
/// UI 시스템 총괄 관리자 - 게임플레이 HUD와 인게임 메뉴를 통합 관리
/// </summary>
public class UIGameManager : MonoBehaviour
{
    public static UIGameManager Instance { get; private set; }

    [Header("UI Component References")]
    public UIGameplayHUD gameplayHUD;
    public UIInGameMenu inGameMenu;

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
        // UI 컴포넌트 자동 찾기 (할당되지 않은 경우)
        if (gameplayHUD == null)
            gameplayHUD = FindFirstObjectByType<UIGameplayHUD>();

        if (inGameMenu == null)
            inGameMenu = FindFirstObjectByType<UIInGameMenu>();

        ValidateComponents();
    }

    private void ValidateComponents()
    {
        if (gameplayHUD == null)
            Debug.LogWarning("UIGameplayHUD가 할당되지 않았습니다.");

        if (inGameMenu == null)
            Debug.LogWarning("UIInGameMenu가 할당되지 않았습니다.");
    }

    /// <summary>
    /// 게임플레이 HUD 접근
    /// </summary>
    public UIGameplayHUD GetGameplayHUD()
    {
        return gameplayHUD;
    }

    /// <summary>
    /// 인게임 메뉴 접근
    /// </summary>
    public UIInGameMenu GetInGameMenu()
    {
        return inGameMenu;
    }
}

