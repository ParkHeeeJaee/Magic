using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using System.Collections;

/// <summary>
/// 방 목록에서 각 방을 표시하는 UI 아이템
/// </summary>
public class RoomListItem : MonoBehaviour
{
    [Header("UI 요소")]
    public TextMeshProUGUI roomNameText; // Text_Name
    public TextMeshProUGUI playerCountText; // Text_Score를 플레이어 수 표시로 사용
    public Button joinButton; // 방 참여 버튼 (배경 클릭 시)
    
    [Header("애니메이션 설정")]
    public float animationDuration = 0.15f; // 애니메이션 지속 시간
    public Color hoverColor = new Color(1f, 1f, 1f, 0.1f); // 호버 시 색상
    public Color clickColor = new Color(1f, 1f, 1f, 0.2f); // 클릭 시 색상
    public Color normalColor = new Color(1f, 1f, 1f, 0f); // 일반 상태 색상
    
    private SessionInfo sessionInfo;
    private System.Action<SessionInfo> onJoinRoomCallback;
    private Color originalButtonColor;
    private bool isAnimating = false;
    
    private void Start()
    {
        // 배경 버튼 이벤트 설정
        if (joinButton != null)
        {
            joinButton.onClick.AddListener(OnJoinButtonClicked);
            
            // 호버 이벤트 추가
            SetupHoverEvents();
        }
    }
    
    /// <summary>
    /// 방 정보를 설정하고 UI를 업데이트
    /// </summary>
    /// <param name="session">방 세션 정보</param>
    /// <param name="joinCallback">방 참여 콜백</param>
    public void SetupRoomInfo(SessionInfo session, System.Action<SessionInfo> joinCallback)
    {
        sessionInfo = session;
        onJoinRoomCallback = joinCallback;
        
        // 방 이름 설정
        if (roomNameText != null)
        {
            roomNameText.text = session.Name;
        }
        
        // 플레이어 수 설정 (Text_Score를 플레이어 수 표시로 사용)
        if (playerCountText != null)
        {
            playerCountText.text = $"{session.PlayerCount}/{session.MaxPlayers}";
        }
        
        // 방이 가득 찼거나 참여 불가능한 경우 비활성화
        if (joinButton != null)
        {
            bool canJoin = session.IsOpen && session.PlayerCount < session.MaxPlayers;
            joinButton.interactable = canJoin;
            
            // 투명한 버튼 색상 설정
            var colors = joinButton.colors;
            if (canJoin)
            {
                colors.normalColor = new Color(1, 1, 1, 0); // 투명한 색상
                colors.highlightedColor = new Color(1, 1, 1, 0.3f); // 호버 시 약간 투명
                colors.pressedColor = new Color(1, 1, 1, 0.5f); // 클릭 시 약간 더 진하게
            }
            else
            {
                colors.normalColor = new Color(0.5f, 0.5f, 0.5f, 0.3f); // 비활성화 시 반투명 회색
                colors.highlightedColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
                colors.pressedColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            }
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            colors.colorMultiplier = 1;
            colors.fadeDuration = 0.1f;
            joinButton.colors = colors;
        }
    }
    
    /// <summary>
    /// 호버 이벤트 설정
    /// </summary>
    private void SetupHoverEvents()
    {
        // EventTrigger 컴포넌트 추가
        var eventTrigger = joinButton.gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>();
        if (eventTrigger == null)
        {
            eventTrigger = joinButton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        }
        
        // 기존 트리거 클리어
        eventTrigger.triggers.Clear();
        
        // PointerEnter 이벤트
        var pointerEnter = new UnityEngine.EventSystems.EventTrigger.Entry();
        pointerEnter.eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter;
        pointerEnter.callback.AddListener((data) => { OnPointerEnter(); });
        eventTrigger.triggers.Add(pointerEnter);
        
        // PointerExit 이벤트
        var pointerExit = new UnityEngine.EventSystems.EventTrigger.Entry();
        pointerExit.eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit;
        pointerExit.callback.AddListener((data) => { OnPointerExit(); });
        eventTrigger.triggers.Add(pointerExit);
        
        // PointerDown 이벤트
        var pointerDown = new UnityEngine.EventSystems.EventTrigger.Entry();
        pointerDown.eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown;
        pointerDown.callback.AddListener((data) => { OnPointerDown(); });
        eventTrigger.triggers.Add(pointerDown);
        
        // PointerUp 이벤트
        var pointerUp = new UnityEngine.EventSystems.EventTrigger.Entry();
        pointerUp.eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp;
        pointerUp.callback.AddListener((data) => { OnPointerUp(); });
        eventTrigger.triggers.Add(pointerUp);
        
        Debug.Log($"🎨 [RoomListItem] 호버 이벤트 설정 완료: {gameObject.name}");
    }
    
