using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

/// <summary>
/// 커스텀 체크박스 컴포넌트
/// Toggle_Check_Demo와 같은 구조의 UI를 실제 동작하는 체크박스로 만듭니다.
/// </summary>
public class CustomToggle : MonoBehaviour
{
    [Header("체크박스 상태")]
    [SerializeField] private bool isOn = false;
    
    [Header("UI 요소들")]
    [SerializeField] private GameObject onStateObject;    // On 상태 오브젝트
    [SerializeField] private GameObject offStateObject;   // Off 상태 오브젝트
    [SerializeField] private GameObject checkIcon;        // 체크마크 아이콘
    
    [Header("이벤트")]
    public UnityEvent<bool> OnValueChanged = new UnityEvent<bool>();
    
    [Header("애니메이션 설정")]
    [SerializeField] private bool useAnimation = false; // 기본값을 false로 변경
    [SerializeField] private float animationDuration = 0.2f;
    
    private Button button;
    private bool isAnimating = false;
    
    /// <summary>
    /// 현재 체크박스 상태
    /// </summary>
    public bool IsOn
    {
        get { return isOn; }
        set
        {
            if (isOn != value)
            {
                isOn = value;
                UpdateVisualState();
                OnValueChanged?.Invoke(isOn);
                Debug.Log($"🎮 CustomToggle IsOn 프로퍼티 변경: {isOn}");
            }
        }
    }
    
    private void Awake()
    {
        Debug.Log("🔧 CustomToggle Awake 시작");
        
        // Button 컴포넌트가 없으면 자동으로 추가
        button = GetComponent<Button>();
        if (button == null)
        {
            button = gameObject.AddComponent<Button>();
            Debug.Log("✅ CustomToggle: Button 컴포넌트 자동 추가됨");
        }
        else
        {
            Debug.Log("✅ CustomToggle: 기존 Button 컴포넌트 발견됨");
        }
        
        // 자동으로 UI 요소들 찾기
        AutoFindUIElements();
    }
    
    private void Start()
    {
        Debug.Log("🔧 CustomToggle Start 시작");
        
        // 버튼 클릭 이벤트 연결
        if (button != null)
        {
            button.onClick.AddListener(Toggle);
            Debug.Log("✅ CustomToggle: Button 클릭 이벤트 연결됨");
            
            // Button 설정 확인
            Debug.Log($"🔍 Button 설정 확인:");
            Debug.Log($"  - Interactable: {button.interactable}");
            Debug.Log($"  - Enabled: {button.enabled}");
        }
        else
        {
            Debug.LogError("❌ CustomToggle: Button 컴포넌트를 찾을 수 없습니다!");
        }
        
        // 초기 상태 설정
        UpdateVisualState();
        Debug.Log("🔧 CustomToggle 초기화 완료");
    }
    
    /// <summary>
    /// 자동으로 UI 요소들을 찾아서 할당
    /// </summary>
    private void AutoFindUIElements()
    {
        Debug.Log("🔍 CustomToggle: UI 요소 자동 감지 시작");
        
        if (onStateObject == null)
        {
            Transform onTransform = transform.Find("On");
            if (onTransform != null)
            {
                onStateObject = onTransform.gameObject;
                Debug.Log("✅ On State Object 자동 감지됨");
            }
            else
            {
                Debug.LogWarning("⚠️ On State Object를 찾을 수 없습니다!");
            }
        }
        
        if (offStateObject == null)
        {
            Transform offTransform = transform.Find("Off");
            if (offTransform != null)
            {
                offStateObject = offTransform.gameObject;
                Debug.Log("✅ Off State Object 자동 감지됨");
            }
            else
            {
                Debug.LogWarning("⚠️ Off State Object를 찾을 수 없습니다!");
            }
        }
        
        if (checkIcon == null && onStateObject != null)
        {
            Transform iconTransform = onStateObject.transform.Find("BgBorder/Icon");
            if (iconTransform != null)
            {
                checkIcon = iconTransform.gameObject;
                Debug.Log("✅ Check Icon 자동 감지됨");
            }
            else
            {
                Debug.LogWarning("⚠️ Check Icon을 찾을 수 없습니다!");
            }
        }
        
        Debug.Log($"🔍 UI 요소 최종 상태:");
        Debug.Log($"  - On State Object: {(onStateObject != null ? "✅" : "❌")}");
        Debug.Log($"  - Off State Object: {(offStateObject != null ? "✅" : "❌")}");
        Debug.Log($"  - Check Icon: {(checkIcon != null ? "✅" : "❌")}");
    }
    
    /// <summary>
    /// 체크박스 상태를 토글
    /// </summary>
    public void Toggle()
    {
        Debug.Log("🎮 CustomToggle Toggle() 메서드 호출됨!");
        
        if (isAnimating)
        {
            Debug.Log("⚠️ 애니메이션 중이므로 토글 무시");
            return;
        }
        
        IsOn = !IsOn;
        Debug.Log($"🎮 CustomToggle 상태 변경: {IsOn}");
    }
    
