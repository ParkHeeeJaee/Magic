using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class VolumeControl : MonoBehaviour
{
    // MainMixer를 인스펙터에서 할당받을 변수
    public AudioMixer mainMixer;

    // 각 슬라이더를 인스펙터에서 할당받을 변수 (선택사항)
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;

    void Start()
    {
        // 게임 시작 시 저장된 볼륨 값으로 슬라이더 초기화 (선택사항)
        // 예: masterSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f);
        //      musicSlider.value = PlayerPrefs.GetFloat("MusicVolume", 1f);
        //      sfxSlider.value = PlayerPrefs.GetFloat("SFXVolume", 1f);
    }

    // Master 볼륨 조절 함수
    public void SetMasterVolume(float volume)
    {
        // 슬라이더 값(0.0001 ~ 1)을 데시벨(-80 ~ 0)로 변환
        // Mathf.Log10(volume) * 20 공식을 사용합니다.
        mainMixer.SetFloat("MasterVolume", Mathf.Log10(volume) * 20);
        // PlayerPrefs.SetFloat("MasterVolume", volume); // 볼륨 값 저장 (선택사항)
    }

    // Music 볼륨 조절 함수
    public void SetMusicVolume(float volume)
    {
        mainMixer.SetFloat("MusicVolume", Mathf.Log10(volume) * 20);
        // PlayerPrefs.SetFloat("MusicVolume", volume); // 볼륨 값 저장 (선택사항)
    }

    // SFX 볼륨 조절 함수
    public void SetSFXVolume(float volume)
    {
        mainMixer.SetFloat("SFXVolume", Mathf.Log10(volume) * 20);
        // PlayerPrefs.SetFloat("SFXVolume", volume); // 볼륨 값 저장 (선택사항)
    }
}