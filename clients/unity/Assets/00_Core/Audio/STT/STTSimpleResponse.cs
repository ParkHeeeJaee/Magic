using System;
using UnityEngine;
using Starter.ThirdPersonCharacter;

/// <summary>
/// 새로운 간소화된 STT 서버 응답 구조체
/// { "action": "attack", "attr": "fire", "score": 35 }
/// </summary>
[Serializable]
public class STTSimpleResponse
{
    // 데미지 기반 이펙트 등급 임계값 (최종 데미지 기준)
    private const float CRITICAL_DAMAGE_THRESHOLD = 80f;   // 크리티컬 효과 임계값 (데미지 > 80)
    private const float ENHANCED_DAMAGE_THRESHOLD = 50f;   // 강화 효과 임계값 (데미지 51~80)

    public string action = "";      // "attack", "defense", "heal", "buff" 등
    public string attr = "";        // "fire", "water", "ice", "wind" 등
    public float score = 0f;        // 점수 (0-100)

    // 서버 응답에 포함된 추가 필드들 (호환성을 위해)
    public string transcript = "";  // 음성 인식 결과 텍스트
    public bool valid = false;      // 응답 유효성
    public string error = null;     // 오류 메시지

    /// <summary>
    /// JSON 문자열로부터 STTSimpleResponse 생성
    /// </summary>
    public static STTSimpleResponse FromJson(string json)
    {
        try
        {
            return JsonUtility.FromJson<STTSimpleResponse>(json);
        }
        catch (Exception)
        {
            return null; // 파싱 실패 시 null 반환
        }
    }

    /// <summary>
    /// 유효한 응답인지 확인
    /// </summary>
    public bool IsValid()
    {
        // STT 서버 응답 유효성 검증 - 핵심 데이터 존재 여부 확인
        return !string.IsNullOrEmpty(action) &&
               !string.IsNullOrEmpty(attr) &&
               score >= 0f &&
               string.IsNullOrEmpty(error);      // error가 없어야 함
               // valid 조건 제거 (서버에서 valid=false 응답하는 문제 회피)
    }

    /// <summary>
    /// 대실패 여부 확인 (action="meaningless" AND valid=false)
    /// </summary>
    public bool IsCriticalFailure()
    {
        return action == "meaningless" && valid == false;
    }

    /// <summary>
    /// 실패 여부 확인 (action="meaningless"인 경우에만, valid는 서버 문제로 신뢰하지 않음)
    /// </summary>
    public bool IsFailure()
    {
        // action="meaningless"만으로 실패 판정 (valid 필드는 서버에서 부정확하게 응답하는 경우가 있음)
        bool isMeaningless = action == "meaningless";

        // 대실패가 아닌 일반 실패: action="meaningless" AND valid=true
        // (대실패는 IsCriticalFailure에서 별도 처리: action="meaningless" AND valid=false)
        return isMeaningless && valid == true;
    }

    /// <summary>
    /// 최종 데미지를 기반으로 이펙트 등급 결정
    /// </summary>
    public static MagicEffectDatabase.EffectType GetEffectTypeFromDamage(float finalDamage)
    {
        if (finalDamage > CRITICAL_DAMAGE_THRESHOLD) return MagicEffectDatabase.EffectType.Critical;
        if (finalDamage > ENHANCED_DAMAGE_THRESHOLD) return MagicEffectDatabase.EffectType.Enhanced;
        return MagicEffectDatabase.EffectType.Basic;
    }

    /// <summary>
    /// 점수를 직접 배율로 사용 (정규화 없음)
    /// </summary>
    public float GetEffectMultiplier()
    {
        return score;
    }

    /// <summary>
    /// 점수를 기반으로 이펙트 등급 반환
    /// </summary>
    public EffectGradeSystem.EffectGrade GetEffectGrade()
    {
        return EffectGradeSystem.GetEffectGradeFromSTT(score);
    }

    /// <summary>
    /// 점수를 기반으로 이펙트 타입 반환
    /// </summary>
    public MagicEffectDatabase.EffectType GetEffectType()
    {
        var grade = GetEffectGrade();
        return EffectGradeSystem.GetEffectType(grade);
    }

    /// <summary>
    /// 최종 데미지를 기반으로 이펙트 등급 반환
    /// </summary>
    public static EffectGradeSystem.EffectGrade GetEffectGradeFromDamage(float finalDamage)
    {
        if (finalDamage > CRITICAL_DAMAGE_THRESHOLD) return EffectGradeSystem.EffectGrade.Critical;
        if (finalDamage > ENHANCED_DAMAGE_THRESHOLD) return EffectGradeSystem.EffectGrade.Enhanced;
        return EffectGradeSystem.EffectGrade.Basic;
    }

    public override string ToString()
    {
        return $"STTSimpleResponse(action:{action}, attr:{attr}, score:{score:F1}, valid:{valid}, transcript:\"{transcript}\")";
    }
}