    /// <summary>
    /// 체크박스 상태를 설정
    /// </summary>
    /// <param name="value">설정할 상태</param>
    public void SetIsOn(bool value)
    {
        Debug.Log($"🎮 CustomToggle SetIsOn() 호출: {value}");
        IsOn = value;
    }
    
    /// <summary>
    /// 시각적 상태를 업데이트
    /// </summary>
    private void UpdateVisualState()
    {
        Debug.Log($"🎮 CustomToggle UpdateVisualState() 호출: isOn={isOn}");
        
        if (isAnimating) 
        {
            Debug.Log("⚠️ 애니메이션 중이므로 시각적 업데이트 무시");
            return;
        }
        
        if (useAnimation)
        {
            StartCoroutine(AnimateStateChange());
        }
        else
        {
            SetVisualStateImmediate();
        }
    }
    
    /// <summary>
    /// 즉시 시각적 상태 설정
    /// </summary>
    private void SetVisualStateImmediate()
    {
        Debug.Log($"🎮 CustomToggle SetVisualStateImmediate() 호출: isOn={isOn}");
        
        // On/Off 상태 오브젝트 활성화
        if (onStateObject != null)
        {
            onStateObject.SetActive(isOn);
            Debug.Log($"  - On State Object 활성화: {isOn}");
        }
        else
        {
            Debug.LogWarning("⚠️ On State Object가 null입니다!");
        }
        
        if (offStateObject != null)
        {
            offStateObject.SetActive(!isOn);
            Debug.Log($"  - Off State Object 활성화: {!isOn}");
        }
        else
        {
            Debug.LogWarning("⚠️ Off State Object가 null입니다!");
        }
        
        // 체크마크 아이콘 활성화
        if (checkIcon != null)
        {
            checkIcon.SetActive(isOn);
            Debug.Log($"  - Check Icon 활성화: {isOn}");
        }
        else
        {
            Debug.LogWarning("⚠️ Check Icon이 null입니다!");
        }
        
        // 루트 오브젝트는 항상 활성화 유지
        if (gameObject != null)
        {
            gameObject.SetActive(true);
            Debug.Log("✅ 루트 오브젝트 활성화 유지");
        }
    }
    
    /// <summary>
    /// 상태 변경 애니메이션
    /// </summary>
    private System.Collections.IEnumerator AnimateStateChange()
    {
        Debug.Log("🎮 CustomToggle 애니메이션 시작");
        isAnimating = true;
        
        try
        {
            float elapsedTime = 0f;
            Vector3 startScale = isOn ? Vector3.zero : Vector3.one;
            Vector3 endScale = isOn ? Vector3.one : Vector3.zero;
            
            // 애니메이션 대상 오브젝트
            GameObject targetObject = isOn ? onStateObject : offStateObject;
            
            if (targetObject != null)
            {
                targetObject.SetActive(true);
                targetObject.transform.localScale = startScale;
                
                while (elapsedTime < animationDuration)
                {
                    elapsedTime += Time.deltaTime;
                    float progress = elapsedTime / animationDuration;
                    progress = Mathf.SmoothStep(0f, 1f, progress);
                    
                    targetObject.transform.localScale = Vector3.Lerp(startScale, endScale, progress);
                    
                    yield return null;
                }
                
                targetObject.transform.localScale = endScale;
                
                // 애니메이션 완료 후 상태 정리
                if (!isOn && offStateObject != null)
                {
                    offStateObject.SetActive(false);
                }
            }
            
            // 체크마크 아이콘 상태 설정
            if (checkIcon != null)
            {
                checkIcon.SetActive(isOn);
            }
        }
        finally
        {
            isAnimating = false;
            Debug.Log("🎮 CustomToggle 애니메이션 완료");
        }
    }
    
    /// <summary>
    /// 애니메이션 상태 강제 리셋 (디버깅용)
    /// </summary>
    public void ForceResetAnimation()
    {
        isAnimating = false;
        Debug.Log("🔧 애니메이션 상태 강제 리셋됨");
    }
    
    /// <summary>
    /// UI 요소 상태 확인 (디버깅용)
    /// </summary>
    public void CheckUIElements()
    {
        Debug.Log("🔍 UI 요소 상태 확인:");
        Debug.Log($"  - On State Object: {(onStateObject != null ? "✅" : "❌")}");
        Debug.Log($"  - Off State Object: {(offStateObject != null ? "✅" : "❌")}");
        Debug.Log($"  - Check Icon: {(checkIcon != null ? "✅" : "❌")}");
        Debug.Log($"  - isAnimating: {isAnimating}");
        Debug.Log($"  - isOn: {isOn}");
    }
    
    /// <summary>
    /// 에디터에서 상태 변경 시 즉시 반영
    /// </summary>
    private void OnValidate()
    {
        if (Application.isPlaying) return;
        
        UpdateVisualState();
    }
    
    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(Toggle);
        }
    }
}