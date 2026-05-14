using UnityEngine;
using UnityEditor;
using Starter.ThirdPersonCharacter;

namespace Starter.Editor
{
    /// <summary>
    /// MagicEffectDatabase 생성 및 관리를 위한 에디터 유틸리티
    /// </summary>
    public class MagicEffectDatabaseEditor : EditorWindow
    {
        [MenuItem("Magic/Create Effect Database")]
        public static void CreateEffectDatabase()
        {
            // 기본 경로에 MagicEffectDatabase 생성
            string path = "Assets/03_Game/Data/MagicEffectDatabase.asset";

            // 폴더가 없으면 생성
            string folderPath = "Assets/03_Game/Data";
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                AssetDatabase.CreateFolder("Assets/03_Game", "Data");
            }

            // 이미 존재하는지 확인
            var existingAsset = AssetDatabase.LoadAssetAtPath<MagicEffectDatabase>(path);
            if (existingAsset != null)
            {
                Debug.LogWarning($"MagicEffectDatabase가 이미 존재합니다: {path}");
                Selection.activeObject = existingAsset;
                EditorGUIUtility.PingObject(existingAsset);
                return;
            }

            // 새 데이터베이스 생성
            var database = ScriptableObject.CreateInstance<MagicEffectDatabase>();

            // 기본 구조 초기화 (null 방지)
            InitializeDatabase(database);

            // 에셋으로 저장
            AssetDatabase.CreateAsset(database, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 생성된 에셋 선택
            Selection.activeObject = database;
            EditorGUIUtility.PingObject(database);

            Debug.Log($"✅ MagicEffectDatabase 생성 완료: {path}");
        }

        [MenuItem("Magic/Validate All Effect Databases")]
        public static void ValidateAllDatabases()
        {
            // 프로젝트 내 모든 MagicEffectDatabase 찾기
            string[] guids = AssetDatabase.FindAssets("t:MagicEffectDatabase");

            if (guids.Length == 0)
            {
                Debug.LogWarning("프로젝트에서 MagicEffectDatabase를 찾을 수 없습니다.");
                return;
            }

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var database = AssetDatabase.LoadAssetAtPath<MagicEffectDatabase>(path);

                if (database != null)
                {
                    Debug.Log($"📊 검증 중: {path}");
                    database.ValidateDatabase();
                }
            }
        }

        [MenuItem("Magic/Open Effect Database")]
        public static void OpenEffectDatabase()
        {
            // 프로젝트에서 첫 번째 MagicEffectDatabase 찾기
            string[] guids = AssetDatabase.FindAssets("t:MagicEffectDatabase");

            if (guids.Length == 0)
            {
                if (EditorUtility.DisplayDialog("MagicEffectDatabase 없음",
                    "프로젝트에 MagicEffectDatabase가 없습니다. 생성하시겠습니까?",
                    "생성", "취소"))
                {
                    CreateEffectDatabase();
                }
                return;
            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var database = AssetDatabase.LoadAssetAtPath<MagicEffectDatabase>(path);

            Selection.activeObject = database;
            EditorGUIUtility.PingObject(database);
        }

        /// <summary>
        /// 데이터베이스 기본 구조 초기화
        /// </summary>
        private static void InitializeDatabase(MagicEffectDatabase database)
        {
            // 각 액션의 Effects가 null이 되지 않도록 초기화
            if (database.attack == null)
                database.attack = new MagicEffectDatabase.AttributeEffects();
            if (database.defense == null)
                database.defense = new MagicEffectDatabase.DefenseEffects();
            if (database.buff == null)
                database.buff = new MagicEffectDatabase.BuffEffects();
            if (database.heal == null)
                database.heal = new MagicEffectDatabase.HealEffects();
            if (database.failure == null)
                database.failure = new MagicEffectDatabase.FailureEffects();

            // attack만 속성별 초기화
            InitializeAttributeEffects(database.attack);

            // 나머지는 단일 이펙트
            InitializeDefenseEffects(database.defense);
            InitializeBuffEffects(database.buff);
            InitializeHealEffects(database.heal);
            InitializeFailureEffects(database.failure);
        }

        private static void InitializeAttributeEffects(MagicEffectDatabase.AttributeEffects effects)
        {
            // 8가지 속성 초기화 (통합 후)
            if (effects.fire == null)
                effects.fire = new MagicEffectDatabase.EffectVariant();
            if (effects.water == null)
                effects.water = new MagicEffectDatabase.EffectVariant();
            if (effects.wind == null)
                effects.wind = new MagicEffectDatabase.EffectVariant();
            if (effects.ice == null)
                effects.ice = new MagicEffectDatabase.EffectVariant();
            // ground, thunder, metal은 통합되어 더 이상 필요 없음 (grass, light, dark로 통합됨)
            if (effects.light == null)
                effects.light = new MagicEffectDatabase.EffectVariant();
            if (effects.dark == null)
                effects.dark = new MagicEffectDatabase.EffectVariant();
            if (effects.grass == null)
                effects.grass = new MagicEffectDatabase.EffectVariant();
            if (effects.none == null)
                effects.none = new MagicEffectDatabase.EffectVariant();

            // 레거시 호환성 초기화 (제거됨 - lightning은 thunder로, magic은 none으로 대체)
        }

        /// <summary>
        /// defense 이펙트 초기화 (단일 이펙트)
        /// </summary>
        private static void InitializeDefenseEffects(MagicEffectDatabase.DefenseEffects effects)
        {
            if (effects.none == null)
                effects.none = new MagicEffectDatabase.SimpleVariant();
        }

        /// <summary>
        /// buff 이펙트 초기화 (단일 이펙트)
        /// </summary>
        private static void InitializeBuffEffects(MagicEffectDatabase.BuffEffects effects)
        {
            if (effects.none == null)
                effects.none = new MagicEffectDatabase.SimpleVariant();
        }

        /// <summary>
        /// heal 이펙트 초기화 (단일 이펙트)
        /// </summary>
        private static void InitializeHealEffects(MagicEffectDatabase.HealEffects effects)
        {
            if (effects.none == null)
                effects.none = new MagicEffectDatabase.SimpleVariant();
        }

        /// <summary>
        /// failure 이펙트는 none 속성만 초기화 (속성별 구분 없음)
        /// </summary>
        private static void InitializeFailureEffects(MagicEffectDatabase.FailureEffects effects)
        {
            // failure은 none 속성만 사용 (failure/criticalFailure 구분)
            if (effects.none == null)
                effects.none = new MagicEffectDatabase.FailureVariant();
        }
    }

