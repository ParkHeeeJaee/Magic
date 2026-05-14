// Scripts/UI/UIManager.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections; // Coroutine을 사용하기 위해 필요합니다.

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Player HUD Elements")]
    public Image myHpOrb; // Slider -> Image로 변경
    public Image myManaOrb; // Slider -> Image로 변경
    public Slider opponentHpSlider;
    public Slider castingBarSlider;

    [Header("📜 Result Panels")]
    public GameObject victoryPanel;
    public GameObject defeatPanel;
    public VictoryResultText victoryResultText;
    public DefeatResultText defeatResultText;

    [Header("연출 설정")]
    [Tooltip("결과 패널이 나타나기까지의 대기 시간(초)입니다.")]
    public float resultPanelDelay = 2.0f;

    [Header("UI 애니메이션")]
    [Tooltip("HP/마나 오브가 변경될 때 애니메이션 속도입니다.")]
    public float orbAnimationSpeed = 5f;

    // 애니메이션 코루틴을 관리하기 위한 변수
    private Coroutine hpOrbAnimationCoroutine;
    private Coroutine manaOrbAnimationCoroutine;

    [Header("HP 경고 효과")]
    [Tooltip("HP가 이 비율 이하로 떨어지면 경고 효과가 나타납니다.")]
    [Range(0, 1)]
    public float lowHpThreshold = 0.3f;

    [Tooltip("HP 경고 시 깜빡일 색상입니다.")]
    public Color lowHpWarningColor = Color.red;

    [Tooltip("깜빡이는 속도입니다.")]
    public float blinkingSpeed = 0.5f;

    private Color normalHpColor;
    private Coroutine lowHpBlinkingCoroutine;

    public bool IsResultPanelActive => (victoryPanel != null && victoryPanel.activeInHierarchy) || (defeatPanel != null && defeatPanel.activeInHierarchy);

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
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (defeatPanel != null) defeatPanel.SetActive(false);

        // HP 오브의 기본 색상을 저장합니다.
        if (myHpOrb != null)
        {
            normalHpColor = myHpOrb.color;
        }
    }

    /// <summary>
    /// 게임 결과에 따라 적절한 패널을 표시하는 코루틴을 시작합니다.
    /// </summary>
    public void ShowResultPanel(bool didIWin)
    {
        StartCoroutine(ShowResultPanelAfterDelay(didIWin));
    }

    /// <summary>
    /// 지정된 시간만큼 기다린 후 결과 패널을 표시하는 코루틴입니다.
    /// </summary>
    private IEnumerator ShowResultPanelAfterDelay(bool didIWin)
    {
        // 결과가 확정되면 로딩 오버레이를 즉시 숨깁니다.
        LoadingOverlay.Hide(true);

        yield return new WaitForSeconds(resultPanelDelay);

        if (didIWin)
        {
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
                if (victoryResultText != null) victoryResultText.ShowVictoryText();
            }
        }
        else
        {
            if (defeatPanel != null)
            {
                defeatPanel.SetActive(true);
                if (defeatResultText != null) defeatResultText.ShowDefeatText();
            }
        }
    }

    /// <summary>
    /// HP 오브의 Fill Amount를 업데이트하는 함수입니다.
    /// </summary>
    /// <param name="currentHp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void UpdateHpOrb(float currentHp, float maxHp)
    {
        if (myHpOrb != null)
        {
            // 0으로 나누는 것을 방지
            if (maxHp > 0)
            {
                float hpRatio = currentHp / maxHp;
                float targetFillAmount;

                if (currentHp > 0)
                {
                    // HP가 0이 아닐 경우, fillAmount가 최소 0.2 (20%)는 되도록 보정합니다.
                    targetFillAmount = Mathf.Max(hpRatio, 0.15f);
                }
                else
                {
                    // HP가 0일 때만 fillAmount를 0으로 만듭니다.
                    targetFillAmount = 0;
                }

                // 기존 애니메이션이 있다면 중지하고 새로 시작합니다.
                if (hpOrbAnimationCoroutine != null)
                    StopCoroutine(hpOrbAnimationCoroutine);
                hpOrbAnimationCoroutine = StartCoroutine(AnimateOrbFill(myHpOrb, targetFillAmount));
                
                // HP 비율에 따라 경고 효과를 처리합니다.
                if (hpRatio <= lowHpThreshold && currentHp > 0)
                {
                    // HP가 임계값 이하이고, 아직 살아있을 때 깜빡임 시작
                    if (lowHpBlinkingCoroutine == null)
                    {
                        lowHpBlinkingCoroutine = StartCoroutine(BlinkHpOrb());
                    }
                }
                else
                {
                    // HP가 임계값보다 높거나 죽었을 때 깜빡임 중지
                    if (lowHpBlinkingCoroutine != null)
                    {
                        StopCoroutine(lowHpBlinkingCoroutine);
                        lowHpBlinkingCoroutine = null;
                        myHpOrb.color = normalHpColor; // 원래 색상으로 복원
                    }
                }
            }
        }
    }

    /// <summary>
    /// 마나 오브의 Fill Amount를 업데이트하는 함수입니다.
    /// </summary>
    /// <param name="currentMana">현재 마나</param>
    /// <param name="maxMana">최대 마나</param>
    public void UpdateManaOrb(float currentMana, float maxMana)
    {
        if (myManaOrb != null)
        {
            // 0으로 나누는 것을 방지
            if (maxMana > 0)
            {
                float manaRatio = currentMana / maxMana;
                float targetFillAmount;

                if (currentMana > 0)
                {
                    // 마나가 0이 아닐 경우, fillAmount가 최소 0.2 (20%)는 되도록 보정합니다.
                    targetFillAmount = Mathf.Max(manaRatio, 0.15f);
                }
                else
                {
                    // 마나가 0일 때만 fillAmount를 0으로 만듭니다.
                    targetFillAmount = 0;
                }

                // 기존 애니메이션이 있다면 중지하고 새로 시작합니다.
                if (manaOrbAnimationCoroutine != null)
                    StopCoroutine(manaOrbAnimationCoroutine);
                manaOrbAnimationCoroutine = StartCoroutine(AnimateOrbFill(myManaOrb, targetFillAmount));
            }
        }
    }
    public void UpdateOpponentHp(float currentHp, float maxHp)
    {
        if (opponentHpSlider != null)
        {
            if (maxHp > 0)
            {
                opponentHpSlider.value = currentHp / maxHp;
            }
        }
    }

    public void SetCastingBar(bool isActive, float remainingTime, float maxTime)
    {
        if (castingBarSlider != null)
        {
            castingBarSlider.gameObject.SetActive(isActive);
            if (isActive && maxTime > 0)
            {
                castingBarSlider.value = 1 - (remainingTime / maxTime);
            }
        }
    }

    /// <summary>
    /// HP가 낮을 때 HP 오브를 깜빡이는 코루틴입니다.
    /// </summary>
    private IEnumerator BlinkHpOrb()
    {
        while (true)
        {
            // 경고 색상으로 변경
            myHpOrb.color = lowHpWarningColor;
            yield return new WaitForSeconds(blinkingSpeed);

            // 기본 색상으로 변경
            myHpOrb.color = normalHpColor;
            yield return new WaitForSeconds(blinkingSpeed);
        }
    }

    /// <summary>
    /// 오브(Orb)의 fillAmount를 부드럽게 애니메이션하는 코루틴입니다.
    /// </summary>
    /// <param name="orbImage">애니메이션을 적용할 Image 컴포넌트</param>
    /// <param name="targetFill">목표 fillAmount 값</param>
    private IEnumerator AnimateOrbFill(Image orbImage, float targetFill)
    {
        float currentFill = orbImage.fillAmount;

        // 현재 값과 목표 값이 거의 같아질 때까지 반복합니다.
        while (Mathf.Abs(currentFill - targetFill) > 0.001f)
        {
            currentFill = Mathf.Lerp(currentFill, targetFill, orbAnimationSpeed * Time.deltaTime);
            orbImage.fillAmount = currentFill;
            yield return null; // 다음 프레임까지 대기
        }
        orbImage.fillAmount = targetFill; // 마지막에 목표 값으로 정확히 설정
    }
}