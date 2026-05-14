// --- 스크립트 상단에 네임스페이스를 꼭 추가해주세요 ---
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;
using UnityEngine.Networking; // UnityWebRequest를 사용하기 위해 필요
using Newtonsoft.Json;       // Json.NET을 사용하기 위해 필요
using System.Text;           // UTF8Encoding을 사용하기 위해 필요
using System.Collections.Generic; // Dictionary를 사용하기 위해 필요
using System;

// --- 1. 서버와 데이터를 주고받기 위한 C# 클래스 정의 ---

// 서버에 보낼 데이터 형식 (요청)
[System.Serializable]
public class LoginRequestData
{
    public string email; // 'id' 대신 'email'로 변경
    public string password;
}

// 서버로부터 받을 데이터 형식 (응답)
[System.Serializable]
public class UserData
{
    public int id;
    public string email;
    public string nickname;
    public string uuid;
    public int? character; // int?로 변경하여 null 값을 허용
    public string createdAt;
    public int soloScore;
    public int soloWins;
    public int soloLosses;
    public int soloRank;
    public int teamScore;
    public int teamWins;
    public int teamLosses;
    public int teamRank;
}

[System.Serializable]
public class TokenData
{
    public string tokenType;
    public string accessToken;
    public string refreshToken;
    public int expiresIn;
    public UserData user;
}

[System.Serializable]
public class LoginResponse
{
    public bool success;
    public string message;
    public TokenData data;
}
// ---------------------------------------------------------


public class UILogin : MonoBehaviour
{
    [Header("관리자 참조")]
    [Tooltip("씬의 TitleManager를 여기에 연결해야 합니다.")]
    public TitleManager titleManager; // ❗️에디터에서 TitleManager 에셋을 연결해야 합니다.

    [Header("설정")]
    [Tooltip("API 엔드포인트 설정이 담긴 ScriptableObject")]
    [SerializeField] private ApiConfig apiConfig; // ❗️에디터에서 ApiConfig 에셋을 연결해야 합니다.

    [Header("UI 요소")]
    public TMP_InputField emailInputField; // idInputField에서 이름 변경
    public TMP_InputField passwordInputField;
    public Button loginButton;

    [Header("피드백")]
    public TextMeshProUGUI feedbackText;
    [Tooltip("에러 메시지를 띄울 팝업 UI (비활성화 상태)")]
    public GameObject popupMessageError;

    private string loginApiUrl;
    private TMP_InputField[] inputFields; // 탭 네비게이션을 위한 배열

    private void Awake()
    {
        if (apiConfig == null)
        {
            Debug.LogWarning("⚠️ ApiConfig가 할당되지 않았습니다. Resources에서 자동으로 로드를 시도합니다.");
            apiConfig = Resources.Load<ApiConfig>("ApiConfig");
        }
        
        if (apiConfig == null)
        {
            Debug.LogError("❌ ApiConfig를 찾을 수 없습니다! Resources/ApiConfig.asset 파일을 확인해주세요.");
            return;
        }
        
        loginApiUrl = apiConfig.apiBaseUrl + apiConfig.loginEndpoint;
        Debug.Log($"✅ UILogin API URL 설정: {loginApiUrl}");

        loginButton.onClick.AddListener(OnLoginButtonClicked);
        if (feedbackText != null) feedbackText.gameObject.SetActive(false);
        if (popupMessageError != null) popupMessageError.SetActive(false);

        // 탭 네비게이션을 위해 입력 필드 배열 초기화
        inputFields = new TMP_InputField[] { emailInputField, passwordInputField };
        
        // 비밀번호 필드 보안 설정
        SetupPasswordField();
    }

