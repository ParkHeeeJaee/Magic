using UnityEngine;

namespace Starter
{
    /// <summary>
    /// InputManager 초기화를 담당하는 컴포넌트
    /// 각 씬에 배치하여 InputManager가 존재하도록 보장
    /// </summary>
    public class InputManagerInitializer : MonoBehaviour
    {
        [Header("Input Manager Settings")]
        public GameObject inputManagerPrefab;

        private void Awake()
        {
            InitializeInputManager();
        }

        private void InitializeInputManager()
        {
            // InputManager 인스턴스가 이미 존재하는지 확인
            if (InputManager.Instance != null)
            {
                Debug.Log("✅ InputManager 인스턴스가 이미 존재합니다.");
                return;
            }

            // InputManager를 찾아보기
            InputManager existingManager = FindFirstObjectByType<InputManager>();
            if (existingManager != null)
            {
                Debug.Log("✅ 기존 InputManager 발견됨.");
                return;
            }

            // InputManager가 없으면 생성
            CreateInputManager();
        }

        private void CreateInputManager()
        {
            GameObject managerObject = null;

            // Prefab이 설정되어 있으면 사용
            if (inputManagerPrefab != null)
            {
                managerObject = Instantiate(inputManagerPrefab);
                Debug.Log("✅ InputManager Prefab으로 생성됨.");
            }
            else
            {
                // Prefab이 없으면 직접 생성
                managerObject = new GameObject("InputManager");
                managerObject.AddComponent<InputManager>();
                Debug.Log("✅ InputManager 컴포넌트로 생성됨.");
            }

            // 씬 전환 시 파괴되지 않도록 설정
            if (managerObject != null)
            {
                DontDestroyOnLoad(managerObject);
                Debug.Log("🔗 InputManager가 DontDestroyOnLoad로 설정됨.");
            }
        }

        private void Start()
        {
            // 씬 로딩 완료 후 InputManager 참조 갱신
            if (InputManager.Instance != null)
            {
                InputManager.Instance.RefreshSceneReferences();
                Debug.Log("🔄 InputManager 씬 참조 갱신 완료.");
            }
        }
    }
}