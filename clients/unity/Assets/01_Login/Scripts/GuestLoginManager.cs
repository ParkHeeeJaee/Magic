using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// 게스트 로그인을 처리하는 매니저
/// </summary>
public class GuestLoginManager : MonoBehaviour
{
    [Header("UI 요소")]
    public Button guestLoginButton;
    public TextMeshProUGUI feedbackText;
    
    [Header("설정")]
    public string lobbySceneName = "LobbyScene";
    public float feedbackDuration = 2f;
    
    private void Awake()
    {
        // 게스트 로그인 버튼 이벤트 연결
        if (guestLoginButton != null)
        {
            guestLoginButton.onClick.AddListener(OnGuestLoginClicked);
        }
        
        // 피드백 텍스트 초기화
        if (feedbackText != null)
        {
            feedbackText.gameObject.SetActive(false);
        }
    }
    
    /// <summary>
    /// 게스트 로그인 버튼 클릭 시 호출되는 함수
    /// </summary>
    public void OnGuestLoginClicked()
    {
        Debug.Log("🎮 게스트 로그인 버튼 클릭됨");
        
        // 사운드 재생
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfx(AudioManager.Instance.buttonClickSfx);
        }
        
        // GameDataManager가 없으면 생성
        if (GameDataManager.Instance == null)
        {
            GameObject gameDataManagerObj = new GameObject("GameDataManager");
            gameDataManagerObj.AddComponent<GameDataManager>();
        }
        
        // 게스트 로그인 처리
        GameDataManager.Instance.SetGuestLogin();
        
        // 피드백 표시
        ShowFeedback($"게스트로 로그인: {GameDataManager.Instance.playerNickname}", feedbackDuration);
        
        // 잠시 후 로비 씬으로 이동
        Invoke(nameof(LoadLobbyScene), feedbackDuration);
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
    /// 로비 씬으로 이동하는 함수
    /// </summary>
    private void LoadLobbyScene()
    {
        Debug.Log($"🎮 {lobbySceneName} 씬으로 이동 중...");
        SceneManager.LoadScene(lobbySceneName);
    }
}
