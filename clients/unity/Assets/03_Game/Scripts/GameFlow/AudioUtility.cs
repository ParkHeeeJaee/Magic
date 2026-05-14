using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 오디오 관련 유틸리티 클래스
    /// AudioClip 검증, 재생, 분석 등의 기능을 제공
    /// </summary>
    public static class AudioUtility
    {
        /// <summary>
        /// AudioClip의 유효성을 검증하고 상세 정보를 로그로 출력
        /// </summary>
        /// <param name="clip">검증할 AudioClip</param>
        /// <returns>유효한 오디오 데이터 존재 여부</returns>
        public static bool ValidateAudioClip(AudioClip clip)
        {
            if (clip == null)
            {
                Debug.LogError("❌ AudioClip이 null입니다!");
                return false;
            }

            try
            {
                // 기본 정보 로깅
                LogBasicClipInfo(clip);
                
                // 실제 오디오 데이터 검증
                if (clip.samples > 0)
                {
                    return ValidateAudioData(clip);
                }
                else
                {
                    Debug.LogWarning("⚠️ AudioClip에 샘플이 없습니다!");
                    return false;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ AudioClip 검증 중 예외: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// AudioClip의 기본 정보를 로그로 출력
        /// </summary>
        private static void LogBasicClipInfo(AudioClip clip)
        {
            Debug.Log($"📊 AudioClip 검증 시작:");
            Debug.Log($"  - 이름: {clip.name}");
            Debug.Log($"  - 길이: {clip.length:F2}초");
            Debug.Log($"  - 샘플 수: {clip.samples}");
            Debug.Log($"  - 채널 수: {clip.channels}");
            Debug.Log($"  - 샘플링 레이트: {clip.frequency}Hz");
            Debug.Log($"  - LoadState: {clip.loadState}");
        }

        /// <summary>
        /// AudioClip의 실제 오디오 데이터를 분석하고 검증
        /// </summary>
        private static bool ValidateAudioData(AudioClip clip)
        {
            float[] sampleData = new float[Mathf.Min(GameConstants.AUDIO_VALIDATION_SAMPLE_SIZE, clip.samples * clip.channels)];
            bool hasData = clip.GetData(sampleData, 0);
            
            if (!hasData)
            {
                Debug.LogError("❌ AudioClip.GetData()가 실패했습니다!");
                return false;
            }

            var analysisResult = AnalyzeSampleData(sampleData);
            LogAnalysisResult(analysisResult, sampleData.Length);
            
            return analysisResult.IsValid;
        }

        /// <summary>
        /// 샘플 데이터 분석 결과
        /// </summary>
        public struct AudioAnalysisResult
        {
            public int NonZeroSamples;
            public float MaxAmplitude;
            public float AvgAmplitude;
            public bool IsValid;
        }

        /// <summary>
        /// 오디오 샘플 데이터를 분석
        /// </summary>
        private static AudioAnalysisResult AnalyzeSampleData(float[] sampleData)
        {
            var result = new AudioAnalysisResult();
            float totalAmplitude = 0f;
            
            for (int i = 0; i < sampleData.Length; i++)
            {
                float absValue = Mathf.Abs(sampleData[i]);
                if (absValue > GameConstants.AUDIO_SILENCE_THRESHOLD)
                {
                    result.NonZeroSamples++;
                    totalAmplitude += absValue;
                    if (absValue > result.MaxAmplitude)
                        result.MaxAmplitude = absValue;
                }
            }
            
            result.AvgAmplitude = result.NonZeroSamples > 0 ? totalAmplitude / result.NonZeroSamples : 0f;
            result.IsValid = result.NonZeroSamples > 0 && result.MaxAmplitude >= GameConstants.AUDIO_LOW_AMPLITUDE_THRESHOLD;
            
            return result;
        }

        /// <summary>
        /// 분석 결과를 로그로 출력
        /// </summary>
        private static void LogAnalysisResult(AudioAnalysisResult result, int totalSamples)
        {
            float dataRatio = (float)result.NonZeroSamples / totalSamples * 100f;
            
            Debug.Log($"  - 유효 샘플 비율: {dataRatio:F1}% ({result.NonZeroSamples}/{totalSamples})");
            Debug.Log($"  - 최대 진폭: {result.MaxAmplitude:F4}");
            Debug.Log($"  - 평균 진폭: {result.AvgAmplitude:F4}");
            
            if (result.NonZeroSamples == 0)
            {
                Debug.LogWarning("⚠️ AudioClip에 유효한 오디오 데이터가 없습니다! (모든 샘플이 0)");
            }
            else if (result.MaxAmplitude < GameConstants.AUDIO_LOW_AMPLITUDE_THRESHOLD)
            {
                Debug.LogWarning($"⚠️ AudioClip의 음성이 매우 작습니다! 최대 진폭: {result.MaxAmplitude:F4}");
            }
            else
            {
                Debug.Log($"✅ AudioClip에 유효한 오디오 데이터가 있습니다!");
            }
        }

        /// <summary>
        /// AudioSource를 2D 재생용으로 최적화 설정
        /// </summary>
        public static void ConfigureFor2DAudio(AudioSource audioSource)
        {
            if (audioSource == null) return;
            
            audioSource.volume = GameConstants.AUDIO_VOLUME_FULL;
            audioSource.mute = false;
            audioSource.spatialBlend = GameConstants.AUDIO_SPATIAL_BLEND_2D;
            audioSource.priority = GameConstants.AUDIO_DEFAULT_PRIORITY;
        }

        /// <summary>
        /// 다양한 방법으로 AudioClip을 재생 시도
        /// </summary>
        public static void PlayAudioClipWithFallback(AudioClip clip, AudioSource localAudio, Transform fallbackTransform)
        {
            if (clip == null || clip.length <= 0.1f)
            {
                Debug.LogWarning("⚠️ 재생할 AudioClip이 유효하지 않습니다.");
                return;
            }

            bool playbackSuccess = false;

            // 방법 1: 로컬 AudioSource 사용
            if (localAudio != null && TryPlayWithAudioSource(clip, localAudio))
            {
                playbackSuccess = true;
                Debug.Log($"🔊 방법1: AudioSource.PlayOneShot 실행 완료 (2D 재생)");
            }
            // 방법 2: UIManager AudioSource 사용
            else if (TryPlayWithUIManager(clip))
            {
                playbackSuccess = true;
                Debug.Log($"🔊 방법2: UIManager AudioSource를 통한 재생 완료");
            }
            // 방법 3: 3D 공간 재생 (폴백)
            else if (TryPlayAtPoint(clip, fallbackTransform))
            {
                playbackSuccess = true;
                Debug.Log($"🔊 방법3: PlayClipAtPoint (3D 재생)");
            }

            if (playbackSuccess)
            {
                Debug.Log($"🔊 오디오 재생 완료: {clip.length:F2}초");
            }
            else
            {
                Debug.LogError("❌ 모든 오디오 재생 방법이 실패했습니다!");
            }
        }

        /// <summary>
        /// AudioSource를 사용한 재생 시도
        /// </summary>
        private static bool TryPlayWithAudioSource(AudioClip clip, AudioSource audioSource)
        {
            try
            {
                ConfigureFor2DAudio(audioSource);
                audioSource.PlayOneShot(clip, GameConstants.AUDIO_VOLUME_FULL);
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ AudioSource 재생 실패: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// UIManager를 통한 재생 시도
        /// </summary>
        private static bool TryPlayWithUIManager(AudioClip clip)
        {
            if (UIManager.Instance?.gameObject == null) return false;

            try
            {
                AudioSource uiAudioSource = UIManager.Instance.GetComponent<AudioSource>();
                if (uiAudioSource == null)
                {
                    uiAudioSource = UIManager.Instance.gameObject.AddComponent<AudioSource>();
                }
                
                ConfigureFor2DAudio(uiAudioSource);
                uiAudioSource.PlayOneShot(clip, GameConstants.AUDIO_VOLUME_FULL);
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ UIManager AudioSource 재생 실패: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 3D 공간에서 재생 시도
        /// </summary>
        private static bool TryPlayAtPoint(AudioClip clip, Transform fallbackTransform)
        {
            try
            {
                Vector3 playPosition = Camera.main?.transform.position ?? fallbackTransform.position;
                AudioSource.PlayClipAtPoint(clip, playPosition, GameConstants.AUDIO_VOLUME_FULL);
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ PlayClipAtPoint 재생 실패: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 오디오 시스템 진단 정보 출력
        /// </summary>
        public static void DiagnoseAudioSystem()
        {
            Debug.Log($"🔧 오디오 시스템 진단:");
            Debug.Log($"  - 마스터 볼륨: {AudioListener.volume}");
            Debug.Log($"  - 오디오 리스너 개수: {Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length}");
        }
    }
}