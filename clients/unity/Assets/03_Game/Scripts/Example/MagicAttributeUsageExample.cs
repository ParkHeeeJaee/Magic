using UnityEngine;
using Starter.ThirdPersonCharacter;

namespace Starter.Example
{
    /// <summary>
    /// 마법 속성 시스템 사용 예제
    /// STT 서버에서 받은 데이터를 이용해 마법 이펙트를 생성하는 방법을 보여줍니다.
    /// </summary>
    public class MagicAttributeUsageExample : MonoBehaviour
    {
        [Header("필수 컴포넌트")]
        [SerializeField] private MagicEffectDatabase magicDatabase;

        [Header("테스트용 STT 데이터")]
        [SerializeField] private string sampleTranscript = "파이어볼 공격!";
        [SerializeField] private string sampleAction = "attack";
        [SerializeField] private string sampleAttr = "fire";
        [SerializeField] private float sampleScore = 1.8f;
        [SerializeField] private bool sampleValid = true;

        private void Start()
        {
            if (magicDatabase == null)
            {
                Debug.LogError("❌ MagicEffectDatabase가 할당되지 않았습니다!");
                return;
            }

            // 예제 실행
            ExampleSTTProcessing();
        }

        /// <summary>
        /// STT 데이터 처리 예제
        /// </summary>
        private void ExampleSTTProcessing()
        {
            Debug.Log("🎮 STT 마법 속성 시스템 예제 시작");

            // 1. STT 서버 응답 시뮬레이션
            var sttResponse = CreateSampleSTTResponse();
            Debug.Log($"📡 STT 응답: {sttResponse}");

            // 2. 속성 정규화
            string normalizedAttr = MagicEffectDatabase.NormalizeAttributeName(sampleAttr);
            Debug.Log($"🔤 속성 정규화: '{sampleAttr}' → '{normalizedAttr}'");

            // 3. 이펙트 등급 결정
            var grade = sttResponse.GetEffectGrade();
            var effectType = EffectGradeSystem.GetEffectType(grade);
            Debug.Log($"📊 이펙트 등급: {EffectGradeSystem.GetGradeName(grade)} {EffectGradeSystem.GetGradeEmoji(grade)}");

            // 4. 이펙트 프리팹 가져오기
            var effectPrefab = magicDatabase.GetEffectPrefab(sampleAction, normalizedAttr, effectType);

            if (effectPrefab != null)
            {
                Debug.Log($"✅ 이펙트 프리팹 발견: {effectPrefab.name}");

                // 5. 이펙트 생성 (예제)
                CreateMagicEffect(effectPrefab, sttResponse);
            }
            else
            {
                Debug.LogWarning($"❌ 이펙트 프리팹을 찾을 수 없음: {sampleAction}:{normalizedAttr}:{effectType}");

                // 기본 이펙트로 대체
                var fallbackPrefab = magicDatabase.GetEffectPrefab(sampleAction, "none", MagicEffectDatabase.EffectType.Basic);
                if (fallbackPrefab != null)
                {
                    Debug.Log($"💡 기본 이펙트로 대체: {fallbackPrefab.name}");
                    CreateMagicEffect(fallbackPrefab, sttResponse);
                }
            }

            // 6. 모든 지원 속성 출력
            ShowSupportedAttributes();
        }

        /// <summary>
        /// 샘플 STT 응답 생성
        /// </summary>
        private STTSimpleResponse CreateSampleSTTResponse()
        {
            return new STTSimpleResponse
            {
                transcript = sampleTranscript,
                score = sampleScore,
                action = sampleAction,
                valid = sampleValid,
                attr = sampleAttr,
                error = null
            };
        }

        /// <summary>
        /// 마법 이펙트 생성 예제
        /// </summary>
        private void CreateMagicEffect(GameObject effectPrefab, STTSimpleResponse sttResponse)
        {
            // 이펙트 생성 위치 (플레이어 위치 + 오프셋)
            Vector3 spawnPosition = transform.position + Vector3.up * 2f;

            // 이펙트 인스턴스 생성
            var effectInstance = Instantiate(effectPrefab, spawnPosition, Quaternion.identity);

            // 기본 이펙트 설정
            SetupBasicEffect(effectInstance, sttResponse);

            // 등급에 따른 효과 배율 적용
            var grade = sttResponse.GetEffectGrade();
            float multiplier = EffectGradeSystem.GetEffectMultiplier(grade);
            ApplyGradeMultiplier(effectInstance, multiplier);

            Debug.Log($"🎆 마법 이펙트 생성 완료: {effectInstance.name} (배율: {multiplier:F1}x)");

            // 일정 시간 후 제거
            Destroy(effectInstance, 5f);
        }

