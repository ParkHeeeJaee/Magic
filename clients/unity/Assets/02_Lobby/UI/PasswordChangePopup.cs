using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.Networking;
using Newtonsoft.Json;
using System.Text;

/// <summary>
/// 비밀번호 변경 요청 데이터 클래스
/// </summary>
[System.Serializable]
public class PasswordChangeRequest
{
    public string password;
    public string CurrentPassword;
}

/// <summary>
/// 에러 응답 데이터 클래스
/// </summary>
[System.Serializable]
public class PasswordErrorResponse
{
    public bool success;
    public string message;
}

/// <summary>
/// 비밀번호 변경 팝업 관리 스크립트
/// </summary>
public class PasswordChangePopup : MonoBehaviour
{
    [Header("UI 요소")]
    [Tooltip("새 비밀번호 입력 필드")]
    public TMP_InputField newPasswordInputField;
    
    [Tooltip("현재 비밀번호 입력 필드")]
    public TMP_InputField currentPasswordInputField;
    
    [Tooltip("변경 버튼")]
    public Button changeButton;
    
    [Tooltip("취소/닫기 버튼")]
    public Button cancelButton;
    
    [Header("팝업 참조")]
    [Tooltip("에러 메시지 팝업")]
    public GameObject messageErrorPopup;
    
    [Tooltip("에러 메시지 텍스트")]
    public TextMeshProUGUI messageErrorText;
    
    [Tooltip("사용자 정보 변경 성공 팝업")]
    public GameObject changeUserinfoSuccessPopup;
    
    [Tooltip("성공 팝업의 OK 버튼")]
    public Button successPopupOkButton;
    
    [Header("설정")]
    [Tooltip("API 설정")]
    public ApiConfig apiConfig;
    
    private string userUpdateApiUrl;
    
    private void Awake()
    {
        // ApiConfig 로드
        if (apiConfig == null)
        {
            apiConfig = Resources.Load<ApiConfig>("ApiConfig");
        }
        
        if (apiConfig != null)
        {
            userUpdateApiUrl = apiConfig.apiBaseUrl + apiConfig.userUpdateEndpoint;
        }
        else
        {
            Debug.LogError("ApiConfig를 찾을 수 없습니다!");
            userUpdateApiUrl = "http://localhost:8080/api/user"; // 기본값
        }
        
        // 버튼 이벤트 연결
        if (changeButton != null)
        {
            changeButton.onClick.AddListener(OnChangeButtonClicked);
        }
        
        if (cancelButton != null)
        {
            cancelButton.onClick.AddListener(OnCancelButtonClicked);
        }
        
        // 자동으로 UI 요소들 찾기
        AutoFindUIElements();
        
        // 비밀번호 필드 보안 설정
        SetupPasswordFields();
    }
    
