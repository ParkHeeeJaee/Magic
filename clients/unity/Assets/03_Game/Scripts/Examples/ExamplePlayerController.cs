// Scripts/Examples/ExamplePlayerController.cs
using UnityEngine;

/// <summary>
/// 예시: 플레이어 컨트롤러에서 이벤트 시스템 사용법
/// </summary>
public class ExamplePlayerController : MonoBehaviour
{
    [Header("Player Stats")]
    public float maxHp = 100f;
    public float maxMana = 100f;

    private float currentHp;
    private float currentMana;

    private void Start()
    {
        // 초기값 설정
        currentHp = maxHp;
        currentMana = maxMana;

        // UI 업데이트
        GameEvents.PlayerHpChanged(currentHp, maxHp);
        GameEvents.PlayerManaChanged(currentMana, maxMana);
    }

    /// <summary>
    /// 데미지 받기 (예시)
    /// </summary>
    public void TakeDamage(float damage)
    {
        currentHp = Mathf.Max(0, currentHp - damage);

        // 이벤트로 UI 업데이트 알림
        GameEvents.PlayerHpChanged(currentHp, maxHp);

        if (currentHp <= 0)
        {
            GameEvents.GameResult("패배!");
            GameEvents.GameEnded();
        }
    }

    /// <summary>
    /// 마나 사용 (예시)
    /// </summary>
    public void UseMana(float amount)
    {
        if (currentMana >= amount)
        {
            currentMana -= amount;
            GameEvents.PlayerManaChanged(currentMana, maxMana);
        }
    }

    /// <summary>
    /// 스킬 캐스팅 시뮬레이션 (예시)
    /// </summary>
    public void StartCasting()
    {
        GameEvents.CastingStarted();
        StartCoroutine(CastingCoroutine());
    }

    private System.Collections.IEnumerator CastingCoroutine()
    {
        float castTime = 3f;
        float elapsed = 0f;

        while (elapsed < castTime)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / castTime;

            GameEvents.CastingProgressChanged(progress);
            yield return null;
        }

        GameEvents.CastingCompleted();
    }
}