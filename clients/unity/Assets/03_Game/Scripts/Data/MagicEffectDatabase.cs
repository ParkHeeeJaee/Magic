using UnityEngine;
using System.Collections.Generic;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 마법 이펙트 프리팹을 관리하는 ScriptableObject 데이터베이스
    /// 확장 가능한 구조로 설계되어 새로운 속성, 액션, 변형 추가가 용이
    /// </summary>
    [CreateAssetMenu(fileName = "MagicEffectDatabase", menuName = "Magic/Effect Database")]
    public class MagicEffectDatabase : ScriptableObject
    {
        [System.Serializable]
        public class EffectVariant
        {
            [Header("이펙트 변형")]
            public GameObject basic;      // 기본 이펙트
            public GameObject enhanced;   // 강화 이펙트 (향후 확장용)
            public GameObject critical;   // 크리티컬 이펙트 (향후 확장용)

            /// <summary>
            /// 변형 타입에 따른 이펙트 프리팹 반환
            /// </summary>
            public GameObject GetEffect(EffectType type = EffectType.Basic)
            {
                return type switch
                {
                    EffectType.Basic => basic,
                    EffectType.Enhanced => enhanced ?? basic,
                    EffectType.Critical => critical ?? enhanced ?? basic,
                    _ => basic
                };
            }

            /// <summary>
            /// 유효한 이펙트가 있는지 확인
            /// </summary>
            public bool HasValidEffect()
            {
                return basic != null;
            }
        }

        [System.Serializable]
        public class AttributeEffects
        {
            [Header("기본 속성별 이펙트")]
            public EffectVariant fire;        // 화염
            public EffectVariant water;       // 물
            public EffectVariant wind;        // 바람
            public EffectVariant ice;         // 얼음
            // 통합된 속성들 (제거됨):
            // - ground → grass로 통합
            // - thunder → light로 통합
            // - metal → dark로 통합
            public EffectVariant light;       // 빛
            public EffectVariant dark;        // 어둠
            public EffectVariant grass;       // 자연/풀
            public EffectVariant none;        // 무속성/기본

            /// <summary>
            /// 속성 이름으로 이펙트 변형 반환
            /// </summary>
            public EffectVariant GetAttributeVariant(string attributeName)
            {
                return attributeName?.ToLower() switch
                {
                    // 8가지 속성 (통합 후)
                    "fire" or "화염" or "불" => fire,
                    "water" or "물" or "수" => water,
                    "wind" or "바람" or "공기" or "기" => wind,
                    "ice" or "얼음" or "빙" => ice,
                    "ground" or "땅" or "대지" or "흙" or "토" => grass, // ground → grass로 통합
                    "thunder" or "천둥" or "번개" or "뇌" => light, // thunder → light로 통합
                    "metal" or "금속" or "쇠" or "금" => dark, // metal → dark로 통합
                    "light" or "빛" or "광" or "성" => light,
                    "dark" or "어둠" or "암" or "어" => dark,
                    "grass" or "자연" or "풀" or "목" => grass,
                    "none" or "무속성" or "기본" => none,
                    _ => none // 기본값: 알 수 없는 속성은 none으로 처리
                };
            }

            /// <summary>
            /// 모든 속성의 유효성 확인
            /// </summary>
            public bool HasAllValidEffects()
            {
                var variants = new[] { fire, water, wind, ice, light, dark, grass, none }; // ground, thunder, metal 제거 (통합됨)
                return System.Array.TrueForAll(variants, v => v != null && v.HasValidEffect());
            }

            /// <summary>
            /// 설정된 속성 수 반환
            /// </summary>
            public int GetValidAttributeCount()
            {
                var variants = new[] { fire, water, wind, ice, light, dark, grass, none }; // ground, thunder, metal 제거 (통합됨)
                return System.Array.FindAll(variants, v => v != null && v.HasValidEffect()).Length;
            }
        }

        /// <summary>
        /// 단일 이펙트 변형 클래스 (속성 구분 없음)
        /// </summary>
        [System.Serializable]
        public class SimpleVariant
        {
            [Header("단일 이펙트")]
            public GameObject effect;  // 이펙트 프리팹

            /// <summary>
            /// 이펙트 프리팹 반환
            /// </summary>
            public GameObject GetEffect()
            {
                return effect;
            }

            /// <summary>
            /// 유효한 이펙트가 있는지 확인
            /// </summary>
            public bool HasValidEffect()
            {
                return effect != null;
            }
        }

        /// <summary>
        /// 실패 이펙트 전용 변형 클래스 (실패/대실패만)
        /// </summary>
        [System.Serializable]
        public class FailureVariant
        {
            [Header("실패 이펙트 변형")]
            public GameObject failure;        // 실패 이펙트
            public GameObject criticalFailure; // 대실패 이펙트

            /// <summary>
            /// 실패 타입에 따른 이펙트 프리팹 반환
            /// </summary>
            public GameObject GetEffect(bool isCriticalFailure)
            {
                return isCriticalFailure ? (criticalFailure ?? failure) : failure;
            }

            /// <summary>
            /// 유효한 이펙트가 있는지 확인
            /// </summary>
            public bool HasValidEffect()
            {
                return failure != null;
            }
        }

        /// <summary>
        /// 방어 이펙트 전용 클래스 (속성 구분 없음)
        /// </summary>
        [System.Serializable]
        public class DefenseEffects
        {
            [Header("방어 이펙트")]
            public SimpleVariant none;  // 방어 이펙트

            /// <summary>
            /// 방어 이펙트 반환 (속성 무관)
            /// </summary>
            public SimpleVariant GetDefenseVariant()
            {
                return none;
            }

            /// <summary>
            /// 유효한 방어 이펙트가 있는지 확인
            /// </summary>
            public bool HasValidEffect()
            {
                return none != null && none.HasValidEffect();
            }
        }

        /// <summary>
        /// 버프 이펙트 전용 클래스 (속성 구분 없음)
        /// </summary>
        [System.Serializable]
        public class BuffEffects
        {
            [Header("뱤프 이펙트")]
            public SimpleVariant none;  // 뱤프 이펙트

            /// <summary>
            /// 뱤프 이펙트 반환 (속성 무관)
            /// </summary>
            public SimpleVariant GetBuffVariant()
            {
                return none;
            }

            /// <summary>
            /// 유효한 뱤프 이펙트가 있는지 확인
            /// </summary>
            public bool HasValidEffect()
            {
                return none != null && none.HasValidEffect();
            }
        }

        /// <summary>
        /// 힐 이펙트 전용 클래스 (속성 구분 없음)
        /// </summary>
        [System.Serializable]
        public class HealEffects
        {
            [Header("힐 이펙트")]
            public SimpleVariant none;  // 힐 이펙트

            /// <summary>
            /// 힐 이펙트 반환 (속성 무관)
            /// </summary>
            public SimpleVariant GetHealVariant()
            {
                return none;
            }

            /// <summary>
            /// 유효한 힐 이펙트가 있는지 확인
            /// </summary>
            public bool HasValidEffect()
            {
                return none != null && none.HasValidEffect();
            }
        }

        /// <summary>
        /// 실패 이펙트 전용 클래스 (속성 구분 없음)
        /// </summary>
        [System.Serializable]
        public class FailureEffects
        {
            [Header("실패 이펙트")]
            public FailureVariant none;  // 실패/대실패 이펙트

            /// <summary>
            /// 실패 이펙트 반환 (속성 무관)
            /// </summary>
            public FailureVariant GetFailureVariant()
            {
                return none;
            }

            /// <summary>
            /// 유효한 실패 이펙트가 있는지 확인
            /// </summary>
            public bool HasValidEffect()
            {
                return none != null && none.HasValidEffect();
            }
        }

        [Header("액션별 이펙트 그룹")]
        public AttributeEffects attack;   // 공격 이펙트 (속성 11개)
        public DefenseEffects defense;    // 방어 이펙트 (속성 무관)
        public BuffEffects buff;          // 버프 이펙트 (속성 무관)
        public HealEffects heal;          // 힐 이펙트 (속성 무관)
        public FailureEffects failure;    // 실패 이펙트 (속성 무관)

        // 향후 확장: teleport, curse, summon, shield 등

        // 런타임 캐시용 Dictionary
        private Dictionary<string, AttributeEffects> _actionCache;

        /// <summary>
        /// 이펙트 타입 열거형
        /// </summary>
        public enum EffectType
        {
            Basic,      // 기본
            Enhanced,   // 강화
            Critical    // 크리티컬
        }

        /// <summary>
        /// 액션 이름으로 AttributeEffects 반환
        /// attack만 속성 지원, 나머지는 단일 이펙트
        /// </summary>
        public AttributeEffects GetActionEffects(string actionName)
        {
            // defense, buff, heal, failure는 단일 이펙트로 AttributeEffects로 변환
            switch (actionName?.ToLower())
            {
                case "defense":
                    return ConvertDefenseToAttributeEffects();
                case "buff":
                    return ConvertBuffToAttributeEffects();
                case "heal":
                    return ConvertHealToAttributeEffects();
                case "failure":
                    return ConvertFailureToAttributeEffects();
                case "attack":
                default:
                    return attack; // attack만 속성 지원
            }
        }

        /// <summary>
        /// DefenseEffects를 AttributeEffects 형태로 변환
        /// </summary>
        private AttributeEffects ConvertDefenseToAttributeEffects()
        {
            var converted = new AttributeEffects();
            if (defense != null && defense.none != null)
            {
                converted.none = new EffectVariant
                {
                    basic = defense.none.GetEffect()
                };
            }
            return converted;
        }

        /// <summary>
        /// BuffEffects를 AttributeEffects 형태로 변환
        /// </summary>
        private AttributeEffects ConvertBuffToAttributeEffects()
        {
            var converted = new AttributeEffects();
            if (buff != null && buff.none != null)
            {
                converted.none = new EffectVariant
                {
                    basic = buff.none.GetEffect()
                };
            }
            return converted;
        }

        /// <summary>
        /// HealEffects를 AttributeEffects 형태로 변환
        /// </summary>
        private AttributeEffects ConvertHealToAttributeEffects()
        {
            var converted = new AttributeEffects();
            if (heal != null && heal.none != null)
            {
                converted.none = new EffectVariant
                {
                    basic = heal.none.GetEffect()
                };
            }
            return converted;
        }

        /// <summary>
        /// FailureEffects를 AttributeEffects 형태로 변환
        /// </summary>
        private AttributeEffects ConvertFailureToAttributeEffects()
        {
            var converted = new AttributeEffects();
            if (failure != null && failure.none != null)
            {
                // FailureVariant를 EffectVariant로 변환
                converted.none = new EffectVariant
                {
                    basic = failure.none.failure,
                    critical = failure.none.criticalFailure
                };
            }
            return converted;
        }

        /// <summary>
        /// 액션과 속성으로 이펙트 프리팹 반환
        /// failure action의 경우 속성을 무시하고 none 속성만 사용
        /// </summary>
        public GameObject GetEffectPrefab(string actionName, string attributeName, EffectType effectType = EffectType.Basic)
        {
            var actionEffects = GetActionEffects(actionName);
            if (actionEffects == null)
            {
                Debug.LogWarning($"MagicEffectDatabase: 알 수 없는 액션 타입 '{actionName}'");
                return null;
            }

            // defense, buff, heal, failure의 경우 속성을 무시하고 항상 none 사용
            string actionLower = actionName.ToLower();
            string finalAttributeName = (actionLower == "defense" || actionLower == "buff" || actionLower == "heal" || actionLower == "failure") ? "none" : attributeName;

            var attributeVariant = actionEffects.GetAttributeVariant(finalAttributeName);
            if (attributeVariant == null || !attributeVariant.HasValidEffect())
            {
                Debug.LogWarning($"MagicEffectDatabase: '{actionName}:{finalAttributeName}' 이펙트를 찾을 수 없음");
                return null;
            }

            var prefab = attributeVariant.GetEffect(effectType);
            if (prefab == null)
            {
                Debug.LogWarning($"MagicEffectDatabase: '{actionName}:{finalAttributeName}:{effectType}' 이펙트 프리팹이 없음");
            }

            return prefab;
        }

        /// <summary>
        /// 데이터베이스 유효성 검증
        /// </summary>
        [ContextMenu("Validate Database")]
        public void ValidateDatabase()
        {
            var actions = new[] { "attack", "defense", "buff", "heal", "failure" };
            var attributes = new[] { "fire", "water", "wind", "ice", "light", "dark", "grass", "none" }; // ground, thunder, metal 제거 (통합됨)

            int missingCount = 0;
            int totalCount = actions.Length * attributes.Length;

            Debug.Log($"🔍 MagicEffectDatabase 검증 시작 - 총 {totalCount}개 조합 확인");

            foreach (string action in actions)
            {
                var actionEffects = GetActionEffects(action);
                if (actionEffects == null)
                {
                    Debug.LogError($"❌ {action} ActionEffects가 null입니다!");
                    continue;
                }

                Debug.Log($"📋 {action} 액션 검증 중...");
                int actionMissingCount = 0;

                foreach (string attr in attributes)
                {
                    var variant = actionEffects.GetAttributeVariant(attr);
                    if (variant == null || !variant.HasValidEffect())
                    {
                        Debug.LogWarning($"⚠️ Missing effect: {action}:{attr}");
                        missingCount++;
                        actionMissingCount++;
                    }
                }

                int actionValidCount = attributes.Length - actionMissingCount;
                Debug.Log($"✅ {action}: {actionValidCount}/{attributes.Length} 속성 설정 완료");
            }

            // 레거시 호환성 검증
            Debug.Log("🔄 레거시 호환성 검증 중...");
            var legacyAttributes = new[] { "lightning", "magic" };
            foreach (string action in actions)
            {
                var actionEffects = GetActionEffects(action);
                if (actionEffects == null) continue;

                foreach (string attr in legacyAttributes)
                {
                    var variant = actionEffects.GetAttributeVariant(attr);
                    if (variant == null || !variant.HasValidEffect())
                    {
                        Debug.LogWarning($"⚠️ Legacy compatibility issue: {action}:{attr}");
                    }
                }
            }

            float completionRate = ((float)(totalCount - missingCount) / totalCount) * 100f;
            string statusEmoji = completionRate >= 100f ? "🎉" : completionRate >= 80f ? "✅" : completionRate >= 50f ? "⚠️" : "❌";

            Debug.Log($"{statusEmoji} MagicEffectDatabase 검증 완료: {totalCount - missingCount}/{totalCount} 이펙트 설정됨 ({completionRate:F1}%)");

            if (missingCount > 0)
            {
                Debug.LogWarning($"💡 Tip: InitializeAllAttributes() 메서드를 사용하여 누락된 속성을 초기화할 수 있습니다.");
            }
        }

        /// <summary>
        /// 모든 속성의 EffectVariant 초기화 (null 방지)
        /// </summary>
        [ContextMenu("Initialize All Attributes")]
        public void InitializeAllAttributes()
        {
            Debug.Log("🔧 모든 속성 초기화 시작...");

            // Effects 초기화
            if (attack == null) attack = new AttributeEffects();
            if (defense == null) defense = new DefenseEffects();
            if (buff == null) buff = new BuffEffects();
            if (heal == null) heal = new HealEffects();
            if (failure == null) failure = new FailureEffects();

            InitializeAttributeEffects(attack, "attack");
            InitializeDefenseEffects(defense);
            InitializeBuffEffects(buff);
            InitializeHealEffects(heal);
            InitializeFailureEffectsInValidation(failure);

            Debug.Log("✅ 모든 속성 초기화 완료!");
        }

        /// <summary>
        /// AttributeEffects의 모든 필드 초기화
        /// </summary>
        private void InitializeAttributeEffects(AttributeEffects effects, string actionName)
        {
            if (effects == null)
            {
                Debug.LogError($"❌ {actionName} AttributeEffects가 null입니다!");
                return;
            }

            // 8가지 속성 초기화 (통합 후)
            if (effects.fire == null) effects.fire = new EffectVariant();
            if (effects.water == null) effects.water = new EffectVariant();
            if (effects.wind == null) effects.wind = new EffectVariant();
            if (effects.ice == null) effects.ice = new EffectVariant();
            // ground, thunder, metal은 통합되어 더 이상 필요 없음 (grass, light, dark로 통합됨)
            if (effects.light == null) effects.light = new EffectVariant();
            if (effects.dark == null) effects.dark = new EffectVariant();
            if (effects.grass == null) effects.grass = new EffectVariant();
            if (effects.none == null) effects.none = new EffectVariant();
            Debug.Log($"✅ {actionName} 속성 초기화 완료");
        }

        /// <summary>
        /// DefenseEffects 초기화
        /// </summary>
        private void InitializeDefenseEffects(DefenseEffects effects)
        {
            if (effects == null)
            {
                Debug.LogError("❌ defense DefenseEffects가 null입니다!");
                return;
            }

            if (effects.none == null) effects.none = new SimpleVariant();
            Debug.Log("✅ defense 속성 초기화 완료");
        }

        /// <summary>
        /// BuffEffects 초기화
        /// </summary>
        private void InitializeBuffEffects(BuffEffects effects)
        {
            if (effects == null)
            {
                Debug.LogError("❌ buff BuffEffects가 null입니다!");
                return;
            }

            if (effects.none == null) effects.none = new SimpleVariant();
            Debug.Log("✅ buff 속성 초기화 완료");
        }

        /// <summary>
        /// HealEffects 초기화
        /// </summary>
        private void InitializeHealEffects(HealEffects effects)
        {
            if (effects == null)
            {
                Debug.LogError("❌ heal HealEffects가 null입니다!");
                return;
            }

            if (effects.none == null) effects.none = new SimpleVariant();
            Debug.Log("✅ heal 속성 초기화 완료");
        }

        /// <summary>
        /// FailureEffects 초기화 (validation용)
        /// </summary>
        private void InitializeFailureEffectsInValidation(FailureEffects effects)
        {
            if (effects == null)
            {
                Debug.LogError("❌ failure FailureEffects가 null입니다!");
                return;
            }

            // failure은 none 속성만 사용
            if (effects.none == null) effects.none = new FailureVariant();
            Debug.Log("✅ failure 속성 초기화 완료");
        }

        /// <summary>
        /// STT 속성 이름을 표준 속성명으로 변환
        /// </summary>
        public static string NormalizeAttributeName(string attributeName)
        {
            if (string.IsNullOrEmpty(attributeName))
                return "none";

            return attributeName.ToLower() switch
            {
                // 8가지 속성 (통합 후)
                "fire" or "화염" or "불" => "fire",
                "water" or "물" or "수" => "water",
                "wind" or "바람" or "공기" or "기" => "wind",
                "ice" or "얼음" or "빙" => "ice",
                "ground" or "땅" or "대지" or "흙" or "토" => "grass", // ground → grass로 통합
                "thunder" or "천둥" or "번개" or "뇌" => "light", // thunder → light로 통합
                "metal" or "금속" or "쇠" or "금" => "dark", // metal → dark로 통합
                "light" or "빛" or "광" or "성" => "light",
                "dark" or "어둠" or "암" or "어" => "dark",
                "grass" or "자연" or "풀" or "목" => "grass",
                "none" or "무속성" or "기본" => "none",
                _ => "none" // 기본값: 알 수 없는 속성은 none으로 처리
            };
        }

        /// <summary>
        /// 지원되는 모든 속성 이름 목록 반환
        /// </summary>
        public static string[] GetSupportedAttributeNames()
        {
            return new[] { "fire", "water", "wind", "ice", "light", "dark", "grass", "none" }; // ground, thunder, metal 제거 (통합됨)
        }

        /// <summary>
        /// 런타임에서 새로운 액션 타입 추가 (향후 확장용)
        /// </summary>
        public void RegisterAction(string actionName, AttributeEffects effects)
        {
            if (_actionCache == null)
            {
                _actionCache = new Dictionary<string, AttributeEffects>();
            }

            _actionCache[actionName.ToLower()] = effects;
            Debug.Log($"새로운 액션 타입 등록: {actionName}");
        }
    }
}