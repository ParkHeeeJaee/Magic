using UnityEngine;
using UnityEngine.UI; // Button을 사용하기 위해 필요

// 이 스크립트는 반드시 Button 컴포넌트가 있는 오브젝트에만 붙일 수 있도록 강제합니다.
[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    // 효과음 오디오 클립을 인스펙터에서 직접 지정하고 싶을 때 사용 (선택 사항)
    // public AudioClip customClickSfx;

    private Button button; // 이 스크립트가 붙어있는 오브젝트의 버튼 컴포넌트

    void Start()
    {
        // 1. 내 게임 오브젝트에 붙어있는 Button 컴포넌트를 가져옵니다.
        button = GetComponent<Button>();

        // 2. 버튼의 OnClick 이벤트에 PlaySound 함수를 코드로서 등록(연결)합니다.
        //    이제 이 버튼이 클릭되면 PlaySound 함수가 자동으로 실행됩니다.
        button.onClick.AddListener(PlaySound);
    }

    void PlaySound()
    {
        // 3. 싱글톤 AudioManager를 통해 기본 버튼 클릭 효과음을 재생합니다.
        if (AudioManager.Instance != null)
        {
            // 만약 customClickSfx가 지정되어 있다면 그 소리를, 아니면 기본 소리를 재생
            // AudioClip soundToPlay = (customClickSfx != null) ? customClickSfx : AudioManager.Instance.buttonClickSfx;
            // AudioManager.Instance.PlaySfx(soundToPlay);

            // 일단은 무조건 기본 클릭 소리만 재생하도록 단순화
            AudioManager.Instance.PlaySfx(AudioManager.Instance.buttonClickSfx);
        }
    }
}