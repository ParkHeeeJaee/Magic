using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.Events; // UnityEvent를 사용하기 위해 필요

public class CountdownController : MonoBehaviour
{
    [Header("UI 요소")]
    [Tooltip("숫자와 텍스트가 표시될 TextMeshPro UI")]
    public TextMeshProUGUI countdownText;

    [Header("카운트다운 설정")]
    [Tooltip("카운트다운 시작 숫자")]
    public int countdownFrom = 3;
    [Tooltip("마지막에 표시될 텍스트")]
    public string fightText = "FIGHT!";

    [Header("색상 설정")]
    public Color numberColor = Color.white;
    public Color fightTextColor = Color.red;

    [Header("사운드 설정")]
    public AudioSource audioSource;
    // ▼▼▼ 아래 두 줄을 한 줄로 변경합니다. ▼▼▼
    // public AudioClip countSound;
    // public AudioClip fightSound;
    [Tooltip("3, 2, 1, FIGHT! 음성이 모두 포함된 오디오 클립")]
    public AudioClip countdownSequenceSound;
    
    [Header("이벤트")]
    [Tooltip("카운트다운이 모두 끝났을 때 호출될 이벤트")]
    public UnityEvent OnCountdownFinished;

    // ▼▼▼ Start() 대신 OnEnable()을 사용합니다. ▼▼▼
    // 이 오브젝트가 활성화될 때마다 카운트다운이 시작됩니다.
    void OnEnable()
    {
        // 게임이 시작되면 바로 카운트다운을 실행합니다.
        StartCountdown();
    }

    // 외부(예: GameManager)에서 호출할 수 있는 공개 함수
    public void StartCountdown()
    {
        // ▼▼▼ 카운트다운 시작과 동시에 전체 시퀀스 음성 재생 ▼▼▼
        if (audioSource && countdownSequenceSound)
        {
            audioSource.PlayOneShot(countdownSequenceSound);
        }
        StartCoroutine(CountdownCoroutine());
    }

    private IEnumerator CountdownCoroutine()
    {
        // 시작 전에 텍스트 오브젝트가 활성화되어 있는지 확인
        if(countdownText != null) countdownText.gameObject.SetActive(true);

        // 1. 숫자 카운트다운
        for (int i = countdownFrom; i > 0; i--)
        {
            countdownText.text = i.ToString();
            countdownText.color = numberColor;
            // ▼▼▼ 개별 사운드 재생 코드를 삭제합니다. ▼▼▼
            
            // 여기에 스케일 애니메이션 등을 추가하면 더 역동적입니다.
            // 예: AnimateText();
            yield return new WaitForSeconds(1f);
        }

        // 2. FIGHT! 텍스트 표시
        countdownText.text = fightText;
        countdownText.color = fightTextColor;
        // ▼▼▼ 개별 사운드 재생 코드를 삭제합니다. ▼▼▼
        // 예: AnimateText();

        yield return new WaitForSeconds(1f);

        // 3. 카운트다운 UI 숨기기
        gameObject.SetActive(false);
        
        // 4. 게임 시작 신호 보내기!
        OnCountdownFinished.Invoke();
    }
}