    private void Update()
    {
        // 필드가 할당되지 않았으면 아무것도 하지 않음
        if (inputFields == null || inputFields.Length == 0) return;

        // Tab 키 입력 확인
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            int currentIndex = -1;
            for (int i = 0; i < inputFields.Length; i++)
            {
                if (inputFields[i] != null && inputFields[i].isFocused)
                {
                    currentIndex = i;
                    break;
                }
            }

            if (currentIndex != -1)
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                {
                    // 이전 필드로 이동
                    int prevIndex = (currentIndex - 1 + inputFields.Length) % inputFields.Length;
                    inputFields[prevIndex].Select();
                }
                else
                {
                    // 다음 필드로 이동
                    int nextIndex = (currentIndex + 1) % inputFields.Length;
                    inputFields[nextIndex].Select();
                }
            }
        }

        // Enter 키 입력 확인
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            // 로그인 버튼이 활성화 상태일 때만 실행
            if (loginButton.interactable)
            {
                OnLoginButtonClicked();
            }
        }
    }

    private void OnLoginButtonClicked()
    {
        _ = LoginAsync();
    }

    private async Task LoginAsync()
    {
        string email = emailInputField.text;
        string password = passwordInputField.text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowFeedback(true, "이메일과 비밀번호를 입력해주세요.");
            return;
        }

        loginButton.interactable = false;
        ShowFeedback(false, "로그인 중...");

        LoginRequestData requestData = new LoginRequestData { email = email, password = password };
        string jsonBody = JsonConvert.SerializeObject(requestData);
        Debug.Log($"로그인 요청 데이터: {jsonBody}");

        using (UnityWebRequest www = new UnityWebRequest(loginApiUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");

            var operation = www.SendWebRequest();
            while (!operation.isDone)
            {
                await Task.Yield();
            }

            if (www.result != UnityWebRequest.Result.Success)
            {
                if (www.downloadHandler != null && !string.IsNullOrEmpty(www.downloadHandler.text))
                {
                    string responseJson = www.downloadHandler.text;
                    if (responseJson.Contains("errors"))
                    {
                        try
                        {
                            var problemDetails = JsonConvert.DeserializeObject<ProblemDetailsResponse>(responseJson);
                            ShowFeedback(true, problemDetails.GetFirstErrorMessage());
                        }
                        catch (JsonException ex)
                        {
                            Debug.LogError($"JSON 파싱 오류: {ex.Message}");
                            ShowFeedback(true, "알 수 없는 오류가 발생했습니다.");
                        }
                    }
                    else
                    {
                        try
                        {
                            var errorResponse = JsonConvert.DeserializeObject<LoginResponse>(responseJson);
                            ShowFeedback(true, errorResponse.message);
                        }
                        catch (JsonException ex)
                        {
                            Debug.LogError($"JSON 파싱 오류: {ex.Message}");
                            ShowFeedback(true, "알 수 없는 오류가 발생했습니다.");
                        }
                    }
                }
                else
                {
                    Debug.LogError($"로그인 요청 실패: {www.error}");
                    ShowFeedback(true, "로그인에 실패했습니다. 네트워크를 확인해주세요.");
                }
            }
            else
            {
                string responseJson = www.downloadHandler.text;
                var loginResponse = JsonConvert.DeserializeObject<LoginResponse>(responseJson);

                if (loginResponse.success)
                {
                    Debug.Log($"로그인 성공! 닉네임: {loginResponse.data.user.nickname}, 토큰: {loginResponse.data.accessToken}");

                    // ✅ [수정] GameDataManager에 모든 플레이어 정보 저장
                    if (GameDataManager.Instance == null)
                    {
                        // GameDataManager가 씬에 없다면 동적으로 생성
                        GameObject gdmObject = new GameObject("GameDataManager");
                        gdmObject.AddComponent<GameDataManager>();
                        Debug.Log("GameDataManager가 없어 새로 생성했습니다.");
                    }
                    GameDataManager.Instance.SetAllUserData(loginResponse.data.user);

                    // AuthManager를 통해 토큰을 메모리와 파일에 저장
                    AuthManager.Instance.SetTokens(loginResponse.data.accessToken, loginResponse.data.refreshToken);
                    Debug.Log($"[AuthManager] 저장된 Access Token: {AuthManager.Instance.AccessToken}");
                    Debug.Log($"[AuthManager] 저장된 Refresh Token: {AuthManager.Instance.RefreshToken}");

                    // 입력 필드 초기화
                    emailInputField.text = "";
                    passwordInputField.text = "";

                    if (loginResponse.data.user.character == null)
                    {
                        if (titleManager != null)
                        {
                            // 캐릭터 정보가 없으면 캐릭터 선택 패널 활성화
                            titleManager.OnPanelChange("characterSelectPanel");
                        }
                        else
                        {
                            Debug.LogError("TitleManager가 UILogin 컴포넌트에 연결되지 않았습니다!");
                        }
                    }
                    else
                    {
                        // GameDataManager에 선택된 캐릭터 ID 저장
                        // character가 int? (nullable int)이므로 .Value로 실제 int 값을 가져옵니다.
                        GameDataManager.Instance.SetSelectedCharacterId(loginResponse.data.user.character.Value);
                        Debug.Log($"[UILogin] GameDataManager에 캐릭터 ID 저장: {GameDataManager.Instance.selectedCharacterId}");
                        
                        // ✅ [수정] TitleManager를 통해 로비 접속하여 방 목록을 미리 로딩
                        if (titleManager != null)
                        {
                            // 즉시 로딩 패널 표시
                            if (titleManager.loadingPanel != null)
                            {
                                titleManager.loadingPanel.SetActive(true);
                            }
                            // 로그인 패널 숨기기
                            if (titleManager.loginPanel != null)
                            {
                                titleManager.loginPanel.SetActive(false);
                            }
                            
                            titleManager.StartLobbyConnectionProcess();
                        }
                        else
                        {
                            Debug.LogError("TitleManager가 UILogin 컴포넌트에 연결되지 않았습니다!");
                            // 폴백: 바로 로비 씬으로 이동 (방 목록 미리 로딩 없이)
                            SceneManager.LoadScene("LobbyScene");
                        }
                    }
                }
                else
                {
                    ShowFeedback(true, loginResponse.message);
                }
            }
        }
        loginButton.interactable = true;
    }

    private async void ShowFeedback(bool isError, string message)
    {
        if (isError)
        {
            if (popupMessageError != null)
            {
                var textComponent = popupMessageError.GetComponentInChildren<TMP_Text>();
                if (textComponent != null) textComponent.text = message;
                popupMessageError.SetActive(true);
            }
            
            // PopupMessageError가 표시될 때 FeedbackText도 함께 표시
            if (feedbackText != null)
            {
                feedbackText.text = message;
                feedbackText.gameObject.SetActive(true);
            }

            await Task.Delay(3000);
            if (popupMessageError != null) popupMessageError.SetActive(false);
            if (feedbackText != null) feedbackText.gameObject.SetActive(false);
        }
        else
        {
            if (feedbackText != null)
            {
                feedbackText.text = message;
                feedbackText.gameObject.SetActive(true);
            }
        }
    }
    
    /// <summary>
    /// 비밀번호 입력 필드 보안 설정
    /// </summary>
    private void SetupPasswordField()
    {
        if (passwordInputField != null)
        {
            // Content Type을 Password로 설정하여 * 문자로 마스킹
            passwordInputField.contentType = TMP_InputField.ContentType.Password;
            
            // 추가 보안 설정
            passwordInputField.asteriskChar = '*';  // 마스킹 문자 설정
            passwordInputField.inputType = TMP_InputField.InputType.Password;  // 입력 타입 설정
            
            // 한글 입력 차단 설정
            passwordInputField.keyboardType = TouchScreenKeyboardType.ASCIICapable;  // ASCII 문자만 허용
            passwordInputField.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;  // 영문, 숫자만 허용
            
            // 입력 문자 검증 이벤트 추가
            passwordInputField.onValidateInput += ValidatePasswordInput;
            
            Debug.Log("🔒 로그인 비밀번호 입력 필드 보안 설정 완료 - 마스킹 문자: *, 한글 입력 차단");
        }
        else
        {
            Debug.LogWarning("⚠️ 로그인 비밀번호 입력 필드를 찾을 수 없어 보안 설정을 적용할 수 없습니다.");
        }
    }
    
    /// <summary>
    /// 비밀번호 입력 문자 검증 (한글 차단)
    /// </summary>
    /// <param name="text">현재 텍스트</param>
    /// <param name="charIndex">문자 인덱스</param>
    /// <param name="addedChar">추가될 문자</param>
    /// <returns>유효한 문자면 그대로, 무효하면 '\0'</returns>
    private char ValidatePasswordInput(string text, int charIndex, char addedChar)
    {
        // 한글 유니코드 범위: 0xAC00 ~ 0xD7AF (가-힣)
        // 한글 자모 범위: 0x1100 ~ 0x11FF, 0x3130 ~ 0x318F
        if ((addedChar >= 0xAC00 && addedChar <= 0xD7AF) ||  // 완성된 한글
            (addedChar >= 0x1100 && addedChar <= 0x11FF) ||  // 한글 자모
            (addedChar >= 0x3130 && addedChar <= 0x318F))    // 한글 호환 자모
        {
            Debug.Log($"🚫 로그인 한글 입력 차단: '{addedChar}'");
            
            // 한글 입력 시 PopupMessageError 표시
            ShowKoreanInputError();
            
            return '\0';  // 입력 차단
        }
        
        // 영문, 숫자, 특수문자만 허용
        if (char.IsLetterOrDigit(addedChar) || char.IsPunctuation(addedChar) || char.IsSymbol(addedChar))
        {
            return addedChar;  // 유효한 문자
        }
        
        return '\0';  // 기타 무효한 문자 차단
    }
    
    /// <summary>
    /// 한글 입력 시 에러 메시지 표시
    /// </summary>
    private void ShowKoreanInputError()
    {
        string errorMessage = "비밀번호는 영문, 숫자, 특수문자만 사용 가능합니다.";
        
        // 1. PopupMessageError 표시
        if (popupMessageError != null)
        {
            var textComponent = popupMessageError.GetComponentInChildren<TMP_Text>();
            if (textComponent != null) 
            {
                textComponent.text = errorMessage;
            }
            popupMessageError.SetActive(true);
        }
        else
        {
            Debug.LogWarning("⚠️ PopupMessageError가 할당되지 않았습니다.");
        }
        
        // 2. FeedbackText에도 에러 메시지 표시
        if (feedbackText != null)
        {
            feedbackText.text = errorMessage;
            feedbackText.gameObject.SetActive(true);
        }
        
        // 3. 콘솔에 에러 로그 출력
        Debug.LogError($"🚫 로그인 비밀번호 한글 입력 차단: {errorMessage}");
        
        // 3초 후 자동으로 숨김
        StartCoroutine(HideKoreanInputErrorAfterDelay(3f));
    }
    
    /// <summary>
    /// 지정된 시간 후 한글 입력 에러 메시지를 숨기는 코루틴
    /// </summary>
    /// <param name="delay">지연 시간 (초)</param>
    private System.Collections.IEnumerator HideKoreanInputErrorAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        // PopupMessageError 숨김
        if (popupMessageError != null)
        {
            popupMessageError.SetActive(false);
        }
        
        // FeedbackText도 숨김
        if (feedbackText != null)
        {
            feedbackText.gameObject.SetActive(false);
        }
    }
}
