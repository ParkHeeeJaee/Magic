using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.Networking;
using Newtonsoft.Json;
using UnityEngine.SceneManagement;

/// <summary>
/// 회원탈퇴 응답 데이터 클래스
/// </summary>
[System.Serializable]
public class DeleteAccountResponse
{
    public bool success;
    public string message;
}

/// <summary>
/// 에러 응답 데이터 클래스 (하위 호환용)
/// </summary>
[System.Serializable]
public class DeleteAccountErrorResponse
{
    public bool success;
    public string message;
}

/// <summary>
/// 회원탈퇴 팝업 관리 스크립트
/// </summary>
public class DeleteAccountPopup : MonoBehaviour
{
    [Header("UI 요소")]
    [Tooltip("회원탈퇴 확인 버튼")]
    public Button deleteButton;
    
    [Tooltip("취소/닫기 버튼")]
    public Button cancelButton;
    
    [Header("팝업 참조")]
    [Tooltip("에러 메시지 팝업")]
    public GameObject messageErrorPopup;
    
    [Tooltip("에러 메시지 텍스트")]
    public TextMeshProUGUI messageErrorText;
    
    [Tooltip("회원탈퇴 확인 팝업")]
    public GameObject deleteConfirmationPopup;
    
    [Tooltip("최종 확인 버튼")]
    public Button finalConfirmButton;
    
    [Tooltip("최종 취소 버튼")]
    public Button finalCancelButton;
    
    [Header("설정")]
    [Tooltip("API 설정")]
    public ApiConfig apiConfig;
    
    [Header("로딩")]
    [Tooltip("로딩 표시 오브젝트")]
    public GameObject loadingIndicator;
    
    [Tooltip("로딩 텍스트")]
    public TextMeshProUGUI loadingText;
    
    private string userDeleteApiUrl;
    
    private void Awake()
    {
        // ApiConfig 로드
        if (apiConfig == null)
        {
            apiConfig = Resources.Load<ApiConfig>("ApiConfig");
        }
        
        if (apiConfig != null)
        {
            userDeleteApiUrl = apiConfig.apiBaseUrl + apiConfig.userUpdateEndpoint;
        }
        else
        {
            Debug.LogError("ApiConfig를 찾을 수 없습니다!");
            userDeleteApiUrl = "http://localhost:8080/api/user"; // 기본값
        }
        
        // 버튼 이벤트 연결
        if (deleteButton != null)
        {
            deleteButton.onClick.AddListener(OnDeleteButtonClicked);
        }
        
        if (cancelButton != null)
        {
            cancelButton.onClick.AddListener(OnCancelButtonClicked);
        }
        
        if (finalConfirmButton != null)
        {
            finalConfirmButton.onClick.AddListener(OnFinalConfirmButtonClicked);
        }
        
        if (finalCancelButton != null)
        {
            finalCancelButton.onClick.AddListener(OnFinalCancelButtonClicked);
        }
        
        // 자동으로 UI 요소들 찾기
        AutoFindUIElements();
    }
    
    /// <summary>
    /// UI 요소들을 자동으로 찾는 메서드
    /// </summary>
    private void AutoFindUIElements()
    {
        // 회원탈퇴 버튼 찾기
        if (deleteButton == null)
        {
            Button[] buttons = GetComponentsInChildren<Button>();
            foreach (var btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    string text = btnText.text.ToLower();
                    if (text.Contains("탈퇴") || text.Contains("삭제") || text.Contains("delete") || text.Contains("확인"))
                    {
                        deleteButton = btn;
                        break;
                    }
                }
            }
        }
        
