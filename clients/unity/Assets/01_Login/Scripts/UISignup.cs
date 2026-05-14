// --- 스크립트 상단에 네임스페이스를 꼭 추가해주세요 ---
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;
using UnityEngine.Networking; // UnityWebRequest를 사용하기 위해 필요
using Newtonsoft.Json;       // Json.NET을 사용하기 위해 필요
using System.Text;           // UTF8Encoding을 사용하기 위해 필요
using System.Collections.Generic; // Dictionary를 사용하기 위해 필요

// --- 1. 서버와 데이터를 주고받기 위한 C# 클래스 정의 ---

// 서버에 보낼 데이터 형식 (요청)
[System.Serializable]
public class SignupRequestData
{
    // C# 필드 이름은 name이지만, JSON으로 변환될 때는 nickname으로 바뀝니다.
    [JsonProperty("nickname")] 
    public string name; 

    public string email;
    public string password;
}

// 서버로부터 받을 데이터 형식 (응답)
// 간단한 성공/실패 메시지만 받는다고 가정합니다.
[System.Serializable]
public class SignupResponse
{
    public bool success;
    public string message;
    public object data;
}

// 새로운 응답 클래스: 모델 유효성 검사 실패 응답
[System.Serializable]
public class ProblemDetailsResponse
{
    public string type;
    public string title;
    public int status;
    public Dictionary<string, string[]> errors;
    public string traceId;

    public string GetFirstErrorMessage()
    {
        if (errors != null && errors.Count > 0)
        {
            foreach (var key in errors.Keys)
            {
                if (errors[key].Length > 0)
                {
                    return errors[key][0];
                }
            }
        }
        return "알 수 없는 오류가 발생했습니다.";
    }
}

public class UISignup : MonoBehaviour
{
    [Header("설정")]
    [Tooltip("API 엔드포인트 설정이 담긴 ScriptableObject")]
    [SerializeField] private ApiConfig apiConfig;

    [Header("UI 요소")]
    public TMP_InputField nameInputField;
    public TMP_InputField emailInputField;
    public TMP_InputField passwordInputField;
    public Button signupButton;
    public Button backButton;

    [Header("피드백")]
    public TextMeshProUGUI feedbackText;

    
    [Tooltip("에러 메시지를 띄울 팝업 UI (비활성화 상태)")]
    public GameObject popupMessageError;

    [Header("회원가입 완료 팝업")]
    [Tooltip("회원가입 완료 시 표시할 팝업 UI")]
    public GameObject registerCompletePopup;
    [Tooltip("회원가입 완료 팝업의 OK 버튼")]
    public Button registerCompleteOkButton;

    // 패널 전환을 관리하는 매니저
    public LoginSceneManager uiManager;

    private string signupApiUrl;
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
        
        signupApiUrl = apiConfig.apiBaseUrl + apiConfig.signupEndpoint;
        Debug.Log($"✅ UISignup API URL 설정: {signupApiUrl}");

        signupButton.onClick.AddListener(OnSignupButtonClicked);
        backButton.onClick.AddListener(OnBackButtonClicked);
        
        // 회원가입 완료 팝업 자동 찾기 (Inspector에서 할당되지 않은 경우)
        if (registerCompletePopup == null)
        {
            // RegisterCompletePopup을 자동으로 찾기 시도
            AutoFindRegisterCompletePopup();
        }

        // 회원가입 완료 팝업 OK 버튼 이벤트 연결
        if (registerCompleteOkButton != null)
        {
            registerCompleteOkButton.onClick.AddListener(OnRegisterCompleteOkClicked);
        }
        
        // 팝업과 텍스트 모두 처음에는 비활성화
        if (feedbackText != null) feedbackText.gameObject.SetActive(false);
        if (popupMessageError != null) popupMessageError.SetActive(false);
        if (registerCompletePopup != null) registerCompletePopup.SetActive(false);

        // 탭 네비게이션을 위해 입력 필드 배열 초기화
        inputFields = new TMP_InputField[] { emailInputField, nameInputField, passwordInputField };
        
