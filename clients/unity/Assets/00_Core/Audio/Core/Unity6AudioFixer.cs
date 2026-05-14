using UnityEngine;
using Unity.Services.Vivox;
using System.Collections;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// Unity 6.x 전용 오디오 권한 및 설정 수정 도구
    /// </summary>
    public class Unity6AudioFixer : MonoBehaviour
    {
        [Header("Unity 6 Audio Fix")]
        [SerializeField] private bool enableDebugLogs = true;
        [SerializeField] private float retryInterval = 2f;
        [SerializeField] private int maxRetries = 5;

        private int currentRetries = 0;
        private bool audioFixed = false;

        private void Start()
        {
            StartCoroutine(FixUnity6AudioPermissions());
        }

        private IEnumerator FixUnity6AudioPermissions()
        {
            DebugLog("Unity 6 오디오 권한 수정 시작...");

            // Vivox 초기화 대기
            while (VivoxService.Instance == null)
            {
                yield return new WaitForSeconds(0.5f);
            }

            DebugLog("Vivox 인스턴스 확인됨, 채널 연결 대기...");

            // 채널 연결 대기
            while (VivoxService.Instance.ActiveChannels.Count == 0)
            {
                yield return new WaitForSeconds(0.5f);
            }

            DebugLog("채널 연결 확인됨, Unity 6 오디오 수정 시도...");

            // Unity 6 특수 오디오 권한 요청
            yield return StartCoroutine(RequestUnity6AudioPermissions());
        }

        private IEnumerator RequestUnity6AudioPermissions()
        {
            while (currentRetries < maxRetries && !audioFixed)
            {
                DebugLog($"Unity 6 오디오 권한 시도 {currentRetries + 1}/{maxRetries}");

                // Unity 6에서 마이크 권한 강제 요청
                if (Application.HasUserAuthorization(UserAuthorization.Microphone) == false)
                {
                    DebugLog("마이크 권한 요청 중...");
                    yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
                    
                    if (Application.HasUserAuthorization(UserAuthorization.Microphone))
                    {
                        DebugLog("✅ 마이크 권한 획득 성공");
                    }
                    else
                    {
                        DebugLog("❌ 마이크 권한 획득 실패");
                        currentRetries++;
                        yield return new WaitForSeconds(retryInterval);
                        continue;
                    }
                }
                else
                {
                    DebugLog("✅ 마이크 권한 이미 있음");
                }

                // Unity 6 오디오 장치 강제 활성화
                yield return StartCoroutine(ForceActivateAudioDevices());

                // 성공 확인
                yield return new WaitForSeconds(1f);
                CheckAudioStatus();

                if (audioFixed)
                {
                    DebugLog("🎉 Unity 6 오디오 수정 완료!");
                    break;
                }

                currentRetries++;
                yield return new WaitForSeconds(retryInterval);
            }

            if (!audioFixed && currentRetries >= maxRetries)
            {
                DebugLog("⚠️ Unity 6 오디오 수정 최대 시도 초과");
                DebugLog("💡 수동 해결책:");
                DebugLog("  1. Windows 설정 > 앱 > Unity > 권한 > 마이크 ON");
                DebugLog("  2. Unity Player Settings > Publishing Settings > Capabilities 확인");
                DebugLog("  3. exe 파일을 관리자 권한으로 실행");
            }
        }

        private IEnumerator ForceActivateAudioDevices()
        {
            DebugLog("Unity 6 오디오 장치 활성화 시도...");

            // Unity 6에서 Microphone 클래스 강제 초기화
            var microphones = Microphone.devices;
            DebugLog($"감지된 마이크 장치: {microphones.Length}개");

            foreach (var micName in microphones)
            {
                DebugLog($"  마이크: {micName}");
            }

            // 기본 마이크로 테스트 녹음 시도 (Unity 6 권한 활성화)
            if (microphones.Length > 0)
            {
                var defaultMic = microphones[0];
                DebugLog($"기본 마이크 '{defaultMic}'로 테스트 녹음 시도...");

                AudioClip clip = null;
                bool recordingSuccess = false;
                
                // try-catch 밖에서 녹음 시도
                try
                {
                    clip = Microphone.Start(defaultMic, false, 1, 44100);
                    recordingSuccess = true;
                }
                catch (System.Exception ex)
                {
                    DebugLog($"❌ 마이크 시작 실패: {ex.Message}");
                    recordingSuccess = false;
                }

                if (recordingSuccess)
                {
                    // yield는 try-catch 밖에서
                    yield return new WaitForSeconds(0.1f);
                    
                    try
                    {
                        Microphone.End(defaultMic);
                        
                        if (clip != null)
                        {
                            DebugLog("✅ Unity 6 마이크 액세스 성공");
                            audioFixed = true;
                            DestroyImmediate(clip);
                        }
                        else
                        {
                            DebugLog("❌ Unity 6 마이크 액세스 실패");
                        }
                    }
                    catch (System.Exception ex)
                    {
                        DebugLog($"❌ 마이크 종료 실패: {ex.Message}");
                        if (clip != null)
                        {
                            DestroyImmediate(clip);
                        }
                    }
                }
            }
            else
            {
                DebugLog("❌ 마이크 장치가 감지되지 않음");
            }
        }

        private void CheckAudioStatus()
        {
            bool hasMicrophoneAuth = Application.HasUserAuthorization(UserAuthorization.Microphone);
            int microphoneCount = Microphone.devices.Length;
            
            DebugLog("=== Unity 6 오디오 상태 ===");
            DebugLog($"마이크 권한: {(hasMicrophoneAuth ? "✅ 있음" : "❌ 없음")}");
            DebugLog($"마이크 장치: {microphoneCount}개");
            
            try
            {
                DebugLog($"Vivox 채널: {VivoxService.Instance.ActiveChannels.Count}개");
            }
            catch (System.Exception ex)
            {
                DebugLog($"Vivox 상태 확인 실패: {ex.Message}");
            }

            audioFixed = hasMicrophoneAuth && microphoneCount > 0;
        }

        private void DebugLog(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[Unity6AudioFixer] {message}");
            }
        }

        [ContextMenu("Manual Audio Fix")]
        public void ManualAudioFix()
        {
            StartCoroutine(RequestUnity6AudioPermissions());
        }
    }
}