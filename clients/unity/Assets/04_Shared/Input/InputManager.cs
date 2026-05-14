using UnityEngine;
using Starter.ThirdPersonCharacter;
// PlayerInput을 사용하려면 아래 네임스페이스가 필요할 수 있습니다.
// using UnityEngine.InputSystem;

namespace Starter
{
    /// <summary>
    /// 통합 입력 관리자 - UI와 게임 입력을 우선순위에 따라 처리
    /// DontDestroyOnLoad로 씬 전환 시에도 유지됩니다.
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        [Header("Input Settings")]
        public bool enableGameInput = true;
        public bool enableUIInput = true;

        // UI 컴포넌트 참조
        private LobbyUIManager lobbyUIManager;
        private UIInGameMenu inGameMenu;
        private PlayerInput playerInput;

        // 성능 향상을 위해 찾은 UI 패널을 캐싱합니다.
        private GameObject cachedSettingsPanel;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            RefreshSceneReferences();
            // 씬 전환 이벤트를 구독하여 참조를 자동으로 갱신합니다.
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (scene, nextScene) => RefreshSceneReferences();
        }

        private void OnDestroy()
        {
            // 메모리 누수 방지를 위해 이벤트 구독을 해제합니다.
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= (scene, nextScene) => RefreshSceneReferences();
        }

        private void Update()
        {
            if (!enabled) return;

            // UI 입력이 우선순위 (ESC, Tab 등)
            if (enableUIInput && ProcessUIInput())
            {
                return; // UI가 입력을 처리했으면 게임 입력은 무시
            }

            // 게임 입력 처리 (PTT, 이동 등)
            // ProcessGameInput의 역할은 UI 상태에 따라 PlayerInput을 활성화/비활성화 하는 것입니다.
            if (enableGameInput)
            {
                ProcessGameInput();
            }
        }

        /// <summary>
        /// UI 관련 입력을 처리합니다 (ESC 키 등).
        /// </summary>
        /// <returns>UI가 입력을 처리했으면 true를 반환합니다.</returns>
        private bool ProcessUIInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                return HandleEscapeKey();
            }
            return false;
        }

        /// <summary>
        /// 현재 씬에 따라 ESC 키 입력을 다르게 처리합니다.
        /// </summary>
        public bool HandleEscapeKey()
        {
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

            // 씬 이름 비교 시, 오타 방지를 위해 소문자로 통일합니다.
            switch (currentScene.ToLower())
            {
                case "lobbyscene": // 로비 씬 이름에 맞게 수정하세요.
                    return HandleLobbyEscape();

                case "gamescene": // 게임 씬 이름에 맞게 수정하세요.
                    return HandleGameEscape();

                default:
                    Debug.LogWarning($"InputManager: 현재 씬({currentScene})에 대한 ESC 키 동작이 정의되지 않았습니다.");
                    return false;
            }
        }

        /// <summary>
        /// 로비 씬에서의 ESC 키 동작을 처리합니다.
        /// </summary>
        private bool HandleLobbyEscape()
        {
            // 현재 로비에서는 ESC 키를 사용하지 않으므로 false를 반환합니다.
            // 필요 시 여기에 로비 설정 창 토글 로직을 추가할 수 있습니다.
            return false;
        }

        /// <summary>
        /// 게임 씬에서의 ESC 키 동작 (설정 창 토글)을 처리합니다.
        /// </summary>
        private bool HandleGameEscape()
        {
            GameObject settingsPanel = FindSettingsPanel();

            if (settingsPanel != null)
            {
                bool isOpening = !settingsPanel.activeSelf;
                
                // 1. 부모 패널의 활성화 상태를 토글합니다.
                settingsPanel.SetActive(isOpening);

                if (isOpening)
                {
                    // 2. 패널이 열리는 경우, 모든 직계 자식 오브젝트를 활성화하여
                    //    이전에 꺼져 있던 UI가 모두 표시되도록 합니다.
                    foreach (Transform child in settingsPanel.transform)
                    {
                        child.gameObject.SetActive(true);
                    }

                    // 3. 커서 상태를 UI 상호작용 모드로 변경합니다.
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    // 4. 패널이 닫히는 경우, 커서 상태를 게임 플레이 모드로 변경합니다.
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return true; // 입력 처리를 완료했음을 알립니다.
            }

            Debug.LogWarning("게임 씬에서 Settings 패널을 찾을 수 없습니다.");
            return false;
        }

        /// <summary>
        /// 씬에서 'Settings'라는 이름의 게임 오브젝트를 찾아 반환합니다.
        /// 성능을 위해 한번 찾은 오브젝트는 캐싱하여 재사용합니다.
        /// </summary>
        private GameObject FindSettingsPanel()
        {
            if (cachedSettingsPanel != null)
            {
                return cachedSettingsPanel;
            }

            // 비활성화된 오브젝트를 포함하여 모든 최상위 오브젝트를 가져옵니다.
            GameObject[] rootObjects = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var root in rootObjects)
            {
                // InGameCanvas를 찾습니다.
                if (root.name.StartsWith("InGameCanvas"))
                {
                    // InGameCanvas 하위에서 Settings를 재귀적으로 찾습니다.
                    Transform settingsTransform = FindInChildren(root.transform, "Settings");
                    if (settingsTransform != null)
                    {
                        cachedSettingsPanel = settingsTransform.gameObject;
                        return cachedSettingsPanel;
                    }
                }
            }

            Debug.LogError("'InGameCanvas' 하위에서 'Settings' 패널을 찾을 수 없습니다. 씬 구성을 확인해주세요.");
            return null;
        }

        /// <summary>
        /// 부모 Transform의 모든 자식 오브젝트를 재귀적으로 탐색하여 이름이 일치하는 첫 번째 Transform을 반환합니다.
        /// </summary>
        private Transform FindInChildren(Transform parent, string name)
        {
            if (parent.name == name)
            {
                return parent;
            }

            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    return child;
                }
                Transform found = FindInChildren(child, name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        /// <summary>
        /// 게임 관련 입력을 처리합니다. UI가 활성화된 경우 플레이어 입력을 비활성화합니다.
        /// </summary>
        private void ProcessGameInput()
        {
            if (playerInput == null) return;

            // UI가 활성화되어 있으면 게임 입력을 비활성화, 아니면 활성화
            if (IsUIActive())
            {
                if (playerInput.enabled) playerInput.enabled = false;
            }
            else
            {
                if (!playerInput.enabled) playerInput.enabled = true;
            }
        }

        /// <summary>
        /// 현재 씬에서 상호작용 중인 UI가 있는지 확인합니다.
        /// </summary>
        /// <returns>UI가 활성화되어 있으면 true를 반환합니다.</returns>
        public bool IsUIActive()
        {
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

            switch (currentScene.ToLower())
            {
                case "lobbyscene":
                    return lobbyUIManager != null && lobbyUIManager.IsSettingsPanelActive();

                case "gamescene":
                    // 캐싱된 설정 패널의 활성화 상태를 직접 확인합니다.
                    return cachedSettingsPanel != null && cachedSettingsPanel.activeSelf;

                default:
                    return false;
            }
        }

        /// <summary>
        /// 씬이 변경될 때마다 필요한 UI 컴포넌트들의 참조를 다시 찾고 갱신합니다.
        /// </summary>
        public void RefreshSceneReferences()
        {
            // 참조 및 캐시 초기화
            lobbyUIManager = FindFirstObjectByType<LobbyUIManager>();
            inGameMenu = FindFirstObjectByType<UIInGameMenu>();
            playerInput = FindFirstObjectByType<PlayerInput>();
            cachedSettingsPanel = null; // 씬이 바뀌었으므로 캐시를 비웁니다.

            Debug.Log($"씬 ({UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}) 참조 갱신 완료.");
        }

        public void SetGameInputEnabled(bool enabled)
        {
            enableGameInput = enabled;
        }

        public void SetUIInputEnabled(bool enabled)
        {
            enableUIInput = enabled;
        }
    }
}
