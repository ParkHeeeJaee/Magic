using UnityEngine;
using Unity.Services.Vivox;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 마우스 클릭 기반 음성 녹음 시스템
    /// 좌클릭 누르면 녹음 시작, 떼면 녹음 종료
    /// 추후 주문 시전 시스템의 기반으로 사용
    /// </summary>
    public class VoiceRecordingSystem : MonoBehaviour
    {
        [Header("Recording Settings")]
        [SerializeField] private KeyCode recordingKey = KeyCode.Mouse0; // 좌클릭
        [SerializeField] private bool enablePushToTalk = true;
        
        [Header("Visual Feedback")]
        [SerializeField] private GameObject recordingIndicator; // 녹음 중 표시 UI
        [SerializeField] private Color recordingColor = Color.red;
        [SerializeField] private Color idleColor = Color.white;
        
        // 상태 관리
        private bool isRecording = false;
        private bool isSystemReady = false;
        private VivoxChatManager vivoxManager;
        
        // Vivox 전용 상태 관리 (Unity Microphone 시스템 제거)
        private bool isMuted = true; // 기본적으로 음소거 상태

        private void Start()
        {
            // VivoxChatManager 참조 가져오기
            vivoxManager = VivoxChatManager.Instance ?? FindFirstObjectByType<VivoxChatManager>();
            
            if (vivoxManager == null)
            {
                Debug.LogError("❌ VoiceRecordingSystem: VivoxChatManager를 찾을 수 없습니다!");
                enabled = false;
                return;
            }
            
            Debug.Log("🎤 VoiceRecordingSystem 초기화 완료");
            Debug.Log($"📋 설정: {recordingKey} 키로 녹음 제어");
            
            // UI 초기화
            UpdateRecordingUI(false);
            
            // Vivox 마이크 초기 설정 (음소거 상태)
            SetVivoxMicrophoneState(false);
        }

        private void Update()
        {
            if (!enablePushToTalk) return;
            
            // 시스템 준비 상태 확인
            CheckSystemReady();
            
            if (!isSystemReady) return;
            
            // 마우스 클릭 감지
            HandleRecordingInput();
        }
        
        /// <summary>
        /// Vivox 시스템 준비 상태 확인
        /// </summary>
        private void CheckSystemReady()
        {
            bool newReadyState = VivoxService.Instance != null && 
                                VivoxService.Instance.ActiveChannels.Count > 0;
            
            if (newReadyState != isSystemReady)
            {
                isSystemReady = newReadyState;
                Debug.Log($"🔧 VoiceRecordingSystem 준비 상태: {(isSystemReady ? "Ready" : "Not Ready")}");
            }
        }
        
        /// <summary>
        /// 녹음 입력 처리
        /// </summary>
        private void HandleRecordingInput()
        {
            bool keyPressed = Input.GetKey(recordingKey);
            bool keyDown = Input.GetKeyDown(recordingKey);
            bool keyUp = Input.GetKeyUp(recordingKey);
            
            // 녹음 시작
            if (keyDown && !isRecording)
            {
                StartRecording();
            }
            // 녹음 종료  
            else if (keyUp && isRecording)
            {
                StopRecording();
            }
        }
        
        /// <summary>
        /// 녹음 시작
        /// </summary>
        private void StartRecording()
        {
            if (!isSystemReady)
            {
                Debug.LogWarning("⚠️ Vivox가 준비되지 않아 녹음을 시작할 수 없습니다");
                return;
            }
            
            // 재생 관련 체크 제거 (Vivox 시스템에서는 불필요)
            
            isRecording = true;
            
            // Vivox 마이크 활성화 (네트워크 전송 시작)
            SetVivoxMicrophoneState(true);
            
            Debug.Log("🎤 녹음 시작!");
            UpdateRecordingUI(true);
            
            // 이벤트 호출 (추후 주문 시스템에서 사용)
            OnRecordingStarted();
        }
        
        /// <summary>
        /// 녹음 종료
        /// </summary>
        private void StopRecording()
        {
            if (!isRecording) return;
            
            isRecording = false;
            
            // Vivox 마이크 비활성화 (네트워크 전송 중지)
            SetVivoxMicrophoneState(false);
            
            Debug.Log("🛑 녹음 종료!");
            UpdateRecordingUI(false);
            
            // 이벤트 호출 (추후 주문 시스템에서 사용)
            OnRecordingStopped();
        }
        
        /// <summary>
        /// Vivox 마이크 상태 제어 (네트워크 전송) with 상태 검증
        /// </summary>
        private void SetVivoxMicrophoneState(bool enable)
        {
            try
            {
                if (vivoxManager != null)
                {
                    // 1단계: 상태 변경 시도
                    bool targetMuted = !enable;
                    vivoxManager.SetMicrophoneMuted(targetMuted);
                    
                    // 2단계: 상태 검증 (짧은 지연 후)
                    StartCoroutine(VerifyMicrophoneStateAfterDelay(targetMuted, enable));
                    
                    Debug.Log($"{(enable ? "🔊" : "🔇")} Vivox 마이크 상태 변경 요청: {(enable ? "활성화" : "비활성화")} - 네트워크 전송 {(enable ? "시작" : "중지")}");
                }
                else
                {
                    Debug.LogWarning("⚠️ VivoxChatManager를 찾을 수 없어 마이크 상태를 제어할 수 없습니다");
                    // VivoxManager가 없을 때 로컬 상태만 업데이트
                    isMuted = !enable;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ Vivox 마이크 제어 실패: {ex.Message}");
                // 에러 시 안전한 상태로 복원
                isMuted = true; // 음소거 상태로 안전 복귀
            }
        }
        
        /// <summary>
        /// 마이크 상태 검증 (지연 후)
        /// </summary>
        private System.Collections.IEnumerator VerifyMicrophoneStateAfterDelay(bool expectedMuted, bool enableRequested)
        {
            // 짧은 지연 (Vivox 상태 안정화 대기)
            yield return new WaitForSeconds(0.1f);
            
            try
            {
                if (vivoxManager != null)
                {
                    // VivoxChatManager에서 실제 상태 확인
                    bool actualMuted = vivoxManager.IsMicrophoneMuted();
                    
                    // 상태 동기화
                    isMuted = actualMuted;
                    
                    // 검증 결과 로그
                    if (actualMuted == expectedMuted)
                    {
                        Debug.Log($"✅ 마이크 상태 검증 성공: {(actualMuted ? "🔇 음소거" : "🔊 활성화")}");
                    }
                    else
                    {
                        Debug.LogWarning($"⚠️ 마이크 상태 불일치 감지!");
                        Debug.LogWarning($"  - 요청한 상태: {(expectedMuted ? "음소거" : "활성화")}");
                        Debug.LogWarning($"  - 실제 상태: {(actualMuted ? "음소거" : "활성화")}");
                        Debug.LogWarning($"  - 로컬 상태를 실제 상태로 동기화합니다");
                        
                        // 진단 정보 요청
                        vivoxManager.DiagnoseMicrophoneState();
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ 마이크 상태 검증 중 예외: {ex.Message}");
                // 검증 실패 시 안전한 기본 상태로 설정
                isMuted = true;
            }
        }
        
        /// <summary>
        /// 녹음 UI 업데이트
        /// </summary>
        private void UpdateRecordingUI(bool recording)
        {
            if (recordingIndicator != null)
            {
                recordingIndicator.SetActive(recording);
            }
            
            // 커서 색상 변경 (임시 피드백)
            if (recording)
            {
                Debug.Log("🔴 녹음 중...");
            }
            else
            {
                Debug.Log("⚪ 대기 중...");
            }
        }
        
        /// <summary>
        /// 녹음 시작 이벤트 (주문 시스템용)
        /// </summary>
        private void OnRecordingStarted()
        {
            // 추후 주문 시전 시작 로직
            Debug.Log("✨ [주문 시전 준비] 음성 인식 시작");
        }
        
        /// <summary>
        /// 녹음 종료 이벤트 (주문 시스템용)
        /// </summary>
        private void OnRecordingStopped()
        {
            // 추후 주문 처리 로직
            Debug.Log("✨ [주문 시전 완료] 음성 인식 종료 - 주문 처리 중...");
        }
        
        /// <summary>
        /// 강제 녹음 중단
        /// </summary>
        public void ForceStopRecording()
        {
            if (isRecording)
            {
                StopRecording();
                Debug.Log("⚠️ 녹음이 강제로 중단되었습니다");
            }
        }
        
        /// <summary>
        /// 푸시투톡 모드 토글
        /// </summary>
        public void SetPushToTalkMode(bool enabled)
        {
            enablePushToTalk = enabled;
            
            if (!enabled && isRecording)
            {
                ForceStopRecording();
            }
            
            Debug.Log($"🎛️ 푸시투톡 모드: {(enabled ? "활성화" : "비활성화")}");
        }
        
        private void OnGUI()
        {
            if (!isSystemReady) return;
            
            GUILayout.BeginArea(new Rect(10, 150, 300, 100));
            
            GUILayout.Label("=== 음성 녹음 시스템 ===");
            GUILayout.Label($"상태: {(isRecording ? "🔴 음성 전송 중" : "⚪ 대기 중")}");
            GUILayout.Label($"제어: {recordingKey} 키 (누르고 있기)");
            GUILayout.Label($"Vivox 준비: {(isSystemReady ? "✅" : "❌")}");
            GUILayout.Label($"마이크 상태: {(isMuted ? "🔇 음소거" : "🔊 전송 중")}");
            
            if (GUILayout.Button(enablePushToTalk ? "푸시투톡 끄기" : "푸시투톡 켜기"))
            {
                SetPushToTalkMode(!enablePushToTalk);
            }
            
            GUILayout.EndArea();
        }

        /// <summary>
        /// 현재 Vivox 마이크 상태 확인
        /// </summary>
        private bool IsVivoxMicrophoneActive()
        {
            // 내부 상태 추적으로 마이크 활성화 여부 반환
            return !isMuted;
        }
        
        /// <summary>
        /// Vivox 채널 연결 상태 확인
        /// </summary>
        private bool HasActiveVivoxChannels()
        {
            try
            {
                return VivoxService.Instance != null && 
                       VivoxService.Instance.ActiveChannels != null && 
                       VivoxService.Instance.ActiveChannels.Count > 0;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ Vivox 채널 상태 확인 실패: {ex.Message}");
                return false;
            }
        }

        private void OnDestroy()
        {
            try
            {
                Debug.Log("🧹 VoiceRecordingSystem 정리 작업 시작");
                
                // 1단계: 안전한 녹음 중지
                if (isRecording)
                {
                    try
                    {
                        ForceStopRecording();
                        Debug.Log("✅ 녹음 상태 안전하게 중지됨");
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"❌ 녹음 중지 중 예외: {ex.Message}");
                        // 강제로 상태 초기화
                        isRecording = false;
                    }
                }
                
                // 2단계: Vivox 마이크 상태 복원
                try
                {
                    if (vivoxManager != null)
                    {
                        SetVivoxMicrophoneState(false);
                        Debug.Log("✅ Vivox 마이크 상태 복원됨");
                    }
                    else
                    {
                        Debug.LogWarning("⚠️ VivoxManager 참조가 null - 마이크 상태 복원 건너뜀");
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"❌ Vivox 상태 복원 중 예외: {ex.Message}");
                }
                
                // 3단계: 시스템 상태 초기화
                try
                {
                    isSystemReady = false;
                    isMuted = true;
                    Debug.Log("✅ 시스템 상태 초기화 완료");
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"❌ 상태 초기화 중 예외: {ex.Message}");
                }
                
                Debug.Log("🎉 VoiceRecordingSystem 정리 작업 완료");
            }
            catch (System.Exception criticalEx)
            {
                // 치명적 예외 - 최소한의 로깅만 시도
                try
                {
                    Debug.LogError($"💥 VoiceRecordingSystem OnDestroy 치명적 예외: {criticalEx.GetType().Name} - {criticalEx.Message}");
                }
                catch
                {
                    // 로깅조차 실패 - 조용히 실패
                }
            }
        }
    }
}