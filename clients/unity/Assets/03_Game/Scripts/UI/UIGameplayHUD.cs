// Scripts/UI/UIGameplayHUD.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 게임플레이 중 HUD 요소들 관리 (HP, 마나, 캐스팅바, 결과 텍스트)
/// </summary>
public class UIGameplayHUD : MonoBehaviour
{
    public static UIGameplayHUD Instance { get; private set; }

    [Header("Player Stats")]
    public Slider myHpSlider;
    public Slider myManaSlider;
    public Slider opponentHpSlider;
    public Slider castingBarSlider;
    public TextMeshProUGUI resultText;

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

    private void OnEnable()
    {
        // 이벤트 등록
        GameEvents.OnPlayerHpChanged += UpdateMyHp;
        GameEvents.OnPlayerManaChanged += UpdateMyMana;
        GameEvents.OnOpponentHpChanged += UpdateOpponentHp;
        GameEvents.OnCastingProgressChanged += UpdateCastingBar;
        GameEvents.OnGameResult += ShowResult;
        GameEvents.OnGameStarted += HideResult;
    }

    private void OnDisable()
    {
        // 이벤트 해제
        GameEvents.OnPlayerHpChanged -= UpdateMyHp;
        GameEvents.OnPlayerManaChanged -= UpdateMyMana;
        GameEvents.OnOpponentHpChanged -= UpdateOpponentHp;
        GameEvents.OnCastingProgressChanged -= UpdateCastingBar;
        GameEvents.OnGameResult -= ShowResult;
        GameEvents.OnGameStarted -= HideResult;
    }

    /// <summary>
    /// 플레이어 HP 업데이트
    /// </summary>
    public void UpdateMyHp(float currentHp, float maxHp)
    {
        if (myHpSlider != null)
        {
            myHpSlider.value = currentHp / maxHp;
        }
    }

    /// <summary>
    /// 플레이어 마나 업데이트
    /// </summary>
    public void UpdateMyMana(float currentMana, float maxMana)
    {
        if (myManaSlider != null)
        {
            myManaSlider.value = currentMana / maxMana;
        }
    }

    /// <summary>
    /// 상대방 HP 업데이트
    /// </summary>
    public void UpdateOpponentHp(float currentHp, float maxHp)
    {
        if (opponentHpSlider != null)
        {
            opponentHpSlider.value = currentHp / maxHp;
        }
    }

    /// <summary>
    /// 캐스팅바 업데이트
    /// </summary>
    public void UpdateCastingBar(float progress)
    {
        if (castingBarSlider != null)
        {
            castingBarSlider.value = progress;
            castingBarSlider.gameObject.SetActive(progress > 0 && progress < 1);
        }
    }

    /// <summary>
    /// 게임 결과 텍스트 표시
    /// </summary>
    public void ShowResult(string result)
    {
        if (resultText != null)
        {
            resultText.text = result;
            resultText.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// 결과 텍스트 숨기기
    /// </summary>
    public void HideResult()
    {
        if (resultText != null)
        {
            resultText.gameObject.SetActive(false);
        }
    }
}