        // 취소 버튼 찾기
        if (cancelButton == null)
        {
            Button[] buttons = GetComponentsInChildren<Button>();
            foreach (var btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    string text = btnText.text.ToLower();
                    if (text.Contains("취소") || text.Contains("cancel") || text.Contains("닫기") || text.Contains("close"))
                    {
                        cancelButton = btn;
                        break;
                    }
                }
            }
        }
        
        // MessageError 팝업 찾기
        if (messageErrorPopup == null)
        {
            GameObject errorPopup = GameObject.Find("MessageError");
            if (errorPopup == null)
            {
                errorPopup = GameObject.Find("MessageErrorPopup");
            }
            if (errorPopup == null)
            {
                errorPopup = GameObject.Find("ErrorMessagePopup");
            }
            
            if (errorPopup != null)
            {
                messageErrorPopup = errorPopup;
                
                // 에러 메시지 텍스트도 찾기
                if (messageErrorText == null)
                {
                    messageErrorText = errorPopup.GetComponentInChildren<TextMeshProUGUI>();
                }
            }
        }
        
        // 회원탈퇴 확인 팝업 찾기
        if (deleteConfirmationPopup == null)
        {
            GameObject confirmPopup = GameObject.Find("DeleteConfirmationPopup");
            if (confirmPopup == null)
            {
                confirmPopup = GameObject.Find("AccountDeleteConfirmPopup");
            }
            if (confirmPopup == null)
            {
                confirmPopup = GameObject.Find("ConfirmDeletePopup");
            }
            
            if (confirmPopup != null)
            {
                deleteConfirmationPopup = confirmPopup;
                
                // 최종 확인/취소 버튼 찾기
                AutoFindConfirmationButtons(confirmPopup);
            }
        }
        
        // 로딩 인디케이터 찾기
        if (loadingIndicator == null)
        {
            GameObject loading = GameObject.Find("LoadingIndicator");
            if (loading == null)
            {
                loading = GameObject.Find("Loading");
            }
            if (loading == null)
            {
                loading = GameObject.Find("LoadingPanel");
            }
            
            if (loading != null)
            {
                loadingIndicator = loading;
                
                // 로딩 텍스트 찾기
                if (loadingText == null)
                {
                    loadingText = loading.GetComponentInChildren<TextMeshProUGUI>();
                }
            }
        }
    }
    
    /// <summary>
    /// 확인 팝업의 버튼들을 자동으로 찾는 메서드
    /// </summary>
    /// <param name="confirmPopup">확인 팝업 게임오브젝트</param>
    private void AutoFindConfirmationButtons(GameObject confirmPopup)
    {
        if (confirmPopup == null) return;
        
        Button[] buttons = confirmPopup.GetComponentsInChildren<Button>();
        
        foreach (var btn in buttons)
        {
            TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                string text = btnText.text.ToLower();
                
                // 최종 확인 버튼
                if (finalConfirmButton == null && (text.Contains("확인") || text.Contains("탈퇴") || text.Contains("삭제") || text.Contains("delete")))
                {
                    finalConfirmButton = btn;
                }
                // 최종 취소 버튼
                else if (finalCancelButton == null && (text.Contains("취소") || text.Contains("cancel") || text.Contains("닫기")))
                {
                    finalCancelButton = btn;
                }
            }
        }
    }
    
    /// <summary>
    /// 회원탈퇴 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnDeleteButtonClicked()
    {
        Debug.Log("🗑️ 회원탈퇴 버튼 클릭 - 바로 탈퇴 진행");
        
        // 확인 과정 없이 바로 회원탈퇴 API 요청 시작
        StartCoroutine(SendDeleteAccountRequest());
    }
    
    /// <summary>
    /// 취소 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnCancelButtonClicked()
    {
        Debug.Log("🗑️ 회원탈퇴 취소 버튼 클릭");
        
        // DeleteAccountPopup 닫기
        gameObject.SetActive(false);
    }
    
    /// <summary>
    /// 최종 확인 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnFinalConfirmButtonClicked()
    {
        Debug.Log("🗑️ 회원탈퇴 최종 확인 버튼 클릭");
        
        // 확인 팝업 닫기
        if (deleteConfirmationPopup != null)
        {
            deleteConfirmationPopup.SetActive(false);
        }
        
        // 회원탈퇴 API 요청 시작
        StartCoroutine(SendDeleteAccountRequest());
    }
    
    /// <summary>
    /// 최종 취소 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnFinalCancelButtonClicked()
    {
        Debug.Log("🗑️ 회원탈퇴 최종 취소 버튼 클릭");
        
        // 확인 팝업 닫기
        if (deleteConfirmationPopup != null)
        {
            deleteConfirmationPopup.SetActive(false);
        }
    }
    
    /// <summary>
    /// 확인 팝업 표시
    /// </summary>
    private void ShowConfirmationPopup()
    {
        Debug.Log("🗑️ 회원탈퇴 확인 팝업 표시");
        
        if (deleteConfirmationPopup != null)
        {
            deleteConfirmationPopup.SetActive(true);
        }
        else
        {
            Debug.LogWarning("⚠️ 회원탈퇴 확인 팝업을 찾을 수 없습니다!");
        }
    }
    
    /// <summary>
    /// 회원탈퇴 API 요청 전송
    /// </summary>
    /// <returns></returns>
    private IEnumerator SendDeleteAccountRequest()
    {
        Debug.Log("🗑️ 회원탈퇴 API 요청 시작");
        
        // 로딩 표시
        ShowLoading("회원탈퇴 처리 중...");
        
        // 토큰 확인
        string accessToken = AuthManager.Instance?.AccessToken;
        if (string.IsNullOrEmpty(accessToken))
        {
            HideLoading();
            ShowErrorMessage("로그인이 필요합니다.");
            yield break;
        }
        
        Debug.Log($"🗑️ DELETE 요청 URL: {userDeleteApiUrl}");
        
        // UnityWebRequest 생성 (DELETE 요청, Body 없음)
        using (UnityWebRequest request = UnityWebRequest.Delete(userDeleteApiUrl))
        {
            // DownloadHandler 명시적 설정 (응답을 받기 위해)
            request.downloadHandler = new DownloadHandlerBuffer();
            
            // 헤더 설정
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            
            // 요청 전송
            yield return request.SendWebRequest();
            
            // 로딩 숨김
            HideLoading();
            
            // 디버깅: 응답 정보 출력
            Debug.Log($"🗑️ [DEBUG] Request Result: {request.result}");
            Debug.Log($"🗑️ [DEBUG] Response Code: {request.responseCode}");
            Debug.Log($"🗑️ [DEBUG] Response Headers: {request.GetResponseHeader("Content-Type")}");
            if (request.downloadHandler != null)
            {
                Debug.Log($"🗑️ [DEBUG] Response Body: {request.downloadHandler.text}");
            }
            
            // 응답 처리 - JSON 기반 성공/실패 판별
            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200)
            {
                // JSON 응답 파싱 시도
                bool isSuccess = false;
                string responseMessage = "";
                
                if (request.downloadHandler != null && !string.IsNullOrEmpty(request.downloadHandler.text))
                {
                    try
                    {
                        var response = JsonConvert.DeserializeObject<DeleteAccountResponse>(request.downloadHandler.text);
                        if (response != null)
                        {
                            isSuccess = response.success;
                            responseMessage = response.message;
                            Debug.Log($"🗑️ 서버 응답: success={isSuccess}, message={responseMessage}");
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"🗑️ JSON 파싱 실패: {ex.Message}");
                        // JSON 파싱 실패 시 HTTP 상태 코드로 판별
                        isSuccess = true;
                    }
                }
                else
                {
                    // 응답 본문이 없으면 HTTP 상태 코드로 판별 (204 No Content 등)
                    isSuccess = true;
                }
                
                if (isSuccess)
                {
                    Debug.Log("🗑️ 회원탈퇴 성공!");
                    OnDeleteAccountSuccess();
                }
                else
                {
                    Debug.LogError($"🗑️ 회원탈퇴 실패: {responseMessage}");
                    ShowErrorMessage(string.IsNullOrEmpty(responseMessage) ? "회원탈퇴에 실패했습니다." : responseMessage);
                }
            }
            else
            {
                Debug.LogError($"🗑️ 회원탈퇴 실패: {request.responseCode} - {request.error}");
                
                string errorMessage = "회원탈퇴에 실패했습니다.";
                
                // 서버 응답에서 에러 메시지 추출 시도
                if (request.downloadHandler != null && !string.IsNullOrEmpty(request.downloadHandler.text))
                {
                    try
                    {
                        var errorResponse = JsonConvert.DeserializeObject<DeleteAccountErrorResponse>(request.downloadHandler.text);
                        if (!string.IsNullOrEmpty(errorResponse?.message))
                        {
                            errorMessage = errorResponse.message;
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"🗑️ 에러 응답 JSON 파싱 실패: {ex.Message}");
                        // JSON 파싱 실패 시 기본 메시지 사용
                    }
                }
                else
                {
                    Debug.LogWarning("🗑️ 서버 응답이 없거나 downloadHandler가 null입니다.");
                }
                
                ShowErrorMessage(errorMessage);
            }
        }
    }
    
    /// <summary>
    /// 회원탈퇴 성공 처리
    /// </summary>
    private void OnDeleteAccountSuccess()
    {
        Debug.Log("🗑️ 회원탈퇴 성공 처리 시작");
        
        // 사용자 데이터 정리
        ClearUserData();
        
        // LoginScene으로 이동
        StartCoroutine(MoveToLoginScene());
    }
    
    /// <summary>
    /// 사용자 데이터 정리
    /// </summary>
    private void ClearUserData()
    {
        Debug.Log("🗑️ 사용자 데이터 정리 시작");
        
        // AuthManager 토큰 정리
        if (AuthManager.Instance != null)
        {
            AuthManager.Instance.ClearTokens();
            Debug.Log("✅ AuthManager 토큰 정리 완료");
        }
        
        // GameDataManager 데이터 정리
        if (GameDataManager.Instance != null)
        {
            // 사용자 정보를 초기값으로 리셋
            GameDataManager.Instance.playerNickname = "";
            GameDataManager.Instance.isGuestLogin = true;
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
            
            Debug.Log("✅ GameDataManager 데이터 정리 완료");
        }
        
        // PlayerPrefs 정리 (필요시)
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("✅ PlayerPrefs 정리 완료");
        
        Debug.Log("🗑️ 사용자 데이터 정리 완료");
    }
    
    /// <summary>
    /// LoginScene으로 이동
    /// </summary>
    /// <returns></returns>
    private IEnumerator MoveToLoginScene()
    {
        Debug.Log("🗑️ LoginScene으로 이동 시작");
        
        // 로딩 표시
        ShowLoading("로그인 화면으로 이동 중...");
        
        // 잠시 대기 (사용자에게 완료 메시지 표시)
        yield return new WaitForSeconds(1f);
        
        // LoginScene으로 이동
        try
        {
            SceneManager.LoadScene("LoginScene");
            Debug.Log("✅ LoginScene 로드 완료");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ LoginScene 로드 실패: {e.Message}");
            
            // 대안: 첫 번째 씬으로 이동
            try
            {
                SceneManager.LoadScene(0);
                Debug.Log("✅ 첫 번째 씬으로 이동 완료");
            }
            catch (System.Exception e2)
            {
                Debug.LogError($"❌ 씬 이동 실패: {e2.Message}");
                ShowErrorMessage("화면 이동에 실패했습니다. 게임을 재시작해주세요.");
            }
        }
    }
    
    /// <summary>
    /// 로딩 표시
    /// </summary>
    /// <param name="message">로딩 메시지</param>
    private void ShowLoading(string message = "처리 중...")
    {
        if (loadingIndicator != null)
        {
            loadingIndicator.SetActive(true);
            
            if (loadingText != null)
            {
                loadingText.text = message;
            }
            
            Debug.Log($"🔄 로딩 표시: {message}");
        }
    }
    
    /// <summary>
    /// 로딩 숨김
    /// </summary>
    private void HideLoading()
    {
        if (loadingIndicator != null)
        {
            loadingIndicator.SetActive(false);
            Debug.Log("🔄 로딩 숨김");
        }
    }
    
    /// <summary>
    /// 에러 메시지 표시
    /// </summary>
    /// <param name="message">표시할 에러 메시지</param>
    private void ShowErrorMessage(string message)
    {
        Debug.LogWarning($"🗑️ 에러 메시지: {message}");
        
        if (messageErrorPopup != null)
        {
            // 에러 메시지 텍스트 설정
            if (messageErrorText != null)
            {
                messageErrorText.text = message;
            }
            
            // 에러 팝업 표시
            messageErrorPopup.SetActive(true);
            
            // 5초 후 자동으로 숨김 (회원탈퇴는 중요한 작업이므로 더 오래 표시)
            StartCoroutine(HideErrorMessageAfterDelay(5f));
        }
        else
        {
            Debug.LogError("MessageError 팝업을 찾을 수 없습니다!");
        }
    }
    
    /// <summary>
    /// 지정된 시간 후 에러 메시지를 숨기는 코루틴
    /// </summary>
    /// <param name="delay">지연 시간 (초)</param>
    /// <returns></returns>
    private IEnumerator HideErrorMessageAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (messageErrorPopup != null)
        {
            messageErrorPopup.SetActive(false);
        }
    }
    
    /// <summary>
    /// 팝업이 활성화될 때 호출
    /// </summary>
    private void OnEnable()
    {
        Debug.Log("🗑️ DeleteAccountPopup 활성화");
        
        // 확인 팝업과 로딩은 비활성화 상태로 시작
        if (deleteConfirmationPopup != null)
        {
            deleteConfirmationPopup.SetActive(false);
        }
        
        if (loadingIndicator != null)
        {
            loadingIndicator.SetActive(false);
        }
    }
}
