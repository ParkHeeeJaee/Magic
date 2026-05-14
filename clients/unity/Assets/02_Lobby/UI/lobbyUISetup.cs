using UnityEngine;
using UnityEngine.UI;
using TMPro; // TMP_InputField를 사용하지 않더라도, 혹시 모를 경우를 위해 유지하는 것이 좋습니다.

public class LobbyUISetup : MonoBehaviour
{
    // 인스펙터에서 이 슬라이더가 어떤 볼륨을 조절할지 선택
    public enum VolumeType
    {
        Master,
        Music,
        SFX
    }
    public VolumeType volumeType;

    private Slider volumeSlider;

    void Start()
    {
        // 1. 이 게임 오브젝트의 Slider 컴포넌트 가져오기
        volumeSlider = GetComponent<Slider>();

        // 2. AudioManager를 찾았는지, Slider 컴포넌트가 있는지 확인
        if (AudioManager.Instance != null && volumeSlider != null)
        {
            // 3. 슬라이더의 onValueChanged 이벤트에 오디오 믹서 조절 함수를 바로 연결
            volumeSlider.onValueChanged.AddListener(UpdateAudioMixer);
        }
        else
        {
            string error = $"❌ [{gameObject.name}] 설정 오류: ";
            if (AudioManager.Instance == null) error += "AudioManager.Instance를 찾을 수 없음! ";
            if (volumeSlider == null) error += "Slider 컴포넌트를 찾을 수 없음!";
            Debug.LogError(error);
        }
    }

    // 슬라이더 값(0.0 ~ 1.0)을 받아 오디오 믹서를 조절하는 함수
    void UpdateAudioMixer(float value)
    {
        switch (volumeType)
        {
            case VolumeType.Master:
                AudioManager.Instance.SetMasterVolume(value);
                break;
            case VolumeType.Music:
                AudioManager.Instance.SetMusicVolume(value);
                break;
            case VolumeType.SFX:
                AudioManager.Instance.SetSFXVolume(value);
                break;
        }
    }
}