        // 비밀번호 필드 보안 설정
        SetupPasswordField();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            int currentIndex = -1;
            for (int i = 0; i < inputFields.Length; i++)
            {
                if (inputFields[i].isFocused)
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
            // 회원가입 버튼이 활성화 상태일 때만 실행
            if (signupButton.interactable)
            {
                OnSignupButtonClicked();
            }
        }
    }

    private void OnSignupButtonClicked()
    {
        _ = SignupAsync();
    }

    private void OnBackButtonClicked()
    {
        uiManager.ShowLoginPanel();
    }

    /// <summary>
    /// 회원가입 완료 팝업의 OK 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnRegisterCompleteOkClicked()
    {
        Debug.Log("회원가입 완료 팝업 OK 버튼 클릭");
        
        // 팝업 숨기기
        if (registerCompletePopup != null)
        {
            registerCompletePopup.SetActive(false);
        }
        
        // 로그인 패널로 이동
        if (uiManager != null)
        {
            uiManager.ShowLoginPanel();
        }
    }

    /// <summary>
    /// 회원가입 완료 팝업을 표시하는 메서드
    /// </summary>
    private void ShowRegisterCompletePopup()
    {
        Debug.Log("회원가입 완료 팝업 표시");
        
        // 피드백 텍스트 숨기기
        if (feedbackText != null)
        {
            feedbackText.gameObject.SetActive(false);
        }
        
        // 회원가입 완료 팝업 표시
        if (registerCompletePopup != null)
        {
            registerCompletePopup.SetActive(true);
        }
        else
        {
            Debug.LogWarning("RegisterCompletePopup이 할당되지 않았습니다! Inspector에서 설정해주세요.");
            // 팝업이 없는 경우 기존 방식으로 처리
            ShowFeedback(false, "회원가입 성공! 로그인 해주세요.");
            StartCoroutine(DelayedLoginPanelShow());
        }
    }

    /// <summary>
    /// 지연 후 로그인 패널을 표시하는 코루틴 (팝업이 없는 경우 대체 방법)
    /// </summary>
    private System.Collections.IEnumerator DelayedLoginPanelShow()
    {
        yield return new WaitForSeconds(2f);
        if (uiManager != null)
        {
            uiManager.ShowLoginPanel();
        }
    }

    /// <summary>
    /// RegisterCompletePopup을 자동으로 찾는 메서드
    /// </summary>
    private void AutoFindRegisterCompletePopup()
    {
        Debug.Log("RegisterCompletePopup을 자동으로 찾는 중...");

        // 1. 씬에서 이름으로 찾기
        GameObject foundPopup = GameObject.Find("RegisterCompletePipup");
        if (foundPopup == null)
        {
            foundPopup = GameObject.Find("RegisterCompletePopup");
        }

        if (foundPopup != null)
        {
            registerCompletePopup = foundPopup;
            Debug.Log($"✅ RegisterCompletePopup 자동 탐지 성공: {foundPopup.name}");

            // Button_OK도 자동으로 찾기
            AutoFindOkButton(foundPopup);
        }
        else
        {
            Debug.LogWarning("⚠️ RegisterCompletePopup을 자동으로 찾지 못했습니다. Inspector에서 수동으로 할당해주세요.");
        }
    }

    /// <summary>
    /// RegisterCompletePopup 내부의 Button_OK를 자동으로 찾는 메서드
    /// </summary>
    private void AutoFindOkButton(GameObject popup)
    {
        if (popup == null) return;

        // Button_OK 이름으로 찾기
        Transform okButtonTransform = popup.transform.Find("Button_OK");
        if (okButtonTransform == null)
        {
            // 재귀적으로 모든 자식에서 찾기
            okButtonTransform = FindChildByName(popup.transform, "Button_OK");
        }

        if (okButtonTransform != null)
        {
            Button okButton = okButtonTransform.GetComponent<Button>();
            if (okButton != null)
            {
                registerCompleteOkButton = okButton;
                Debug.Log($"✅ Button_OK 자동 탐지 성공: {okButtonTransform.name}");
            }
            else
            {
                Debug.LogWarning("⚠️ Button_OK 오브젝트를 찾았지만 Button 컴포넌트가 없습니다.");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ Button_OK를 찾지 못했습니다. Inspector에서 수동으로 할당해주세요.");
        }
    }

    /// <summary>
    /// 재귀적으로 자식 오브젝트를 이름으로 찾는 헬퍼 메서드
    /// </summary>
    private Transform FindChildByName(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name)
            {
                return child;
            }

            // 재귀적으로 자식의 자식들도 검색
            Transform found = FindChildByName(child, name);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private async Task SignupAsync()
    {
        string name = nameInputField.text;
        string email = emailInputField.text;
        string password = passwordInputField.text;

        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowFeedback(true, "모든 항목을 입력해주세요.");
            return;
        }

        signupButton.interactable = false;
        ShowFeedback(false, "회원가입 중...");

        SignupRequestData requestData = new SignupRequestData { name = name, email = email, password = password };
        string jsonBody = JsonConvert.SerializeObject(requestData);

        // 디버그 로그 추가: 어떤 데이터가 보내지는지 확인
        Debug.Log($"회원가입 요청 데이터: {jsonBody}");

        using (UnityWebRequest www = new UnityWebRequest(signupApiUrl, "POST"))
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
                    if (responseJson.Contains("\"errors\""))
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
                            var signupResponse = JsonConvert.DeserializeObject<SignupResponse>(responseJson);
                            ShowFeedback(true, signupResponse.message);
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
                    Debug.LogError($"회원가입 요청 실패: {www.error}");
                    ShowFeedback(true, "회원가입에 실패했습니다. 네트워크를 확인해주세요.");
                }
            }
            else
            {
                string responseJson = www.downloadHandler.text;
                var signupResponse = JsonConvert.DeserializeObject<SignupResponse>(responseJson);
                
                // 회원가입 성공 로직 - RegisterCompletePopup 표시
                ShowRegisterCompletePopup();

                // 입력 필드 초기화
                nameInputField.text = "";
                emailInputField.text = "";
                passwordInputField.text = "";
            }
        }
        signupButton.interactable = true;
    }

    // 피드백 메시지를 보여주는 함수 (수정됨)
    private async void ShowFeedback(bool isError, string message)
    {
        if (isError)
        {
            // 에러 팝업을 활성화하고 메시지를 설정
            if (popupMessageError != null)
            {
                // 자식 오브젝트에서 TMP_Text 컴포넌트를 찾습니다.
                var textComponent = popupMessageError.GetComponentInChildren<TMP_Text>();
                if (textComponent != null)
                {
                    textComponent.text = message;
                }
                popupMessageError.SetActive(true);
            }
            
            // PopupMessageError가 표시될 때 FeedbackText도 함께 표시
            if (feedbackText != null)
            {
                feedbackText.text = message;
                feedbackText.gameObject.SetActive(true);
            }

            // 2초 후 팝업을 비활성화
            await Task.Delay(2000);
            if (popupMessageError != null)
            {
                popupMessageError.SetActive(false);
            }
            if (feedbackText != null)
            {
                feedbackText.gameObject.SetActive(false);
            }
        }
        else
        {
            // 기존 피드백 텍스트를 사용 (회원가입 중, 성공 시)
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
            
            Debug.Log("🔒 회원가입 비밀번호 입력 필드 보안 설정 완료 - 마스킹 문자: *, 한글 입력 차단");
        }
        else
        {
            Debug.LogWarning("⚠️ 회원가입 비밀번호 입력 필드를 찾을 수 없어 보안 설정을 적용할 수 없습니다.");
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
            Debug.Log($"🚫 회원가입 한글 입력 차단: '{addedChar}'");
            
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
        Debug.LogError($"🚫 회원가입 비밀번호 한글 입력 차단: {errorMessage}");
        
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
