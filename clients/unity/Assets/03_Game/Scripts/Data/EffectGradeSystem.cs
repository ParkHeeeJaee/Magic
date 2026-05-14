using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 최종 데미지를 기반으로 한 이펙트 등급 시스템
    /// </summary>
    public static class EffectGradeSystem
    {
        /// <summary>
        /// 이펙트 등급 열거형
        /// </summary>
        public enum EffectGrade
        {
            Basic,      // 기본 (낮은 점수)
            Enhanced,   // 강화 (중간 점수)
            Critical    // 크리티컬 (높은 점수)
        }

        /// <summary>
        /// 데미지 임계값 설정 (최종 데미지 기준)
        /// </summary>
        public static class DamageThresholds
        {
            public const float ENHANCED_THRESHOLD = 50f;   // 51~80 데미지 → Enhanced
            public const float CRITICAL_THRESHOLD = 80f;   // 80 초과 → Critical
        }

        /// <summary>
        /// STT 점수 임계값 설정 (0.0~5.0 범위)
        /// </summary>
        public static class STTThresholds
        {
            public const float ENHANCED_THRESHOLD = 2.5f;  // 2.5~4.0 점수 → Enhanced
            public const float CRITICAL_THRESHOLD = 4.0f;  // 4.0 초과 → Critical
        }

        /// <summary>
        /// 등급별 효과 배율 설정
        /// </summary>
        public static class GradeMultipliers
        {
            public const float BASIC_MULTIPLIER = 1.0f;     // 기본 100%
            public const float ENHANCED_MULTIPLIER = 1.1f;  // 강화 110%
            public const float CRITICAL_MULTIPLIER = 1.3f;  // 크리티컬 130%
        }

        /// <summary>
        /// 최종 데미지를 이펙트 등급으로 변환
        /// </summary>
        /// <param name="finalDamage">최종 데미지</param>
        /// <returns>해당하는 이펙트 등급</returns>
        public static EffectGrade GetEffectGrade(float finalDamage)
        {
            if (finalDamage > DamageThresholds.CRITICAL_THRESHOLD)
            {
                return EffectGrade.Critical;
            }
            else if (finalDamage > DamageThresholds.ENHANCED_THRESHOLD)
            {
                return EffectGrade.Enhanced;
            }
            else
            {
                return EffectGrade.Basic;
            }
        }

        /// <summary>
        /// STT 점수를 이펙트 등급으로 변환 (0.0~5.0 범위)
        /// </summary>
        /// <param name="sttScore">STT 점수 (0.0~5.0)</param>
        /// <returns>해당하는 이펙트 등급</returns>
        public static EffectGrade GetEffectGradeFromSTT(float sttScore)
        {
            if (sttScore > STTThresholds.CRITICAL_THRESHOLD)
            {
                return EffectGrade.Critical;
            }
            else if (sttScore > STTThresholds.ENHANCED_THRESHOLD)
            {
                return EffectGrade.Enhanced;
            }
            else
            {
                return EffectGrade.Basic;
            }
        }

        /// <summary>
        /// 등급에 따른 효과 배율 반환
        /// </summary>
        /// <param name="grade">이펙트 등급</param>
        /// <returns>효과 배율</returns>
        public static float GetEffectMultiplier(EffectGrade grade)
        {
            return grade switch
            {
                EffectGrade.Basic => GradeMultipliers.BASIC_MULTIPLIER,
                EffectGrade.Enhanced => GradeMultipliers.ENHANCED_MULTIPLIER,
                EffectGrade.Critical => GradeMultipliers.CRITICAL_MULTIPLIER,
                _ => GradeMultipliers.BASIC_MULTIPLIER
            };
        }

        /// <summary>
        /// 등급을 MagicEffectDatabase.EffectType으로 변환
        /// </summary>
        /// <param name="grade">이펙트 등급</param>
        /// <returns>MagicEffectDatabase.EffectType</returns>
        public static MagicEffectDatabase.EffectType GetEffectType(EffectGrade grade)
        {
            return grade switch
            {
                EffectGrade.Basic => MagicEffectDatabase.EffectType.Basic,
                EffectGrade.Enhanced => MagicEffectDatabase.EffectType.Enhanced,
                EffectGrade.Critical => MagicEffectDatabase.EffectType.Critical,
                _ => MagicEffectDatabase.EffectType.Basic
            };
        }

        /// <summary>
        /// 등급별 로그 메시지용 이모지 반환
        /// </summary>
        /// <param name="grade">이펙트 등급</param>
        /// <returns>등급 표시 이모지</returns>
        public static string GetGradeEmoji(EffectGrade grade)
        {
            return grade switch
            {
                EffectGrade.Basic => "⚪",      // 기본
                EffectGrade.Enhanced => "🟡",  // 강화
                EffectGrade.Critical => "🔴",  // 크리티컬
                _ => "⚪"
            };
        }

        /// <summary>
        /// 등급별 이름 반환 (한글)
        /// </summary>
        /// <param name="grade">이펙트 등급</param>
        /// <returns>등급 이름</returns>
        public static string GetGradeName(EffectGrade grade)
        {
            return grade switch
            {
                EffectGrade.Basic => "기본",
                EffectGrade.Enhanced => "강화",
                EffectGrade.Critical => "크리티컬",
                _ => "기본"
            };
        }

        /// <summary>
        /// 데미지와 등급 정보를 포함한 상세 로그 메시지 생성
        /// </summary>
        /// <param name="damage">최종 데미지</param>
        /// <param name="grade">결정된 등급</param>
        /// <param name="actionType">액션 타입</param>
        /// <param name="attrType">속성 타입</param>
        /// <returns>상세 로그 메시지</returns>
        public static string GetGradeLogMessage(float damage, EffectGrade grade, string actionType, string attrType)
        {
            string emoji = GetGradeEmoji(grade);
            string gradeName = GetGradeName(grade);
            float multiplier = GetEffectMultiplier(grade);

            return $"{emoji} {actionType}:{attrType} {gradeName} (데미지:{damage:F1} | 배율:{multiplier:F1}x)";
        }

        /// <summary>
        /// STT 점수와 등급 정보를 포함한 상세 로그 메시지 생성
        /// </summary>
        /// <param name="sttScore">STT 점수</param>
        /// <param name="grade">결정된 등급</param>
        /// <param name="actionType">액션 타입</param>
        /// <param name="attrType">속성 타입</param>
        /// <returns>상세 로그 메시지</returns>
        public static string GetSTTGradeLogMessage(float sttScore, EffectGrade grade, string actionType, string attrType)
        {
            string emoji = GetGradeEmoji(grade);
            string gradeName = GetGradeName(grade);
            float multiplier = GetEffectMultiplier(grade);

            return $"{emoji} {actionType}:{attrType} {gradeName} (점수:{sttScore:F1} | 배율:{multiplier:F1}x)";
        }

        /// <summary>
        /// 개발자용 데미지 임계값 테스트 메서드
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void TestDamageThresholds()
        {
            Debug.Log("=== Damage Threshold Test ===");

            float[] testDamages = { 10f, 30f, 50f, 51f, 70f, 80f, 81f, 100f, 150f };

            foreach (float damage in testDamages)
            {
                var grade = GetEffectGrade(damage);
                var message = GetGradeLogMessage(damage, grade, "test", "magic");
                Debug.Log($"Damage {damage:F1} → {message}");
            }
        }

        /// <summary>
        /// 개발자용 STT 점수 임계값 테스트 메서드
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void TestSTTThresholds()
        {
            Debug.Log("=== STT Score Threshold Test ===");

            float[] testScores = { 0f, 1f, 2f, 2.5f, 3f, 4f, 4.5f, 5f };

            foreach (float score in testScores)
            {
                var grade = GetEffectGradeFromSTT(score);
                var message = GetSTTGradeLogMessage(score, grade, "attack", "fire");
                Debug.Log($"STT Score {score:F1} → {message}");
            }
        }
    }
}