    /// <summary>
    /// UI 요소들을 자동으로 찾는 메서드
    /// </summary>
    private void AutoFindUIElements()
    {
        // 새 비밀번호 입력 필드 찾기
        if (newPasswordInputField == null)
        {
            TMP_InputField[] inputFields = GetComponentsInChildren<TMP_InputField>();
            foreach (var field in inputFields)
            {
                if (field.name.ToLower().Contains("new") && field.name.ToLower().Contains("password") ||
                    field.placeholder?.GetComponent<TextMeshProUGUI>()?.text.Contains("새 비밀번호") == true ||
                    field.placeholder?.GetComponent<TextMeshProUGUI>()?.text.Contains("새비밀번호") == true)
                {
                    newPasswordInputField = field;
                    break;
                }
            }
        }
        
        // 현재 비밀번호 입력 필드 찾기
        if (currentPasswordInputField == null)
        {
            TMP_InputField[] inputFields = GetComponentsInChildren<TMP_InputField>();
            foreach (var field in inputFields)
            {
                if ((field.name.ToLower().Contains("current") && field.name.ToLower().Contains("password")) ||
                    field.placeholder?.GetComponent<TextMeshProUGUI>()?.text.Contains("현재 비밀번호") == true ||
                    field.placeholder?.GetComponent<TextMeshProUGUI>()?.text.Contains("기존 비밀번호") == true)
                {
                    currentPasswordInputField = field;
                    break;
                }
            }
        }
        
        // 변경 버튼 찾기
        if (changeButton == null)
        {
            Button[] buttons = GetComponentsInChildren<Button>();
            foreach (var btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    string text = btnText.text.ToLower();
                    if (text.Contains("변경") || text.Contains("change") || text.Contains("확인"))
                    {
                        changeButton = btn;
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
        
        // ChangeUserinfoSuccessPopup 찾기
        if (changeUserinfoSuccessPopup == null)
        {
            GameObject successPopup = GameObject.Find("ChangeUserinfoSuccesPopup");
            if (successPopup == null)
            {
                successPopup = GameObject.Find("ChangeUserinfoSuccessPopup");
            }
            if (successPopup == null)
            {
                successPopup = GameObject.Find("UserInfoChangeSuccessPopup");
            }
            
            if (successPopup != null)
            {
                changeUserinfoSuccessPopup = successPopup;
                
                // 성공 팝업의 OK 버튼도 자동으로 찾기
                AutoFindSuccessPopupOkButton(successPopup);
            }
        }
    }
    
    /// <summary>
    /// 비밀번호 입력 필드들 보안 설정
    /// </summary>
    private void SetupPasswordFields()
    {
        // 새 비밀번호 필드 설정
        if (newPasswordInputField != null)
        {
            SetupPasswordField(newPasswordInputField, "새 비밀번호");
        }
        else
        {
            Debug.LogWarning("⚠️ 새 비밀번호 입력 필드를 찾을 수 없어 보안 설정을 적용할 수 없습니다.");
        }
        
        // 현재 비밀번호 필드 설정
        if (currentPasswordInputField != null)
        {
            SetupPasswordField(currentPasswordInputField, "현재 비밀번호");
        }
        else
        {
            Debug.LogWarning("⚠️ 현재 비밀번호 입력 필드를 찾을 수 없어 보안 설정을 적용할 수 없습니다.");
        }
    }
    
    /// <summary>
    /// 개별 비밀번호 필드 보안 설정
    /// </summary>
    /// <param name="passwordField">설정할 비밀번호 필드</param>
    /// <param name="fieldName">필드 이름 (로그용)</param>
    private void SetupPasswordField(TMP_InputField passwordField, string fieldName)
    {
        // Content Type을 Password로 설정하여 * 문자로 마스킹
        passwordField.contentType = TMP_InputField.ContentType.Password;
        
        // 추가 보안 설정
        passwordField.asteriskChar = '*';  // 마스킹 문자 설정
        passwordField.inputType = TMP_InputField.InputType.Password;  // 입력 타입 설정
        
        // 한글 입력 차단 설정
        passwordField.keyboardType = TouchScreenKeyboardType.ASCIICapable;  // ASCII 문자만 허용
        passwordField.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;  // 영문, 숫자만 허용
        
        // 입력 문자 검증 이벤트 추가
        passwordField.onValidateInput += ValidatePasswordInput;
        
        Debug.Log($"🔒 {fieldName} 입력 필드 보안 설정 완료 - 마스킹 문자: *, 한글 입력 차단");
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
            Debug.Log($"🚫 비밀번호 변경 한글 입력 차단: '{addedChar}'");
            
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
        
        // 1. MessageErrorPopup 표시
        if (messageErrorPopup != null)
        {
            if (messageErrorText != null)
            {
                messageErrorText.text = errorMessage;
            }
            messageErrorPopup.SetActive(true);
        }
        else
        {
            Debug.LogWarning("⚠️ MessageErrorPopup이 할당되지 않았습니다.");
        }
        
        // 2. 콘솔에 에러 로그 출력
        Debug.LogError($"🚫 비밀번호 변경 한글 입력 차단: {errorMessage}");
        
        // 3초 후 자동으로 숨김
        StartCoroutine(HideKoreanInputErrorAfterDelay(3f));
    }
    
    /// <summary>
    /// 지정된 시간 후 한글 입력 에러 메시지를 숨기는 코루틴
    /// </summary>
    /// <param name="delay">지연 시간 (초)</param>
    private IEnumerator HideKoreanInputErrorAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (messageErrorPopup != null)
        {
            messageErrorPopup.SetActive(false);
        }
    }
    
    /// <summary>
    /// 성공 팝업의 OK 버튼을 자동으로 찾는 메서드
    /// </summary>
    /// <param name="successPopup">성공 팝업 게임오브젝트</param>
    private void AutoFindSuccessPopupOkButton(GameObject successPopup)
    {
        if (successPopup == null) 
        {
            Debug.LogError("❌ 성공 팝업이 null입니다!");
            return;
        }
        
        Debug.Log($"🔍 성공 팝업에서 OK 버튼 찾기 시작: {successPopup.name}");
        
        Button foundButton = null;
        
        // 방법 1: Button_OK 이름으로 찾기
        Transform okButtonTransform = successPopup.transform.Find("Button_OK");
        if (okButtonTransform == null)
        {
            // 재귀적으로 모든 자식에서 찾기
            okButtonTransform = FindChildByName(successPopup.transform, "Button_OK");
        }
        
        if (okButtonTransform != null)
        {
            foundButton = okButtonTransform.GetComponent<Button>();
            Debug.Log($"🔍 방법 1 성공: Button_OK 이름으로 찾음 - {okButtonTransform.name}");
        }
        
        // 방법 2: OK, 확인 등의 텍스트를 가진 버튼 찾기
        if (foundButton == null)
        {
            Button[] buttons = successPopup.GetComponentsInChildren<Button>(true); // 비활성화된 버튼도 포함
            Debug.Log($"🔍 성공 팝업 내 총 버튼 개수: {buttons.Length}");
            
            foreach (var btn in buttons)
            {
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                string text = btnText != null ? btnText.text : "";
                Debug.Log($"🔍 버튼 검사: 이름={btn.name}, 텍스트='{text}', 활성화={btn.gameObject.activeInHierarchy}");
                
                if (btnText != null)
                {
                    string lowerText = text.ToLower();
                    if (lowerText.Contains("ok") || lowerText.Contains("확인") || lowerText.Contains("닫기") || 
                        lowerText.Contains("close") || lowerText.Contains("완료"))
                    {
                        foundButton = btn;
                        Debug.Log($"🔍 방법 2 성공: 텍스트로 찾음 - {btn.name} (텍스트: {text})");
                        break;
                    }
                }
            }
        }
        
        // 방법 3: 첫 번째 버튼을 OK 버튼으로 간주 (최후의 수단)
        if (foundButton == null)
        {
            Button[] buttons = successPopup.GetComponentsInChildren<Button>(true);
            if (buttons.Length > 0)
            {
                foundButton = buttons[0];
                Debug.Log($"🔍 방법 3 사용: 첫 번째 버튼을 OK 버튼으로 간주 - {foundButton.name}");
            }
        }
        
        if (foundButton != null)
        {
            successPopupOkButton = foundButton;
            // OK 버튼 이벤트 연결
            foundButton.onClick.RemoveAllListeners(); // 기존 리스너 제거
            foundButton.onClick.AddListener(OnSuccessPopupOkClicked);
            Debug.Log($"✅ 성공 팝업 OK 버튼 연결 완료: {foundButton.name}");
            Debug.Log($"✅ 버튼 상태 - 활성화: {foundButton.gameObject.activeInHierarchy}, 상호작용: {foundButton.interactable}");
        }
        else
        {
            Debug.LogError("❌ 성공 팝업에서 OK 버튼을 찾을 수 없습니다!");
        }
    }
    
    /// <summary>
    /// 재귀적으로 자식 오브젝트를 이름으로 찾는 메서드
    /// </summary>
    /// <param name="parent">부모 Transform</param>
    /// <param name="name">찾을 이름</param>
    /// <returns>찾은 Transform (없으면 null)</returns>
    private Transform FindChildByName(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
            {
                return child;
            }
            
            Transform found = FindChildByName(child, name);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }
    
    /// <summary>
    /// 변경 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnChangeButtonClicked()
    {
        Debug.Log("🔐 비밀번호 변경 버튼 클릭");
        
        // 입력 값 검증
        if (!ValidateInput())
        {
            return;
        }
        
        // API 요청 시작
        StartCoroutine(SendPasswordChangeRequest());
    }
    
    /// <summary>
    /// 취소 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnCancelButtonClicked()
    {
        Debug.Log("🔐 비밀번호 변경 취소 버튼 클릭");
        
        // 입력 필드 초기화
        if (newPasswordInputField != null) newPasswordInputField.text = "";
        if (currentPasswordInputField != null) currentPasswordInputField.text = "";
        
        // 성공 팝업이 열려있다면 먼저 닫기
        if (changeUserinfoSuccessPopup != null && changeUserinfoSuccessPopup.activeInHierarchy)
        {
            changeUserinfoSuccessPopup.SetActive(false);
            Debug.Log("🔐 성공 팝업도 함께 닫기");
        }
        
        // PasswordChangePopup 닫기
        gameObject.SetActive(false);
    }
    
    /// <summary>
    /// 성공 팝업의 OK 버튼 클릭 이벤트 핸들러
    /// </summary>
    private void OnSuccessPopupOkClicked()
    {
        Debug.Log("🎯 === 성공 팝업 OK 버튼 클릭 이벤트 시작 ===");
        Debug.Log("✅ 비밀번호 변경 성공 팝업 OK 버튼 클릭됨!");
        
        // 성공 팝업 닫기
        if (changeUserinfoSuccessPopup != null)
        {
            Debug.Log($"🔄 성공 팝업 닫기 시도: {changeUserinfoSuccessPopup.name}");
            changeUserinfoSuccessPopup.SetActive(false);
            Debug.Log("✅ 성공 팝업 닫기 완료");
        }
        else
        {
            Debug.LogError("❌ changeUserinfoSuccessPopup이 null입니다!");
        }
        
        // PasswordChangePopup도 함께 닫기
        Debug.Log("🔄 PasswordChangePopup도 함께 닫기");
        gameObject.SetActive(false);
        
        Debug.Log("🎯 === 성공 팝업 OK 버튼 클릭 이벤트 완료 ===");
    }
    
    /// <summary>
    /// 입력 값 검증
    /// </summary>
    /// <returns>검증 성공 여부</returns>
    private bool ValidateInput()
    {
        // 새 비밀번호 필드 검증
        if (newPasswordInputField == null || string.IsNullOrEmpty(newPasswordInputField.text.Trim()))
        {
            ShowErrorMessage("새 비밀번호를 입력해주세요.");
            return false;
        }
        
        // 현재 비밀번호 필드 검증
        if (currentPasswordInputField == null || string.IsNullOrEmpty(currentPasswordInputField.text.Trim()))
        {
            ShowErrorMessage("현재 비밀번호를 입력해주세요.");
            return false;
        }
        
        // 새 비밀번호 길이 검증 (예: 8자 이상)
        string newPassword = newPasswordInputField.text.Trim();
        if (newPassword.Length < 8)
        {
            ShowErrorMessage("새 비밀번호는 8자 이상 입력해주세요.");
            return false;
        }
        
        // 새 비밀번호와 현재 비밀번호가 같은지 확인
        string currentPassword = currentPasswordInputField.text.Trim();
        if (newPassword == currentPassword)
        {
            ShowErrorMessage("새 비밀번호는 현재 비밀번호와 달라야 합니다.");
            return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// 비밀번호 변경 API 요청 전송
    /// </summary>
    /// <returns></returns>
    private IEnumerator SendPasswordChangeRequest()
    {
        Debug.Log("🔐 비밀번호 변경 API 요청 시작");
        
        // 토큰 확인
        string accessToken = AuthManager.Instance?.AccessToken;
        if (string.IsNullOrEmpty(accessToken))
        {
            ShowErrorMessage("로그인이 필요합니다.");
            yield break;
        }
        
        // 요청 데이터 생성
        PasswordChangeRequest requestData = new PasswordChangeRequest
        {
            password = newPasswordInputField.text.Trim(),
            CurrentPassword = currentPasswordInputField.text.Trim()
        };
        
        string jsonData = JsonConvert.SerializeObject(requestData);
        Debug.Log($"🔐 요청 데이터: {jsonData}");
        
        // UnityWebRequest 생성
        using (UnityWebRequest request = new UnityWebRequest(userUpdateApiUrl, "PUT"))
        {
            // 헤더 설정
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
            request.SetRequestHeader("Content-Type", "application/json");
            
            // 바디 설정
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            
            // 요청 전송
            yield return request.SendWebRequest();
            
            // 응답 처리
            if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200)
            {
                Debug.Log("🔐 비밀번호 변경 성공!");
                OnPasswordChangeSuccess();
            }
            else
            {
                Debug.LogError($"🔐 비밀번호 변경 실패: {request.responseCode} - {request.error}");
                
                string errorMessage = "비밀번호 변경에 실패했습니다.";
                
                // 서버 응답에서 에러 메시지 추출 시도
                if (!string.IsNullOrEmpty(request.downloadHandler.text))
                {
                    try
                    {
                        var errorResponse = JsonConvert.DeserializeObject<PasswordErrorResponse>(request.downloadHandler.text);
                        if (!string.IsNullOrEmpty(errorResponse?.message))
                        {
                            errorMessage = errorResponse.message;
                        }
                    }
                    catch
                    {
                        // JSON 파싱 실패 시 기본 메시지 사용
                    }
                }
                
                ShowErrorMessage(errorMessage);
            }
        }
    }
    
    /// <summary>
    /// 비밀번호 변경 성공 처리
    /// </summary>
    private void OnPasswordChangeSuccess()
    {
        Debug.Log("🔐 비밀번호 변경 성공 처리");
        
        // 입력 필드 초기화
        if (newPasswordInputField != null) newPasswordInputField.text = "";
        if (currentPasswordInputField != null) currentPasswordInputField.text = "";
        
        // 성공 팝업 표시 (PasswordChangePopup은 열린 상태로 유지)
        ShowSuccessPopup();
        
        Debug.Log("🔐 비밀번호 변경 완료 - PasswordChangePopup은 열린 상태로 유지됨");
    }
    
    /// <summary>
    /// 에러 메시지 표시
    /// </summary>
    /// <param name="message">표시할 에러 메시지</param>
    private void ShowErrorMessage(string message)
    {
        Debug.LogWarning($"🔐 에러 메시지: {message}");
        
        if (messageErrorPopup != null)
        {
            // 에러 메시지 텍스트 설정
            if (messageErrorText != null)
            {
                messageErrorText.text = message;
            }
            
            // 에러 팝업 표시
            messageErrorPopup.SetActive(true);
            
            // 3초 후 자동으로 숨김
            StartCoroutine(HideErrorMessageAfterDelay(3f));
        }
        else
        {
            Debug.LogError("MessageError 팝업을 찾을 수 없습니다!");
        }
    }
    
    /// <summary>
    /// 성공 팝업 표시
    /// </summary>
    private void ShowSuccessPopup()
    {
        Debug.Log("🔐 성공 팝업 표시");
        
        if (changeUserinfoSuccessPopup != null)
        {
            // 팝업을 먼저 활성화
            changeUserinfoSuccessPopup.SetActive(true);
            
            // 팝업이 활성화된 후 OK 버튼을 강제로 다시 찾고 연결
            StartCoroutine(SetupSuccessPopupAfterActivation());
        }
        else
        {
            Debug.LogWarning("ChangeUserinfoSuccessPopup을 찾을 수 없습니다!");
            // 대안으로 콘솔에 성공 메시지 출력
            Debug.Log("✅ 비밀번호가 성공적으로 변경되었습니다!");
        }
    }
    
    /// <summary>
    /// 성공 팝업 활성화 후 OK 버튼 설정
    /// </summary>
    private System.Collections.IEnumerator SetupSuccessPopupAfterActivation()
    {
        // 한 프레임 대기 (팝업이 완전히 활성화될 때까지)
        yield return null;
        
        Debug.Log("🔍 성공 팝업 OK 버튼 재탐지 시작");
        
        // OK 버튼을 강제로 다시 찾기
        AutoFindSuccessPopupOkButton(changeUserinfoSuccessPopup);
        
        // 추가 디버그 정보
        if (successPopupOkButton != null)
        {
            Debug.Log($"✅ OK 버튼 찾음: {successPopupOkButton.name}");
            Debug.Log($"✅ OK 버튼 활성화 상태: {successPopupOkButton.gameObject.activeInHierarchy}");
            Debug.Log($"✅ OK 버튼 상호작용 가능: {successPopupOkButton.interactable}");
        }
        else
        {
            Debug.LogError("❌ OK 버튼을 찾을 수 없습니다!");
            
            // 성공 팝업 내의 모든 버튼 출력
            Button[] allButtons = changeUserinfoSuccessPopup.GetComponentsInChildren<Button>(true);
            Debug.Log($"🔍 성공 팝업 내 총 버튼 개수: {allButtons.Length}");
            
            for (int i = 0; i < allButtons.Length; i++)
            {
                Button btn = allButtons[i];
                TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                string text = btnText != null ? btnText.text : "텍스트 없음";
                Debug.Log($"🔍 버튼 {i}: 이름={btn.name}, 텍스트={text}, 활성화={btn.gameObject.activeInHierarchy}");
            }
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
        // 입력 필드 초기화
        if (newPasswordInputField != null) newPasswordInputField.text = "";
        if (currentPasswordInputField != null) currentPasswordInputField.text = "";
        
        // 첫 번째 입력 필드에 포커스
        if (newPasswordInputField != null)
        {
            newPasswordInputField.Select();
        }
    }
}
