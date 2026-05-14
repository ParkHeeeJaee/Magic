using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.Networking;
using Newtonsoft.Json;
using System.Text;
using System.Collections.Generic;

public class CharacterSelectManager : MonoBehaviour
{
    [Header("설정")]
    [Tooltip("API 엔드포인트 설정이 담긴 ScriptableObject")]
    [SerializeField] private ApiConfig apiConfig;
    private string _characterApiUrl;

    [Header("UI 요소")]
    public GameObject characterSelectPanel;
    public Button[] characterSelectButtons;
    public Button confirmButton; // ⭐ 확정하기 버튼
    public ScrollRect scrollRect_CharacterSlot; // ⭐ ScrollRect 참조 추가
    
    [Header("캐릭터 상세 팝업")]
    public GameObject[] characterDetailPopups; // ⭐ CharacterDetailPopup 배열 추가
    
    [Header("디버그 설정")]
    [SerializeField] private bool enableDebugLogs = true; // ⭐ 디버그 로그 활성화/비활성화

    [Header("선택 효과 설정")]
    [SerializeField] private float selectedScaleMultiplier = 1.15f;
    [SerializeField] private Color selectedColor = Color.yellow;
    [SerializeField] private Color unselectedColor = Color.white;
    [SerializeField] private float animationDuration = 0.3f;
    [SerializeField] private AnimationCurve scaleAnimationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("관리자 참조")]
    public TitleManager titleManager;

    [Header("LobbyScene 콜백")]
    public System.Action<int> OnCharacterSelectionConfirmed; // LobbyScene에서 사용할 콜백

    private int _stagedCharacterId = 0; // 0은 아무것도 선택되지 않음을 의미
    private Vector3[] _originalScales; // 원본 스케일 저장

    // ⭐ 요청 본문 클래스 정의
    [System.Serializable]
    private class CharacterRequestData
    {
        public int character;
    }

    private void Awake()
    {
        // ApiConfig 초기화 (선택사항)
        if (apiConfig == null)
        {
            Debug.LogWarning("⚠️ ApiConfig가 할당되지 않았습니다. Resources에서 자동으로 로드를 시도합니다.");
            
            // Resources에서 ApiConfig 로드 시도
            ApiConfig resourceApiConfig = Resources.Load<ApiConfig>("ApiConfig");
            if (resourceApiConfig != null)
            {
                apiConfig = resourceApiConfig;
                _characterApiUrl = apiConfig.apiBaseUrl + apiConfig.characterEndpoint;
                Debug.Log($"✅ Resources에서 ApiConfig 로드 성공: {_characterApiUrl}");
            }
            else
            {
                Debug.LogWarning("⚠️ Resources에서도 ApiConfig를 찾을 수 없습니다. API 기능은 사용할 수 없습니다.");
                _characterApiUrl = ""; // 빈 문자열로 설정
            }
        }
        else
        {
            _characterApiUrl = apiConfig.apiBaseUrl + apiConfig.characterEndpoint;
            Debug.Log($"✅ ApiConfig 설정 완료: {_characterApiUrl}");
        }

        // characterSelectButtons 자동 설정 또는 유효성 검사
        if (characterSelectButtons == null || characterSelectButtons.Length == 0)
        {
            Debug.LogWarning("⚠️ characterSelectButtons 배열이 비어있습니다. ScrollRect에서 자동으로 찾아서 설정합니다.");
            AutoFindCharacterButtons();
        }
        
        // 자동 설정 후에도 여전히 비어있다면 에러
        if (characterSelectButtons == null || characterSelectButtons.Length == 0)
        {
            Debug.LogError("❌ characterSelectButtons 배열이 여전히 비어있습니다! ScrollRect를 확인하거나 Inspector에서 수동으로 할당해주세요.");
            return;
        }

        // null 버튼 검사
        for (int i = 0; i < characterSelectButtons.Length; i++)
        {
            if (characterSelectButtons[i] == null)
            {
                Debug.LogError($"❌ characterSelectButtons[{i}]가 null입니다! Inspector에서 확인해주세요.");
                return;
            }
        }

        // 원본 스케일 저장 배열 초기화
        _originalScales = new Vector3[characterSelectButtons.Length];

        // 캐릭터 선택 버튼들에 리스너 추가 및 원본 스케일 저장
        for (int i = 0; i < characterSelectButtons.Length; i++)
        {
            if (characterSelectButtons[i] == null)
            {
                Debug.LogWarning($"⚠️ characterSelectButtons[{i}]가 null입니다. 건너뜁니다.");
                continue;
            }
            
            _originalScales[i] = characterSelectButtons[i].transform.localScale;
            
            // 캐릭터 ID는 1번부터 시작 (배열 인덱스 + 1)
            int characterId = i + 1;
            
            // 클로저 문제를 피하기 위해 로컬 변수 생성
            int finalCharacterId = characterId;
            characterSelectButtons[i].onClick.AddListener(() => StageCharacter(finalCharacterId));
            
            // Button_Info 버튼 찾아서 이벤트 리스너 추가
            SetupCharacterInfoButton(characterSelectButtons[i], characterId);
            
            Debug.Log($"✅ 캐릭터 버튼 등록: {characterSelectButtons[i].name} -> ID {characterId} (배열 인덱스: {i})");
        }

        // 확정 버튼에 리스너 추가 및 초기 비활성화
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(OnConfirmSelection);
            confirmButton.interactable = false;
        }

        // CharacterDetailPopup들의 Button_Quit에 이벤트 리스너 설정
        SetupCharacterDetailPopupQuitButtons();
        
        // 캐릭터 상세 팝업 자동 찾기 (Inspector에서 할당되지 않은 경우)
        AutoFindCharacterDetailPopups();
        
        Debug.Log($"✅ CharacterSelectManager 초기화 완료 - {characterSelectButtons.Length}개 캐릭터 버튼 등록");
    }

    /// <summary>
    /// 캐릭터 상세 팝업들을 자동으로 찾아서 characterDetailPopups 배열에 설정합니다.
    /// </summary>
    private void AutoFindCharacterDetailPopups()
    {
        // 이미 할당된 팝업이 있으면 건너뛰기
        if (characterDetailPopups != null && characterDetailPopups.Length > 0)
        {
            Debug.Log($"✅ characterDetailPopups 이미 할당됨 ({characterDetailPopups.Length}개)");
            return;
        }

        // CharacterSelect 패널에서 팝업들 찾기
        if (characterSelectPanel == null)
        {
            Debug.LogWarning("⚠️ characterSelectPanel이 null이어서 팝업을 찾을 수 없습니다.");
            return;
        }

        // 팝업 패턴으로 GameObject 찾기
        List<GameObject> popupList = new List<GameObject>();
        
        // 다양한 팝업 이름 패턴 지원
        string[] popupPatterns = {
            "CharacterDetailPopup",
            "CharacterDetail",
            "DetailPopup",
            "Popup_Character",
            "CharacterPopup"
        };

        foreach (string pattern in popupPatterns)
        {
            Transform[] allChildren = characterSelectPanel.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in allChildren)
            {
                if (child.name.Contains(pattern) && child.gameObject != characterSelectPanel)
                {
                    popupList.Add(child.gameObject);
                    Debug.Log($"✅ 캐릭터 상세 팝업 발견: {child.name}");
                }
            }
        }

        // 이름으로 정렬하여 일관된 순서 보장
        popupList.Sort((a, b) => string.Compare(a.name, b.name));

        if (popupList.Count > 0)
        {
            characterDetailPopups = popupList.ToArray();
            Debug.Log($"✅ 자동으로 {characterDetailPopups.Length}개의 캐릭터 상세 팝업을 찾았습니다.");
            
            // 팝업 정보 출력
            for (int i = 0; i < characterDetailPopups.Length; i++)
            {
                Debug.Log($"  - 팝업 {i + 1}: {characterDetailPopups[i].name}");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ 캐릭터 상세 팝업을 찾을 수 없습니다. Inspector에서 수동으로 할당해주세요.");
        }
    }

    /// <summary>
    /// ScrollRect에서 자동으로 캐릭터 슬롯 버튼들을 찾아서 characterSelectButtons 배열에 설정합니다.
    /// </summary>
    private void AutoFindCharacterButtons()
    {
        if (scrollRect_CharacterSlot == null)
        {
            Debug.LogError("❌ scrollRect_CharacterSlot이 할당되지 않았습니다! Inspector에서 ScrollRect를 할당해주세요.");
            return;
        }

        // ScrollRect의 Content에서 모든 Button 컴포넌트를 찾습니다
        Button[] allButtons = scrollRect_CharacterSlot.content.GetComponentsInChildren<Button>();
        
        // 캐릭터 슬롯 버튼들을 찾는 다양한 패턴 지원
        List<Button> characterButtons = new List<Button>();
        
        foreach (Button button in allButtons)
        {
            // 다양한 캐릭터 슬롯 버튼 이름 패턴 지원
            if (button.name.Contains("ScrollRect_CharacterSlot") || 
                button.name.Contains("CharacterSlot") ||
                button.name.Contains("Character_") ||
                button.name.Contains("Char_") ||
                button.name.Contains("Slot_"))
            {
                characterButtons.Add(button);
                Debug.Log($"✅ 캐릭터 버튼 발견: {button.name}");
            }
        }

        // UI 계층 구조 순서를 유지 (정렬하지 않음)
        if (characterButtons.Count > 0)
        {
            characterSelectButtons = characterButtons.ToArray();
            Debug.Log($"✅ 자동으로 {characterSelectButtons.Length}개의 캐릭터 버튼을 찾았습니다. (ID는 1번부터 순차적으로 할당됩니다)");
            
            // 추가된 슬롯에 대한 디버그 정보 출력
            for (int i = 0; i < characterSelectButtons.Length; i++)
            {
                Debug.Log($"  - 슬롯 {i + 1}: {characterSelectButtons[i].name} (캐릭터 ID: {i + 1})");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ ScrollRect에서 캐릭터 버튼을 찾을 수 없습니다. 버튼 이름 패턴을 확인해주세요.");
            Debug.LogWarning("⚠️ 지원되는 이름 패턴: 'ScrollRect_CharacterSlot', 'CharacterSlot', 'Character_', 'Char_', 'Slot_'");
        }
    }

    /// <summary>
    /// Button_Info 클릭 시 해당하는 CharacterDetailPopup을 활성화합니다.
    /// </summary>
    /// <param name="characterId">캐릭터 ID (1부터 시작)</param>
    public void OnClick_CharacterInfo(int characterId)
    {
        // 항상 로그 출력 (디버그 로그 설정과 관계없이)
        Debug.Log($"🔍 캐릭터 상세 정보 버튼 클릭: ID {characterId}");
        
        // CharacterDetailPopup 배열 유효성 검사
        if (characterDetailPopups == null || characterDetailPopups.Length == 0)
        {
            Debug.LogWarning("⚠️ characterDetailPopups 배열이 비어있습니다. Inspector에서 CharacterDetailPopup들을 할당해주세요.");
            return;
        }
        
        Debug.Log($"📋 characterDetailPopups 배열 길이: {characterDetailPopups.Length}");
        
        // 캐릭터 ID는 1부터 시작하므로 배열 인덱스는 characterId - 1
        int popupIndex = characterId - 1;
        
        Debug.Log($"🔢 캐릭터 ID {characterId} -> 배열 인덱스 {popupIndex}");
        
        // 캐릭터 ID가 팝업 배열 범위를 초과하는 경우 처리
        if (popupIndex < 0 || popupIndex >= characterDetailPopups.Length)
        {
            Debug.LogWarning($"⚠️ 캐릭터 ID {characterId}에 해당하는 CharacterDetailPopup이 없습니다. (배열 길이: {characterDetailPopups.Length})");
            Debug.LogWarning($"⚠️ 필요한 팝업 인덱스: {popupIndex}, 사용 가능한 인덱스: 0~{characterDetailPopups.Length - 1}");
            
            // 첫 번째 팝업을 대신 표시 (기본 동작)
            if (characterDetailPopups.Length > 0 && characterDetailPopups[0] != null)
            {
                Debug.Log("🔄 첫 번째 팝업을 대신 표시합니다.");
                popupIndex = 0;
            }
            else
            {
                return;
            }
        }
        
        if (characterDetailPopups[popupIndex] == null)
        {
            Debug.LogWarning($"⚠️ characterDetailPopups[{popupIndex}]가 null입니다.");
            return;
        }
        
        Debug.Log($"🎯 CharacterDetailPopup {characterId} 활성화 시도 중...");
        
        // 다른 모든 팝업 비활성화
        for (int i = 0; i < characterDetailPopups.Length; i++)
        {
            if (characterDetailPopups[i] != null)
            {
                characterDetailPopups[i].SetActive(i == popupIndex);
                if (i == popupIndex)
                {
                    Debug.Log($"✅ CharacterDetailPopup {i + 1} 활성화됨");
                }
                else
                {
                    Debug.Log($"❌ CharacterDetailPopup {i + 1} 비활성화됨");
                }
            }
        }
    }

    /// <summary>
    /// 모든 CharacterDetailPopup을 비활성화합니다.
    /// </summary>
    public void CloseAllCharacterDetailPopups()
    {
        if (characterDetailPopups == null || characterDetailPopups.Length == 0)
        {
            return;
        }
        
        for (int i = 0; i < characterDetailPopups.Length; i++)
        {
            if (characterDetailPopups[i] != null)
            {
                characterDetailPopups[i].SetActive(false);
            }
        }
        
        Debug.Log("✅ 모든 CharacterDetailPopup이 비활성화됨");
    }

    /// <summary>
    /// 특정 CharacterDetailPopup을 닫습니다.
    /// </summary>
    /// <param name="popupIndex">닫을 팝업의 인덱스</param>
    public void CloseCharacterDetailPopup(int popupIndex)
    {
        if (characterDetailPopups == null || characterDetailPopups.Length == 0)
        {
            Debug.LogWarning("⚠️ characterDetailPopups 배열이 비어있습니다.");
            return;
        }
        
        if (popupIndex < 0 || popupIndex >= characterDetailPopups.Length)
        {
            Debug.LogWarning($"⚠️ 잘못된 팝업 인덱스: {popupIndex} (배열 길이: {characterDetailPopups.Length})");
            return;
        }
        
        if (characterDetailPopups[popupIndex] != null)
        {
            characterDetailPopups[popupIndex].SetActive(false);
            Debug.Log($"✅ CharacterDetailPopup {popupIndex + 1} 닫힘");
        }
    }

    /// <summary>
    /// Button_Quit 클릭 시 호출되는 메서드 (Inspector에서 직접 연결 가능)
    /// </summary>
    public void OnClick_ClosePopup()
    {
        Debug.Log("❌ 팝업 닫기 버튼 클릭됨");
        CloseAllCharacterDetailPopups();
    }

    /// <summary>
    /// 모든 CharacterDetailPopup의 Button_Quit 버튼에 이벤트 리스너를 설정합니다.
    /// </summary>
    private void SetupCharacterDetailPopupQuitButtons()
    {
        if (characterDetailPopups == null || characterDetailPopups.Length == 0)
        {
            Debug.LogWarning("⚠️ characterDetailPopups 배열이 비어있습니다. Inspector에서 CharacterDetailPopup들을 할당해주세요.");
            return;
        }

        for (int i = 0; i < characterDetailPopups.Length; i++)
        {
            if (characterDetailPopups[i] == null)
            {
                Debug.LogWarning($"⚠️ characterDetailPopups[{i}]가 null입니다.");
                continue;
            }

            // Button_Quit 버튼 찾기
            Button quitButton = FindQuitButtonInPopup(characterDetailPopups[i]);
            if (quitButton != null)
            {
                // 기존 리스너 제거 후 새로 추가
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(OnClick_ClosePopup);
                Debug.Log($"✅ CharacterDetailPopup {i + 1}의 Button_Quit 이벤트 리스너 설정됨");
            }
            else
            {
                Debug.LogWarning($"⚠️ CharacterDetailPopup {i + 1}에서 Button_Quit을 찾을 수 없습니다.");
            }
        }
    }

    /// <summary>
    /// 팝업에서 Button_Quit 버튼을 찾습니다.
    /// </summary>
    /// <param name="popup">팝업 GameObject</param>
    /// <returns>찾은 Button_Quit 버튼</returns>
    private Button FindQuitButtonInPopup(GameObject popup)
    {
        if (popup == null) return null;

        // 모든 자식 버튼 검색
        Button[] allButtons = popup.GetComponentsInChildren<Button>(true); // 비활성화된 버튼도 포함
        
        foreach (Button button in allButtons)
        {
            if (button.name.Contains("Button_Quit") || 
                button.name.Contains("Quit") || 
                button.name.Contains("Close") ||
                button.name.Contains("Exit"))
            {
                return button;
            }
        }

        return null;
    }

    /// <summary>
    /// 각 캐릭터 슬롯에서 Button_Info를 찾아서 이벤트 리스너를 설정합니다.
    /// </summary>
    /// <param name="characterSlot">캐릭터 슬롯 GameObject</param>
    /// <param name="characterId">캐릭터 ID</param>
    private void SetupCharacterInfoButton(Button characterSlot, int characterId)
    {
        if (characterSlot == null)
        {
            if (enableDebugLogs) Debug.LogWarning($"⚠️ characterSlot이 null입니다. Character ID: {characterId}");
            return;
        }

        // 모든 자식 버튼을 검색하여 Button_Info 찾기
        Button[] allChildButtons = characterSlot.GetComponentsInChildren<Button>();
        bool infoButtonFound = false;
        
        if (enableDebugLogs)
        {
            Debug.Log($"🔍 Character ID {characterId}에서 Button_Info 검색 중... (총 {allChildButtons.Length}개 버튼 발견)");
        }
        
        foreach (Button childButton in allChildButtons)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"  - 버튼 이름: {childButton.name}");
            }
            
            if (childButton.name.Contains("Button_Info") || 
                childButton.name.Contains("Info") || 
                childButton.name.Contains("info"))
            {
                // 클로저 문제를 피하기 위해 로컬 변수 생성
                int finalCharacterId = characterId;
                childButton.onClick.AddListener(() => OnClick_CharacterInfo(finalCharacterId));
                if (enableDebugLogs)
                {
                    Debug.Log($"✅ Button_Info 이벤트 리스너 설정: {childButton.name} -> Character ID {characterId}");
                }
                infoButtonFound = true;
                break;
            }
        }
        
        if (!infoButtonFound)
        {
            Debug.LogWarning($"⚠️ Character ID {characterId}에서 Button_Info를 찾을 수 없습니다. 버튼 이름을 확인해주세요.");
            // 모든 버튼 이름을 출력하여 디버깅 도움
            if (enableDebugLogs)
            {
                Debug.LogWarning($"🔍 Character ID {characterId}의 모든 버튼 목록:");
                for (int i = 0; i < allChildButtons.Length; i++)
                {
                    Debug.LogWarning($"  [{i}] {allChildButtons[i].name}");
                }
            }
        }
    }

    /// <summary>
    /// 수동으로 Button_Info 이벤트를 테스트하는 메서드 (디버그용)
    /// </summary>
    /// <param name="characterId">테스트할 캐릭터 ID</param>
    [ContextMenu("Test Character Info Button")]
    public void TestCharacterInfoButton()
    {
        Debug.Log("🧪 Button_Info 테스트 시작");
        OnClick_CharacterInfo(7); // CardFrame_01_Demo (7) 테스트
    }

    /// <summary>
    /// 모든 캐릭터 슬롯의 Button_Info 상태를 확인하는 메서드 (디버그용)
    /// </summary>
    [ContextMenu("Check All Character Info Buttons")]
    public void CheckAllCharacterInfoButtons()
    {
        Debug.Log("🔍 모든 캐릭터 슬롯의 Button_Info 상태 확인");
        
        if (characterSelectButtons == null || characterSelectButtons.Length == 0)
        {
            Debug.LogError("❌ characterSelectButtons 배열이 비어있습니다!");
            return;
        }

        for (int i = 0; i < characterSelectButtons.Length; i++)
        {
            if (characterSelectButtons[i] == null)
            {
                Debug.LogError($"❌ characterSelectButtons[{i}]가 null입니다!");
                continue;
            }

            Debug.Log($"\n📋 Character ID {i + 1} ({characterSelectButtons[i].name}) 분석:");
            
            Button[] allChildButtons = characterSelectButtons[i].GetComponentsInChildren<Button>();
            Debug.Log($"  - 총 {allChildButtons.Length}개의 버튼 발견");
            
            bool hasInfoButton = false;
            foreach (Button childButton in allChildButtons)
            {
                Debug.Log($"    • {childButton.name}");
                if (childButton.name.Contains("Info") || childButton.name.Contains("info"))
                {
                    hasInfoButton = true;
                    Debug.Log($"    ✅ Info 버튼 발견: {childButton.name}");
                }
            }
            
            if (!hasInfoButton)
            {
                Debug.LogWarning($"    ⚠️ Character ID {i + 1}에서 Info 버튼을 찾을 수 없습니다!");
            }
        }
    }

    /// <summary>
    /// 캐릭터 버튼 매핑 상태를 확인하는 메서드 (디버그용)
    /// </summary>
    [ContextMenu("Check Character Button Mapping")]
    public void CheckCharacterButtonMapping()
    {
        Debug.Log("🔍 캐릭터 버튼 매핑 상태 확인");
        
        if (characterSelectButtons == null || characterSelectButtons.Length == 0)
        {
            Debug.LogError("❌ characterSelectButtons 배열이 비어있습니다!");
            return;
        }

        Debug.Log($"📊 총 {characterSelectButtons.Length}개의 캐릭터 버튼이 등록되어 있습니다:");
        
        for (int i = 0; i < characterSelectButtons.Length; i++)
        {
            if (characterSelectButtons[i] == null)
            {
                Debug.LogError($"❌ characterSelectButtons[{i}]가 null입니다!");
                continue;
            }

            int characterId = i + 1;
            Debug.Log($"  [{i}] {characterSelectButtons[i].name} -> 캐릭터 ID {characterId}");
        }
        
        Debug.Log($"🎯 현재 선택된 캐릭터 ID: {_stagedCharacterId}");
        if (_stagedCharacterId > 0 && _stagedCharacterId <= characterSelectButtons.Length)
        {
            int buttonIndex = _stagedCharacterId - 1;
            Debug.Log($"🎯 선택된 버튼: {characterSelectButtons[buttonIndex].name} (배열 인덱스: {buttonIndex})");
        }
    }


    public void StageCharacter(int characterId)
    {
        // 캐릭터 ID 유효성 검사
        if (characterId < 1 || characterId > characterSelectButtons.Length)
        {
            Debug.LogWarning($"⚠️ 잘못된 캐릭터 ID: {characterId} (유효 범위: 1~{characterSelectButtons.Length})");
            return;
        }

        _stagedCharacterId = characterId;
        Debug.Log($"🎯 캐릭터 임시 선택: ID {characterId}");
        
        // 선택된 버튼 정보 출력 (디버깅용)
        int buttonIndex = characterId - 1;
        if (buttonIndex >= 0 && buttonIndex < characterSelectButtons.Length && characterSelectButtons[buttonIndex] != null)
        {
            Debug.Log($"🎯 선택된 버튼: {characterSelectButtons[buttonIndex].name} (배열 인덱스: {buttonIndex})");
        }

        if (confirmButton != null) confirmButton.interactable = true;

        // 시각적 업데이트 메서드 호출
        UpdateCharacterHighlight(characterId);
    }

    private void UpdateCharacterHighlight(int selectedId)
    {
        // 안전성 검사
        if (characterSelectButtons == null || characterSelectButtons.Length == 0)
        {
            Debug.LogWarning("⚠️ characterSelectButtons 배열이 비어있어서 하이라이트를 업데이트할 수 없습니다.");
            return;
        }
        
        if (_originalScales == null || _originalScales.Length != characterSelectButtons.Length)
        {
            Debug.LogWarning("⚠️ _originalScales 배열이 올바르게 초기화되지 않았습니다. 재초기화를 시도합니다.");
            InitializeOriginalScales();
        }

        for (int i = 0; i < characterSelectButtons.Length; i++)
        {
            if (characterSelectButtons[i] == null)
            {
                Debug.LogWarning($"⚠️ characterSelectButtons[{i}]가 null입니다. 건너뜁니다.");
                continue;
            }
            
            Image buttonImage = characterSelectButtons[i].GetComponent<Image>();
            Button button = characterSelectButtons[i];
            
            // 캐릭터 ID는 1번부터 시작 (배열 인덱스 + 1)
            int buttonCharacterId = i + 1;
            
            if (buttonCharacterId == selectedId)
            {
                // 선택된 캐릭터 효과
                AnimateCharacterSelection(button, buttonImage, true, i);
            }
            else
            {
                // 선택되지 않은 캐릭터 효과
                AnimateCharacterSelection(button, buttonImage, false, i);
            }
        }
    }

    /// <summary>
    /// 캐릭터 선택/비선택 애니메이션을 실행합니다.
    /// </summary>
    private void AnimateCharacterSelection(Button button, Image buttonImage, bool isSelected, int buttonIndex)
    {
        if (button == null) 
        {
            Debug.LogWarning("⚠️ AnimateCharacterSelection: button이 null입니다.");
            return;
        }
        
        if (_originalScales == null || buttonIndex < 0 || buttonIndex >= _originalScales.Length)
        {
            Debug.LogWarning($"⚠️ AnimateCharacterSelection: _originalScales 배열 접근 오류. Index: {buttonIndex}, Length: {_originalScales?.Length ?? 0}");
            return;
        }

        // 스케일 애니메이션
        Vector3 targetScale = isSelected ? 
            _originalScales[buttonIndex] * selectedScaleMultiplier : 
            _originalScales[buttonIndex];

        StopCoroutine("AnimateScale");
        StartCoroutine(AnimateScale(button.transform, targetScale, animationDuration));

        // 색상 애니메이션
        if (buttonImage != null)
        {
            Color targetColor = isSelected ? selectedColor : unselectedColor;
            StopCoroutine("AnimateColor");
            StartCoroutine(AnimateColor(buttonImage, targetColor, animationDuration));
        }


        // 선택된 캐릭터에 추가 효과
        if (isSelected)
        {
            AddSelectionEffects(button);
        }
        else
        {
            RemoveSelectionEffects(button);
        }
    }
    
    /// <summary>
    /// _originalScales 배열을 다시 초기화합니다.
    /// </summary>
    private void InitializeOriginalScales()
    {
        if (characterSelectButtons == null || characterSelectButtons.Length == 0)
        {
            Debug.LogError("❌ InitializeOriginalScales: characterSelectButtons가 유효하지 않습니다.");
            return;
        }
        
        _originalScales = new Vector3[characterSelectButtons.Length];
        for (int i = 0; i < characterSelectButtons.Length; i++)
        {
            if (characterSelectButtons[i] != null)
            {
                _originalScales[i] = characterSelectButtons[i].transform.localScale;
            }
            else
            {
                _originalScales[i] = Vector3.one; // 기본값
                Debug.LogWarning($"⚠️ characterSelectButtons[{i}]가 null이므로 기본 스케일을 사용합니다.");
            }
        }
        Debug.Log("✅ _originalScales 배열 재초기화 완료");
    }

    /// <summary>
    /// 스케일 애니메이션을 처리하는 Coroutine입니다.
    /// </summary>
    private IEnumerator AnimateScale(Transform target, Vector3 endScale, float duration)
    {
        Vector3 startScale = target.localScale;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            
            // 커스텀 애니메이션 커브 적용
            float curveValue = scaleAnimationCurve.Evaluate(progress);
            
            target.localScale = Vector3.Lerp(startScale, endScale, curveValue);
            yield return null;
        }

        target.localScale = endScale;
    }

    /// <summary>
    /// 색상 애니메이션을 처리하는 Coroutine입니다.
    /// </summary>
    private IEnumerator AnimateColor(Image targetImage, Color endColor, float duration)
    {
        Color startColor = targetImage.color;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            
            // 부드러운 easing 적용
            progress = 1f - Mathf.Pow(1f - progress, 3f); // EaseOutCubic
            
            targetImage.color = Color.Lerp(startColor, endColor, progress);
            yield return null;
        }

        targetImage.color = endColor;
    }

    /// <summary>
    /// 선택된 캐릭터에 추가 시각적 효과를 적용합니다.
    /// </summary>
    private void AddSelectionEffects(Button button)
    {
        // 그림자 효과 추가 (Outline 컴포넌트 사용)
        var outline = button.GetComponent<UnityEngine.UI.Outline>();
        if (outline == null)
        {
            outline = button.gameObject.AddComponent<UnityEngine.UI.Outline>();
        }
        outline.effectColor = selectedColor;
        outline.effectDistance = new Vector2(3, 3);
        outline.enabled = true;

        // 약간의 반짝임 효과를 위한 코루틴
        StartCoroutine(SelectionGlowEffect(button));
    }

    /// <summary>
    /// 선택되지 않은 캐릭터에서 추가 효과를 제거합니다.
    /// </summary>
    private void RemoveSelectionEffects(Button button)
    {
        // 그림자 효과 제거
        var outline = button.GetComponent<UnityEngine.UI.Outline>();
        if (outline != null)
        {
            outline.enabled = false;
        }
    }

    /// <summary>
    /// 선택된 캐릭터에 반짝임 효과를 적용합니다.
    /// </summary>
    private IEnumerator SelectionGlowEffect(Button button)
    {
        var outline = button.GetComponent<UnityEngine.UI.Outline>();
        if (outline == null) yield break;

        float time = 0f;
        float glowDuration = 1f;
        
        // 캐릭터 ID는 1번부터 시작 (배열 인덱스 + 1)
        int buttonIndex = System.Array.IndexOf(characterSelectButtons, button);
        int buttonCharacterId = buttonIndex + 1;
        
        while (button != null && buttonCharacterId == _stagedCharacterId)
        {
            time += Time.deltaTime;
            float alpha = Mathf.Sin(time * 2f * Mathf.PI / glowDuration) * 0.3f + 0.7f;
            
            Color glowColor = selectedColor;
            glowColor.a = alpha;
            outline.effectColor = glowColor;
            
            yield return null;
        }
    }

    /// <summary>
    /// 선택된 캐릭터를 최종 확정하고 다음 단계를 진행합니다.
    /// </summary>
    public void OnConfirmSelection()
    {
        if (_stagedCharacterId == 0)
        {
            Debug.LogWarning("캐릭터가 선택되지 않았습니다.");
            return;
        }

        // 캐릭터 ID 유효성 검사
        if (_stagedCharacterId < 1 || _stagedCharacterId > characterSelectButtons.Length)
        {
            Debug.LogWarning($"⚠️ 잘못된 캐릭터 ID: {_stagedCharacterId} (유효 범위: 1~{characterSelectButtons.Length})");
            return;
        }

        Debug.Log($"🎯 캐릭터 선택 확정: ID {_stagedCharacterId}");
        
        // 확정된 버튼 정보 출력 (디버깅용)
        int buttonIndex = _stagedCharacterId - 1;
        if (buttonIndex >= 0 && buttonIndex < characterSelectButtons.Length && characterSelectButtons[buttonIndex] != null)
        {
            Debug.Log($"🎯 확정된 버튼: {characterSelectButtons[buttonIndex].name} (배열 인덱스: {buttonIndex})");
        }

        // 버튼 중복 클릭 방지
        if (confirmButton != null)
        {
            confirmButton.interactable = false;
        }

        // GameDataManager에 선택된 캐릭터 ID를 저장 (게스트, 회원 모두 동일)
        GameDataManager.Instance.SetSelectedCharacterId(_stagedCharacterId);
        Debug.Log($"[CharacterSelectManager] GameDataManager.Instance.selectedCharacterId 값을 {_stagedCharacterId}(으)로 설정했습니다.");

        Debug.Log($"[CharacterSelectManager] 캐릭터 선택 직후 isGuestLogin: {GameDataManager.Instance.isGuestLogin}");

        // ✅ 수정: 콜백을 호출하기 직전에 _stagedCharacterId 값을 다시 한 번 로그로 찍습니다.
        // 이 로그를 통해 어떤 값이 실제로 전달되는지 확인할 수 있습니다.
        Debug.Log($"[CharacterSelectManager] 최종 콜백에 전달될 ID: {_stagedCharacterId}");
        
        if (OnCharacterSelectionConfirmed != null)
        {
            Debug.Log("🎮 LobbyScene에서 캐릭터 선택 확정");
            
            // 로비 씬에서도 게스트가 아닌 경우 서버에 업데이트 요청
            if (GameDataManager.Instance != null && !GameDataManager.Instance.isGuestLogin)
            {
                Debug.Log("🌐 일반 회원 - 서버에 캐릭터 정보 업데이트 요청");
                // 콜백에 API 요청 정보를 함께 전달하여 LobbyUIManager에서 처리하도록 변경
                OnCharacterSelectionConfirmed.Invoke(_stagedCharacterId);
                
                // 별도의 방법으로 API 요청 처리 (GameObject가 비활성화되어도 안전)
                RequestCharacterUpdateToServer(_stagedCharacterId);
            }
            else
            {
                Debug.Log("👤 게스트 유저 - 로컬에서만 캐릭터 선택 처리");
                // 게스트는 서버 호출 없이 바로 콜백 호출
                OnCharacterSelectionConfirmed.Invoke(_stagedCharacterId);
            }
            return; // LobbyScene에서는 여기서 종료
        }

        if (titleManager != null)
        {
            characterSelectPanel.SetActive(false);
            titleManager.loadingPanel.SetActive(true);

            if (GameDataManager.Instance.isGuestLogin)
            {
                Debug.Log("[CharacterSelectManager] 게스트 로그인 분기 진입, isGuestLogin: " + GameDataManager.Instance.isGuestLogin);
                // 닉네임은 TitleManager에서 SetGuestLogin() 호출 시 이미 설정되었으므로 여기서는 다시 설정하지 않습니다.
                // GameDataManager.Instance.SetPlayerNickname("Guest" + UnityEngine.Random.Range(1000, 9999));
                titleManager.StartCoroutine(titleManager.ConnectToPhotonAndLoadLobby());
            }
            else
            {
                Debug.Log("[CharacterSelectManager] 일반 로그인 분기 진입, isGuestLogin: " + GameDataManager.Instance.isGuestLogin);
                StartCoroutine(UpdateCharacterOnServer(_stagedCharacterId));
            }
        }
        else
        {
            Debug.LogWarning("⚠️ TitleManager가 없습니다. 캐릭터 선택만 완료됩니다.");
        }
    }

    private IEnumerator UpdateCharacterOnServer(int characterId)
    {
        // API URL 확인
        if (string.IsNullOrEmpty(_characterApiUrl))
        {
            Debug.LogWarning("⚠️ API URL이 설정되지 않았습니다. 서버 업데이트 없이 로컬에서만 캐릭터 선택을 처리합니다.");
            
            // 로컬에서만 처리하고 다음 단계 진행
            if (titleManager != null)
            {
                titleManager.StartCoroutine(titleManager.ConnectToPhotonAndLoadLobby());
            }
            yield break;
        }
        
        string jsonBody = JsonConvert.SerializeObject(new CharacterRequestData { character = characterId });
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        string accessToken = AuthManager.Instance?.AccessToken;

        if (string.IsNullOrEmpty(accessToken))
        {
            Debug.LogError("❌ 액세스 토큰이 없습니다. 로그인 상태를 확인해주세요.");
            SceneManager.LoadScene("LoginScene");
            yield break;
        }

        using (UnityWebRequest www = new UnityWebRequest(_characterApiUrl, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.SetRequestHeader("Authorization", "Bearer " + accessToken);

            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("✅ 캐릭터 정보 업데이트 성공!");
                if (GameDataManager.Instance != null)
                {
                    // 클라이언트 측 업데이트
                }
                
                if (titleManager != null)
                {
                    titleManager.StartCoroutine(titleManager.ConnectToPhotonAndLoadLobby());
                }
                else
                {
                    Debug.LogWarning("⚠️ TitleManager가 없습니다. 다음 씬으로 이동할 수 없습니다.");
                }
            }
            else
            {
                Debug.LogError($"❌ 캐릭터 정보 업데이트 실패: {www.error}");
                if (characterSelectPanel != null)
                {
                    characterSelectPanel.SetActive(true);
                }
            }
        }
    }

    /// <summary>
    /// 캐릭터 선택 패널의 뒤로가기 버튼 클릭 시 호출되는 함수
    /// </summary>
    public void OnClick_BackButton()
    {
        Debug.Log("🔙 캐릭터 선택에서 뒤로가기 버튼 클릭됨");
        
        if (titleManager != null)
        {
            characterSelectPanel.SetActive(false);
            titleManager.OnPanelChange("loginSelectPanel");
            
            Debug.Log("✅ LoginSelect 패널로 돌아갔습니다");
        }
        else
        {
            Debug.LogWarning("⚠️ TitleManager가 없습니다. LoginSelect 패널로 돌아갈 수 없습니다.");
        }
    }

    /// <summary>
    /// LobbyUIManager에게 서버 업데이트 요청을 전달하는 메서드
    /// </summary>
    /// <param name="characterId">선택된 캐릭터 ID</param>
    private void RequestCharacterUpdateToServer(int characterId)
    {
        Debug.Log($"🔄 LobbyUIManager에게 서버 업데이트 요청 전달: {characterId}");
        
        // LobbyUIManager 찾기
        LobbyUIManager lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();
        if (lobbyUIManager != null)
        {
            // LobbyUIManager에서 API 요청 처리
            lobbyUIManager.UpdateCharacterOnServer(characterId, _characterApiUrl);
        }
        else
        {
            Debug.LogWarning("⚠️ LobbyUIManager를 찾을 수 없습니다. 서버 업데이트를 건너뜁니다.");
        }
    }
    
    /// <summary>
    /// 로비 씬에서 일반 회원의 캐릭터 선택을 서버에 업데이트하는 메서드 (사용 안 함 - LobbyUIManager로 이동)
    /// </summary>
    /// <param name="characterId">선택된 캐릭터 ID</param>
    private IEnumerator UpdateCharacterOnServerForLobby(int characterId)
    {
        // API URL 확인
        if (string.IsNullOrEmpty(_characterApiUrl))
        {
            Debug.LogWarning("⚠️ API URL이 설정되지 않았습니다. 로컬에서만 캐릭터 선택을 처리합니다.");
            OnCharacterSelectionConfirmed.Invoke(characterId);
            yield break;
        }
        
        string jsonBody = JsonConvert.SerializeObject(new CharacterRequestData { character = characterId });
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        string accessToken = AuthManager.Instance?.AccessToken;

        if (string.IsNullOrEmpty(accessToken))
        {
            Debug.LogError("❌ 액세스 토큰이 없습니다. 로컬에서만 처리합니다.");
            OnCharacterSelectionConfirmed.Invoke(characterId);
            yield break;
        }

        Debug.Log($"🌐 서버에 캐릭터 선택 업데이트 요청: ID {characterId}");

        using (UnityWebRequest www = new UnityWebRequest(_characterApiUrl, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.SetRequestHeader("Authorization", "Bearer " + accessToken);

            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("✅ 로비 씬에서 캐릭터 정보 업데이트 성공!");
                
                // GameDataManager에 변경사항 반영
                if (GameDataManager.Instance != null)
                {
                    GameDataManager.Instance.SetSelectedCharacterId(characterId);
                    Debug.Log($"✅ GameDataManager.selectedCharacterId가 {characterId}로 업데이트됨");
                }
                
                // 성공 시 콜백 호출
                OnCharacterSelectionConfirmed.Invoke(characterId);
            }
            else
            {
                Debug.LogError($"❌ 로비 씬에서 캐릭터 업데이트 실패: {www.error}");
                Debug.LogError($"응답 코드: {www.responseCode}");
                if (www.downloadHandler != null)
                {
                    Debug.LogError($"응답 내용: {www.downloadHandler.text}");
                }
                
                // 실패해도 로컬에서는 선택된 상태로 처리
                Debug.Log("⚠️ 서버 업데이트 실패했지만 로컬에서는 선택된 상태로 처리합니다.");
                if (GameDataManager.Instance != null)
                {
                    GameDataManager.Instance.SetSelectedCharacterId(characterId);
                }
                OnCharacterSelectionConfirmed.Invoke(characterId);
                
                // 실패 시 처리
                if (confirmButton != null)
                {
                    confirmButton.interactable = true; // 다시 클릭 가능하게
                }
            }
        }
    }
    
    private void OnDestroy()
    {
        StopAllCoroutines();
        CloseAllCharacterDetailPopups();
    }
}