    /// <summary>
    /// MagicEffectDatabase Inspector 커스터마이징
    /// </summary>
    [CustomEditor(typeof(MagicEffectDatabase))]
    public class MagicEffectDatabaseInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("데이터베이스 관리", EditorStyles.boldLabel);

            if (GUILayout.Button("데이터베이스 검증"))
            {
                var database = target as MagicEffectDatabase;
                database?.ValidateDatabase();
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "이펙트 프리팹을 할당한 후 '데이터베이스 검증' 버튼으로 누락된 이펙트를 확인하세요.",
                MessageType.Info);

            if (GUILayout.Button("모든 속성 초기화"))
            {
                var database = target as MagicEffectDatabase;
                database?.InitializeAllAttributes();
                EditorUtility.SetDirty(database);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("지원되는 속성 (8개 - 통합 후)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "🔥 fire (화염, 불)\n" +
                "💧 water (물, 수)\n" +
                "💨 wind (바람, 공기, 기)\n" +
                "🧊 ice (얼음, 빙)\n" +
                "✨ light (빛, 광, 성, 천둥, 번개)\n" +
                "🌑 dark (어둠, 암, 어, 금속, 쇠)\n" +
                "🌿 grass (자연, 풀, 목, 땅, 대지)\n" +
                "⚪ none (무속성, 기본)",
                MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("통합된 속성들", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "📋 속성 통합 내역:\n" +
                "🪨 ground → 🌿 grass로 통합\n" +
                "⚡ thunder → ✨ light로 통합\n" +
                "⚒️ metal → 🌑 dark로 통합\n" +
                "\n기존 키워드는 자동으로 새 속성에 매핑됩니다.",
                MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("레거시 호환성", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "⚡ lightning → light로 자동 매핑\n" +
                "🔮 magic → none으로 자동 매핑\n" +
                "🪨 ground/땅/대지 → grass로 자동 매핑\n" +
                "⚡ thunder/천둥/번개 → light로 자동 매핑\n" +
                "⚒️ metal/금속/쇠 → dark로 자동 매핑\n" +
                "기존 코드와 완전 호환됩니다.",
                MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("확장 가이드", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "• STT 서버에서 attr 필드로 속성을 전달합니다\n" +
                "• MagicEffectDatabase.NormalizeAttributeName()으로 속성명을 표준화합니다\n" +
                "• GetAttributeVariant()에서 다국어 키워드를 지원합니다\n" +
                "• 누락된 속성은 '모든 속성 초기화' 버튼으로 생성할 수 있습니다",
                MessageType.Info);
        }
    }
}