        /// <summary>
        /// 기본 이펙트 설정
        /// </summary>
        private void SetupBasicEffect(GameObject effect, STTSimpleResponse sttResponse)
        {
            Debug.Log($"🎨 기본 이펙트 설정: {sttResponse.action}:{sttResponse.attr}, 점수: {sttResponse.score}");

            // 파티클 시스템 색상 변경 (속성에 따라)
            var particleSystem = effect.GetComponent<ParticleSystem>();
            if (particleSystem != null)
            {
                var main = particleSystem.main;
                main.startColor = GetAttributeColor(sttResponse.attr);
            }

            // 크기 조정 (점수에 비례)
            float scale = Mathf.Clamp(sttResponse.score / 2f, 0.5f, 2f);
            effect.transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// 등급 배율 적용
        /// </summary>
        private void ApplyGradeMultiplier(GameObject effect, float multiplier)
        {
            // 파티클 수 조정
            var particleSystem = effect.GetComponent<ParticleSystem>();
            if (particleSystem != null)
            {
                var emission = particleSystem.emission;
                emission.rateOverTime = emission.rateOverTime.constant * multiplier;
            }

            // 이펙트 크기 조정
            effect.transform.localScale *= multiplier;
        }

        /// <summary>
        /// 속성별 색상 반환
        /// </summary>
        private Color GetAttributeColor(string attribute)
        {
            return attribute switch
            {
                "fire" => Color.red,
                "water" => Color.blue,
                "wind" => Color.cyan,
                "ice" => Color.white,
                "ground" => new Color(0.6f, 0.4f, 0.2f), // 갈색
                "thunder" => Color.yellow,
                "metal" => Color.gray,
                "light" => Color.white,
                "dark" => Color.black,
                "grass" => Color.green,
                "none" => Color.magenta,
                _ => Color.white
            };
        }

        /// <summary>
        /// 지원되는 속성 목록 출력
        /// </summary>
        private void ShowSupportedAttributes()
        {
            Debug.Log("🌈 지원되는 속성 목록:");
            var attributes = MagicEffectDatabase.GetSupportedAttributeNames();

            foreach (string attr in attributes)
            {
                Color attrColor = GetAttributeColor(attr);
                Debug.Log($"  • {attr} (색상: {attrColor})");
            }
        }

        /// <summary>
        /// Unity Editor에서 테스트 실행
        /// </summary>
        [ContextMenu("Run Example")]
        public void RunExample()
        {
            ExampleSTTProcessing();
        }

        /// <summary>
        /// 모든 속성에 대한 간단한 테스트
        /// </summary>
        [ContextMenu("Test All Attributes")]
        public void TestAllAttributes()
        {
            if (magicDatabase == null)
            {
                Debug.LogError("❌ MagicEffectDatabase가 할당되지 않았습니다!");
                return;
            }

            Debug.Log("🧪 모든 속성 테스트 시작");

            var attributes = MagicEffectDatabase.GetSupportedAttributeNames();

            foreach (string attr in attributes)
            {
                // 각 속성에 대해 attack 액션 테스트
                var prefab = magicDatabase.GetEffectPrefab("attack", attr, MagicEffectDatabase.EffectType.Basic);
                string status = prefab != null ? "✅" : "❌";
                string prefabName = prefab?.name ?? "null";

                Debug.Log($"  {status} attack:{attr} → {prefabName}");

                // 정규화 테스트도 함께
                string normalized = MagicEffectDatabase.NormalizeAttributeName(attr);
                if (normalized != attr)
                {
                    Debug.Log($"    🔤 정규화: {attr} → {normalized}");
                }
            }

            Debug.Log("🎉 모든 속성 테스트 완료");
        }
    }
}