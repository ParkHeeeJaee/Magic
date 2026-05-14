using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingOverlay : MonoBehaviour
{
    public static LoadingOverlay Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("UI References")]
    [SerializeField] GameObject root;
    [SerializeField] private CanvasGroup group;
    [SerializeField] Canvas overlayCanvas;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] int baseOrder = 1000;

    [Header("Fade")]
    [SerializeField] private float fadeSeconds = 0.15f;
    
    [Header("Settings Panel")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button settingsConfirmButton;
    [SerializeField] private Button settingsCancelButton;

    void Awake()
    {
        var all = FindObjectsByType<LoadingOverlay>(FindObjectsSortMode.None);
        foreach (var x in all)
        {
            if (x != this && x.gameObject.scene.name == "DontDestroyOnLoad")
            {
                // DDOL�� �̹� ����ִ� �� ������ �̹� ��ü�� ��� ����
                DestroyImmediate(gameObject); // �� ������ ���(Destroy) ��� ��� ����
                return;
            }
        }
        if (Instance != null && Instance != this) { DestroyImmediate(gameObject); return; }
        Instance = this;

        DontDestroyOnLoad(gameObject); // ��Ʈ ������Ʈ���� ��ȿ

        // ���� �ڵ� ����
        if (!overlayCanvas) overlayCanvas = GetComponentInChildren<Canvas>(true);
        if (!group) group = GetComponentInChildren<CanvasGroup>(true);
        if (!root) root = group ? group.gameObject : gameObject;

        // ���� �� �� ���� ����
        ApplyTopmostSorting();

        root.SetActive(false);
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        Hide(true);
        
        // Settings 패널 초기화
        InitializeSettingsPanel();
        
        Debug.Log($"[Overlay] {(name)} id={GetInstanceID()} SHOW/HIDE caller={UnityEngine.StackTraceUtility.ExtractStackTrace()}");
    }

    // --- Public API ---
    public static void Show(string message = "�ε� �ߡ�")
    {
        if (Instance == null) return;
        Debug.Log($"[Overlay] Show: {message}\n{System.Environment.StackTrace}");
        Instance.InternalShow(message);
    }
    public static void Hide(bool instant = false)
    {
        if (Instance == null) return;
        Debug.Log($"[Overlay] Hide(instant={instant})\n{System.Environment.StackTrace}");
        Instance.InternalHide(instant);
    }
    public static void SetMessage(string message)
    {
        if (Instance?.statusText) Instance.statusText.text = message;
    }

    // --- Impl ---
    void InternalShow(string msg)
    {
        if (statusText) statusText.text = msg;

        if (!root.activeSelf) root.SetActive(true);
        if (group) { group.alpha = Mathf.Max(group.alpha, 0f); group.blocksRaycasts = true; group.interactable = true; }

        Set(true);
        StopAllCoroutines();
        StartCoroutine(FadeTo(1f));
    }

    void InternalHide(bool instant)
    {
        StopAllCoroutines();
        if (instant)
        {
            if (group)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
            if (root.activeSelf) root.SetActive(false);
            Set(false);
        }
        else
        {
            StartCoroutine(FadeTo(0f, deactivateOnEnd: true));
        }
    }

    System.Collections.IEnumerator FadeTo(float target, bool deactivateOnEnd = false)
    {
        if (!group) yield break;

        float start = group.alpha;
        float t = 0f;

        // ���̵��� �� ���� ��� �Է� ���� �մϴ� (�� UI Ŭ�� ����) :contentReference[oaicite:2]{index=2}
        if (target > 0f) { group.blocksRaycasts = true; group.interactable = true; }

        while (t < fadeSeconds)
        {
            t += Time.unscaledDeltaTime; // timescale�� ������ ���̵� :contentReference[oaicite:3]{index=3}
            group.alpha = Mathf.Lerp(start, target, t / fadeSeconds);
            yield return null;
        }
        group.alpha = target;

        bool visible = group.alpha > 0f;
        group.blocksRaycasts = visible;
        group.interactable = visible;

        if (!visible)
        {
            if (deactivateOnEnd && root.activeSelf) root.SetActive(false);
            Set(false); // ������ ����� �ڿ��� ���� �Է� ����
        }
    }

    void ApplyTopmostSorting()
    {
        if (!overlayCanvas) return;

        // �׻� Overlay + ��ü ���� ���
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;   // Overlay�� ���� ���� :contentReference[oaicite:5]{index=5}
        overlayCanvas.overrideSorting = true;                       // �θ�/�ٸ� Canvas ���� ���� :contentReference[oaicite:6]{index=6}
        overlayCanvas.sortingOrder = baseOrder;                     // ����� ū ��(�ִ� 32767)
    }

    static void Set(bool open)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        if (open)
        { // ���� ���� UI �Է��� ���� Ŀ�� ����
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    
    void Update()
    {
        // ESC키 입력 처리 - LoadingOverlay가 활성화되어 있을 때만 동작
        if (IsOpen && overlayCanvas != null && overlayCanvas.gameObject.activeInHierarchy)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ToggleSettingsPanel();
            }
        }
    }
    
    /// <summary>
    /// Settings 패널 초기화
    /// </summary>
    private void InitializeSettingsPanel()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
        
        // Settings 패널 버튼 이벤트 연결
        if (settingsConfirmButton != null)
        {
            settingsConfirmButton.onClick.RemoveAllListeners();
            settingsConfirmButton.onClick.AddListener(OnSettingsConfirmClicked);
        }
        
        if (settingsCancelButton != null)
        {
            settingsCancelButton.onClick.RemoveAllListeners();
            settingsCancelButton.onClick.AddListener(OnSettingsCancelClicked);
        }
    }
    
    /// <summary>
    /// Settings 패널 토글
    /// </summary>
    private void ToggleSettingsPanel()
    {
        if (settingsPanel == null) return;
        
        bool isActive = settingsPanel.activeInHierarchy;
        settingsPanel.SetActive(!isActive);
        
        Debug.Log($"[Overlay] Settings 패널 {(isActive ? "닫힘" : "열림")}");
    }
    
    /// <summary>
    /// Settings 패널 확인 버튼 클릭
    /// </summary>
    private void OnSettingsConfirmClicked()
    {
        Debug.Log("[Overlay] Settings 패널 확인 버튼 클릭 - 로비로 이동");
        
        // Settings 패널 닫기
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
        
        // 게임씬의 Settings 패널과 동일한 방식으로 로비 이동
        // SceneReturnHelper를 사용하여 안전한 씬 전환
        CoroutineHost.StartTask(SceneReturnHelper.ReturnToLobby("LobbyScene"));
    }
    
    /// <summary>
    /// Settings 패널 취소 버튼 클릭
    /// </summary>
    private void OnSettingsCancelClicked()
    {
        Debug.Log("[Overlay] Settings 패널 취소 버튼 클릭");
        
        // Settings 패널 닫기
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }
}