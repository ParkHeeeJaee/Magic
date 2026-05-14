
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// '알아두면 좋은 팁' 팝업 UI를 제어하는 스크립트입니다.
/// 페이지 넘기기, 팝업 열기/닫기 등의 동작을 관리합니다.
/// </summary>
public class TipsPopup : MonoBehaviour
{
    [Header("Data Source")]
    [Tooltip("표시할 팁 콘텐츠 데이터 파일을 연결하세요.")]
    public TipsContent tipsData; // 팁 데이터가 담긴 ScriptableObject 참조

    [Header("UI References")]
    [Tooltip("팝업 전체를 담고 있는 최상위 패널")]
    public GameObject popupPanel;
    [Tooltip("팁 이미지를 표시할 UI Image 컴포넌트")]
    public Image tipImageUI;
    [Tooltip("팁 제목을 표시할 TextMeshPro 컴포넌트")]
    public TMP_Text tipTitleUI;
    [Tooltip("팁 소제목을 표시할 TextMeshPro 컴포넌트")]
    public TMP_Text tipSubtitleUI; // ✨ [추가] 소제목 UI
    [Tooltip("팁 설명을 표시할 TextMeshPro 컴포넌트")]
    public TMP_Text tipDescriptionUI;
    [Tooltip("페이지 번호를 표시할 TextMeshPro 컴포넌트 (예: 1 / 5)")]
    public TMP_Text pageNumberUI;

    [Header("Buttons")]
    public Button nextButton;
    public Button prevButton;
    public Button closeButton;

    private int currentPageIndex = 0; // 현재 보고 있는 팁 페이지 번호

    void Start()
    {
        // 각 버튼에 클릭했을 때 실행될 함수를 연결합니다.
        nextButton.onClick.AddListener(ShowNextTip);
        prevButton.onClick.AddListener(ShowPreviousTip);
        closeButton.onClick.AddListener(Hide);

        // 시작할 때는 팝업을 숨깁니다.
        if (popupPanel != null)
            popupPanel.SetActive(false);
    }

    /// <summary>
    /// 팝업을 엽니다. 항상 첫 페이지부터 보여줍니다.
    /// </summary>
    public void Show()
    {
        if (popupPanel == null) return;
        
        popupPanel.SetActive(true);
        currentPageIndex = 0; // 항상 첫 페이지부터 시작
        DisplayTip(currentPageIndex);
    }

    /// <summary>
    /// 팝업을 닫습니다.
    /// </summary>
    public void Hide()
    {
        if (popupPanel == null) return;

        popupPanel.SetActive(false);
    }

    /// <summary>
    /// 다음 팁 페이지를 보여줍니다.
    /// </summary>
    private void ShowNextTip()
    {
        // 현재 페이지가 마지막 페이지가 아닐 때만 다음 페이지로 이동
        if (tipsData != null && currentPageIndex < tipsData.tips.Count - 1)
        {
            currentPageIndex++;
            DisplayTip(currentPageIndex);
        }
    }

    /// <summary>
    /// 이전 팁 페이지를 보여줍니다.
    /// </summary>
    private void ShowPreviousTip()
    {
        // 현재 페이지가 첫 페이지가 아닐 때만 이전 페이지로 이동
        if (currentPageIndex > 0)
        {
            currentPageIndex--;
            DisplayTip(currentPageIndex);
        }
    }

    /// <summary>
    /// 지정된 페이지 번호에 해당하는 팁을 화면에 표시합니다.
    /// </summary>
    /// <param name="index">표시할 팁의 번호</param>
    private void DisplayTip(int index)
    {
        if (tipsData == null || tipsData.tips.Count == 0)
        {
            Debug.LogError("팁 데이터가 연결되지 않았거나 비어있습니다!");
            return;
        }

        // 현재 팁 데이터를 가져옵니다.
        TipData currentTip = tipsData.tips[index];

        // UI 요소에 데이터를 적용합니다.
        if (tipImageUI != null) tipImageUI.sprite = currentTip.tipImage;
        if (tipTitleUI != null) tipTitleUI.text = currentTip.tipTitle;
        if (tipSubtitleUI != null) tipSubtitleUI.text = currentTip.tipSubtitle; // ✨ [추가] 소제목 업데이트
        if (tipDescriptionUI != null) tipDescriptionUI.text = currentTip.tipDescription;
        if (pageNumberUI != null) pageNumberUI.text = $"{index + 1} / {tipsData.tips.Count}";

        // --- 버튼 상태 업데이트 ---
        // 첫 페이지일 경우 '이전' 버튼 비활성화
        if (prevButton != null) prevButton.interactable = (index > 0);
        // 마지막 페이지일 경우 '다음' 버튼 비활성화
        if (nextButton != null) nextButton.interactable = (index < tipsData.tips.Count - 1);
    }
}
