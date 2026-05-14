using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class LoginUIManager : MonoBehaviour
{
    // 인스펙터 창에서 LoginPanel과 SignUpPanel 게임 오브젝트를 연결해주세요.
    public GameObject loginPanel;
    public GameObject signUpPanel;

    // 입력값 유효성 검사를 위한 변수들입니다.
    public TMP_InputField idInputField;
    public TMP_InputField passwordInputField;
    public TextMeshProUGUI warningText;

    // --- 종료 확인 패널 관련 추가 ---
    // 인스펙터 창에서 QuitConfirmPanel 게임 오브젝트를 연결해주세요.
    public GameObject quitConfirmPanel;
    // ---------------------------------

    // 게임 시작 시 로그인 패널만 보이도록 설정합니다.
    void Start()
    {
        ShowLoginPanel();
        if (warningText != null)
        {
            warningText.gameObject.SetActive(false);
        }
        // --- 종료 확인 패널 관련 추가 ---
        // 시작할 때 종료 확인 패널은 확실히 닫아둡니다.
        if (quitConfirmPanel != null)
        {
            quitConfirmPanel.SetActive(false);
        }
        // ---------------------------------
    }

    // --- ESC 키 입력 처리 ---
    // 매 프레임마다 키 입력을 확인합니다.
    void Update()
    {
        // 'Esc' 키가 눌렸는지 확인합니다.
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapeKey();
        }
    }
    // ---------------------------------


    // (기존의 OnClick_SignUpButton, OnClick_BackButton, OnClick_LoginButton 함수들은 여기에 그대로 위치)
    #region 기존 함수들
    public void OnClick_SignUpButton()
    {
        ShowSignUpPanel();
    }
    public void OnClick_BackButton()
    {
        ShowLoginPanel();
    }
    public void OnClick_LoginButton()
    {
        string id = idInputField.text;
        string password = passwordInputField.text;

        if (string.IsNullOrEmpty(id))
        {
            ShowWarning("Please enter your ID.");
            return;
        }

        if (string.IsNullOrEmpty(password))
        {
            ShowWarning("Please enter your password.");
            return;
        }

        if (warningText != null) warningText.gameObject.SetActive(false);
        Debug.Log("Login attempt: " + id);
    }
    private void ShowLoginPanel()
    {
        loginPanel.SetActive(true);
        signUpPanel.SetActive(false);
    }
    private void ShowSignUpPanel()
    {
        loginPanel.SetActive(false);
        signUpPanel.SetActive(true);
    }
    private void ShowWarning(string message)
    {
        if (warningText == null) return;
        warningText.text = message;
        warningText.gameObject.SetActive(true);
    }
    #endregion


    // --- 종료 확인 패널 관련 추가 ---
    // X 버튼 클릭 시 종료 확인 패널을 활성화하는 함수입니다.
    public void OnClick_OpenQuitPanel()
    {
        if (quitConfirmPanel != null)
        {
            quitConfirmPanel.SetActive(true);
        }
    }

    // 종료 확인 패널의 '예' 버튼에 연결할 함수입니다.
    public void OnClick_QuitYes()
    {
        Debug.Log("게임을 종료합니다.");
        Application.Quit(); // 빌드된 게임(.exe)을 종료합니다.

        // 유니티 에디터에서 테스트할 때 플레이 모드를 중지시키려면 아래 코드의 주석을 푸세요.
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

    // 종료 확인 패널의 '아니오' 버튼에 연결할 함수입니다.
    public void OnClick_QuitNo()
    {
        // 종료 확인 패널을 비활성화합니다.
        if (quitConfirmPanel != null)
        {
            quitConfirmPanel.SetActive(false);
        }
    }

    // ESC 키 입력을 처리하는 함수입니다.
    private void HandleEscapeKey()
    {
        // 종료 확인 패널이 활성화되어 있으면 닫기
        if (quitConfirmPanel != null && quitConfirmPanel.activeInHierarchy)
        {
            quitConfirmPanel.SetActive(false);
            return;
        }

        // 회원가입 패널이 활성화되어 있으면 로그인 패널로 돌아가기
        if (signUpPanel != null && signUpPanel.activeInHierarchy)
        {
            ShowLoginPanel();
            return;
        }

        // 로그인 패널이 활성화되어 있으면 패널 닫기 (TitleManager의 로그인 선택 패널로 돌아가기)
        if (loginPanel != null && loginPanel.activeInHierarchy)
        {
            CloseLoginPanel();
            return;
        }
    }

    // 로그인 패널을 닫고 이전 화면으로 돌아가는 함수
    private void CloseLoginPanel()
    {
        // TitleManager를 찾아서 로그인 선택 패널로 돌아가기
        TitleManager titleManager = FindFirstObjectByType<TitleManager>();
        if (titleManager != null)
        {
            titleManager.OnPanelChange("loginSelectPanel");
        }
        else
        {
            // TitleManager가 없으면 기본적으로 로그인 패널만 비활성화
            loginPanel.SetActive(false);
        }
    }

    // 종료 확인 패널을 토글하는 함수입니다. (기존 기능 유지)
    private void ToggleQuitPanel()
    {
        if (quitConfirmPanel != null)
        {
            quitConfirmPanel.SetActive(!quitConfirmPanel.activeInHierarchy);
        }
    }
    // ---------------------------------
}