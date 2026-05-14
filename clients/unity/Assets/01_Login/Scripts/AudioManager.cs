using UnityEngine;
using UnityEngine.SceneManagement; // <-- 추가: 씬 관리를 위한 네임스페이스
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("오디오 플레이어")]
    public AudioSource bgmPlayer;
    public AudioSource sfxPlayer;

    [Header("BGM")]
    public AudioClip loginBgm;  // 로그인 씬용 BGM
    public AudioClip lobbyBgm;  // 로비 씬용 BGM

    [Header("SFX")]
    public AudioClip buttonClickSfx;

    // [ 추가할 부분 2: 오디오 믹서 변수와 조절 함수 ]
    public AudioMixer mainMixer; // 인스펙터에서 연결할 Audio Mixer

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("✅ 오디오 매니저 초기화 완료.");

            // ✅ 수정: 씬이 로드될 때 'OnSceneLoaded' 함수를 호출하도록 등록
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ✅ 추가: 스크립트가 파괴될 때 이벤트 등록을 해제합니다.
    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    // ✅ 수정: 씬이 로드될 때 자동으로 호출되는 함수
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopBgm(); // 기존 BGM을 멈춤

        // 씬별 BGM 재생
        if (scene.name == "LoginScene")
        {
            if (loginBgm != null)
            {
                PlayBgm(loginBgm);
                Debug.Log("🎵 로그인 씬 BGM 재생 시작");
            }
            else
            {
                Debug.LogWarning("⚠️ 로그인 BGM이 설정되지 않았습니다!");
            }
        }
        else if (scene.name == "LobbyScene")
        {
            if (lobbyBgm != null)
            {
                PlayBgm(lobbyBgm);
                Debug.Log("🎵 로비 씬 BGM 재생 시작");
            }
            else
            {
                Debug.LogWarning("⚠️ 로비 BGM이 설정되지 않았습니다!");
            }
        }
        else
        {
            Debug.Log($"🔇 {scene.name}: BGM 설정되지 않음");
        }
    }

    void Start()
    {
        // Start 함수는 게임이 처음 시작될 때 한 번만 호출되도록 둡니다.
        Debug.Log("🎵 AudioManager 시작 - 씬별 BGM 관리 모드");

        // Start에서는 BGM을 자동 재생하지 않음 (OnSceneLoaded에서 처리)
        if (bgmPlayer == null)
        {
            Debug.LogError("❌ 오류: BGM 플레이어가 연결되지 않았습니다!");
        }
        
        if (loginBgm == null)
        {
            Debug.LogWarning("⚠️ 경고: 로그인 BGM이 설정되지 않았습니다!");
        }
        
        if (lobbyBgm == null)
        {
            Debug.LogWarning("⚠️ 경고: 로비 BGM이 설정되지 않았습니다!");
        }
    }

    public void PlayBgm(AudioClip clip)
    {
        if (bgmPlayer != null && bgmPlayer.clip != clip)
        {
            bgmPlayer.clip = clip;
            bgmPlayer.Play();
            Debug.Log("▶️ BGM 재생: " + clip.name);
        }
    }

    // ✅ 추가: BGM 재생을 멈추는 함수
    public void StopBgm()
    {
        if (bgmPlayer != null)
        {
            bgmPlayer.Stop();
            Debug.Log("🎶 BGM 재생 중지.");
        }
    }

    public void PlaySfx(AudioClip clip)
    {
        if (sfxPlayer != null && clip != null)
        {
            sfxPlayer.PlayOneShot(clip);
            Debug.Log("💥 SFX 재생: " + clip.name);
        }
        else
        {
            Debug.LogWarning("⚠️ SFX 플레이어 또는 오디오 클립이 할당되지 않았습니다.");
        }
    }

    public void SetMasterVolume(float volume)
    {
        // 슬라이더 값(0.0001~1)을 데시벨(-80~0)로 변환
        mainMixer.SetFloat("MasterVolume", Mathf.Log10(volume) * 20);
    }

    public void SetMusicVolume(float volume)
    {
        mainMixer.SetFloat("MusicVolume", Mathf.Log10(volume) * 20);
    }

    public void SetSFXVolume(float volume)
    {
        mainMixer.SetFloat("SFXVolume", Mathf.Log10(volume) * 20);
    }
}