    /// <summary>
    /// 마우스 진입 시 호출
    /// </summary>
    private void OnPointerEnter()
    {
        if (!isAnimating && joinButton != null && joinButton.interactable)
        {
            Debug.Log($"🎨 [RoomListItem] 호버 진입: {gameObject.name}");
            StartCoroutine(AnimateButtonColor(hoverColor));
        }
    }
    
    /// <summary>
    /// 마우스 나갈 때 호출
    /// </summary>
    private void OnPointerExit()
    {
        if (!isAnimating && joinButton != null)
        {
            Debug.Log($"🎨 [RoomListItem] 호버 나감: {gameObject.name}");
            StartCoroutine(AnimateButtonColor(normalColor));
        }
    }
    
    /// <summary>
    /// 마우스 다운 시 호출
    /// </summary>
    private void OnPointerDown()
    {
        if (!isAnimating && joinButton != null && joinButton.interactable)
        {
            Debug.Log($"🎨 [RoomListItem] 클릭 다운: {gameObject.name}");
            StartCoroutine(AnimateButtonColor(clickColor));
        }
    }
    
    /// <summary>
    /// 마우스 업 시 호출
    /// </summary>
    private void OnPointerUp()
    {
        if (!isAnimating && joinButton != null && joinButton.interactable)
        {
            Debug.Log($"🎨 [RoomListItem] 클릭 업: {gameObject.name}");
            StartCoroutine(AnimateButtonColor(hoverColor));
        }
    }
    
    
    /// <summary>
    /// 버튼 색상 애니메이션
    /// </summary>
    private IEnumerator AnimateButtonColor(Color targetColor)
    {
        if (joinButton == null) yield break;
        
        Image buttonImage = joinButton.GetComponent<Image>();
        if (buttonImage == null) yield break;
        
        Color startColor = buttonImage.color;
        float elapsedTime = 0;
        
        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / animationDuration;
            // 더 부드러운 이징 함수 사용
            t = Mathf.SmoothStep(0, 1, t);
            
            buttonImage.color = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }
        
        buttonImage.color = targetColor;
    }
    
    /// <summary>
    /// 방 참여 버튼 클릭 시 호출
    /// </summary>
    private void OnJoinButtonClicked()
    {
        if (sessionInfo != null && onJoinRoomCallback != null)
        {
            Debug.Log($"🎮 방 참여 요청: {sessionInfo.Name}");
            
            // 클릭 애니메이션 실행 (색상만)
            StartCoroutine(ClickAnimation());
            
            onJoinRoomCallback?.Invoke(sessionInfo);
        }
    }
    
    /// <summary>
    /// 클릭 애니메이션 (색상만)
    /// </summary>
    private IEnumerator ClickAnimation()
    {
        if (isAnimating) yield break;
        
        isAnimating = true;
        
        // 클릭 시 색상 변화
        yield return StartCoroutine(AnimateButtonColor(clickColor));
        
        // 잠시 대기
        yield return new WaitForSeconds(0.1f);
        
        // 원래 색상으로 복원
        yield return StartCoroutine(AnimateButtonColor(normalColor));
        
        isAnimating = false;
    }
    
    private void OnDestroy()
    {
        // 버튼 이벤트 해제
        if (joinButton != null)
        {
            joinButton.onClick.RemoveAllListeners();
        }
    }
}
