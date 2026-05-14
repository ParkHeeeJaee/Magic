using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro; // TextMeshPro를 사용하면 이 줄을 유지하세요

public class BookController : MonoBehaviour
{
    // 각 페이지의 데이터를 담는 구조체
    [System.Serializable]
    public struct PageContent
    {
        public Sprite pageImage; // 왼쪽 페이지에 들어갈 이미지
        [TextArea(5, 10)]
        public string pageText; // 오른쪽 페이지에 들어갈 텍스트
    }

    public Image leftPageImage;
    public TextMeshProUGUI rightPageText;
    public Button prevButton;
    public Button nextButton;

    public List<PageContent> storyPages = new List<PageContent>();

    // Focus 오브젝트와 BG 오브젝트들의 RectTransform을 연결할 변수들
    public RectTransform focusObject;
    public RectTransform[] pageNaviBgTransforms;

    private int currentPageIndex = 0;

    void Start()
    {
        prevButton.onClick.AddListener(PrevPage);
        nextButton.onClick.AddListener(NextPage);
        UpdatePage();
    }

    void UpdatePage()
    {
        if (currentPageIndex >= 0 && currentPageIndex < storyPages.Count)
        {
            leftPageImage.sprite = storyPages[currentPageIndex].pageImage;
            rightPageText.text = storyPages[currentPageIndex].pageText;
        }

        // 페이지 내비게이션 Focus 위치 업데이트
        if (currentPageIndex < pageNaviBgTransforms.Length)
        {
            // Focus 오브젝트의 부모를 현재 페이지에 해당하는 BG 오브젝트로 변경
            focusObject.SetParent(pageNaviBgTransforms[currentPageIndex]);
            
            // 기본 위치는 부모의 중앙에 맞춤
            focusObject.anchoredPosition = Vector2.zero;

            // 특정 페이지의 위치를 수동으로 조정
            if (currentPageIndex >= 1 && currentPageIndex <= 3) // 두 번째부터 네 번째 페이지까지
            {
                // 원하는 위치로 X축을 미세하게 조정
                focusObject.anchoredPosition = new Vector2(14, 0); 
            }
        }

        prevButton.gameObject.SetActive(currentPageIndex > 0);
        nextButton.gameObject.SetActive(currentPageIndex < storyPages.Count - 1);
    }

    void NextPage()
    {
        if (currentPageIndex < storyPages.Count - 1)
        {
            currentPageIndex++;
            UpdatePage();
        }
    }

    void PrevPage()
    {
        if (currentPageIndex > 0)
        {
            currentPageIndex--;
            UpdatePage();
        }
    }
}