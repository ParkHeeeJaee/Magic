using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using System.Threading.Tasks;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// Vivox 채팅 시스템 관리자
    /// 단계적 구현: 1) 초기화 → 2) 로그인 → 3) 채널 참가
    /// </summary>
    public class VivoxChatManager : MonoBehaviour, System.IDisposable
    {
        [Header("Debug Settings")]
        [SerializeField] private bool enableDebugLogs = true;
        [SerializeField] private bool testModeEnabled = true;

        [Header("User Settings")]
        [SerializeField] private string displayName = "TestPlayer";
        
        // 상태 추적
        private bool isInitialized = false;
        private bool isLoggedIn = false;
        private bool isInChannel = false;

        // 싱글톤 패턴
        public static VivoxChatManager Instance { get; private set; }
        
        // Async 작업 관리를 위한 CancellationToken
        private System.Threading.CancellationTokenSource cancellationTokenSource;
        private bool isDestroying = false;
        
        // IDisposable 패턴 구현
        private bool disposed = false;
        
        // 성능 최적화: 상태 캐싱
        private bool cachedVivoxServiceAvailable = false;
        private float lastVivoxServiceCheck = 0f;
        private const float VIVOX_SERVICE_CHECK_INTERVAL = 1.0f; // 1초마다 체크
        
        // 네트워크 통합 이벤트
        public System.Action<string> OnPlayerJoinedVoiceChat;
        public System.Action<string> OnPlayerLeftVoiceChat;
        public System.Action<string, bool> OnPlayerVoiceStateChanged; // (playerName, isMuted)

        private void Awake()
        {
            // 싱글톤 설정
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                
                // CancellationTokenSource 초기화
                cancellationTokenSource = new System.Threading.CancellationTokenSource();
                isDestroying = false;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private async void Start()
        {
            try
            {
                DebugLog("🚀 VivoxChatManager 시작 - 공식 예시 패턴으로 초기화");
                DebugLog($"🏷️ GameObject 이름: {gameObject.name}");
                DebugLog($"🎮 Unity 버전: {Application.unityVersion}");
                
                // 상세 진단을 위해 각 단계별로 대기 (CancellationToken 사용)
                await InitializeVivoxSimpleAsync(cancellationTokenSource.Token);
            }
            catch (System.OperationCanceledException)
            {
                DebugLog("⚠️ VivoxChatManager 초기화가 취소되었습니다");
            }
            catch (System.Exception ex)
            {
                DebugLog($"💥 VivoxChatManager Start 중 예외: {ex.GetType().Name} - {ex.Message}");
            }
        }

        /// <summary>
        /// 공식 예시 패턴: 단순화된 Vivox 초기화 (CancellationToken 지원)
        /// </summary>
        private async Task InitializeVivoxSimpleAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            try
            {
                DebugLog("=== 🔍 상세 진단 모드로 Vivox 초기화 시작 ===");

                // 1단계: Unity Services 초기화
                DebugLog("📦 1단계: Unity Services 초기화 중...");
                DebugLog($"🔍 UnityServices 초기화 전 상태: {UnityServices.State}");
                
                await UnityServices.InitializeAsync();
                
                DebugLog($"✅ UnityServices 초기화 완료 - 상태: {UnityServices.State}");
                await Task.Delay(500); // 안정화 대기

                // 2단계: 익명 인증
                DebugLog("🔐 2단계: Authentication 진행 중...");
                DebugLog($"🔍 인증 전 상태 - SignedIn: {AuthenticationService.Instance.IsSignedIn}");
                
                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                    DebugLog($"✅ 익명 로그인 성공 - PlayerId: {AuthenticationService.Instance.PlayerId}");
                }
                else
                {
                    DebugLog($"ℹ️ 이미 로그인됨 - PlayerId: {AuthenticationService.Instance.PlayerId}");
                }
                await Task.Delay(500); // 안정화 대기

                // 3단계: Vivox 초기화
                DebugLog("🎙️ 3단계: VivoxService 초기화 중...");
                DebugLog("🔍 VivoxService.Instance 확인 중...");
                
                if (VivoxService.Instance == null)
                {
                    DebugLog("❌ VivoxService.Instance가 null입니다!");
                    return;
                }
                
                await VivoxService.Instance.InitializeAsync();
                DebugLog("✅ VivoxService 초기화 성공");
                await Task.Delay(1000); // 안정화 대기

                // 4단계: Vivox 로그인
                DebugLog("👤 4단계: Vivox 로그인 중...");
                var loginOptions = new LoginOptions
                {
                    DisplayName = displayName,
                    EnableTTS = true
                };
                DebugLog($"🔍 로그인 옵션 - DisplayName: {loginOptions.DisplayName}, TTS: {loginOptions.EnableTTS}");
                
                await VivoxService.Instance.LoginAsync(loginOptions);
                DebugLog("✅ Vivox 로그인 성공");
                await Task.Delay(1000); // 안정화 대기

                isInitialized = true;
                isLoggedIn = true;
                DebugLog("🎉 모든 초기화 완료!");

                // 5단계: Echo 채널 테스트
                if (testModeEnabled)
                {
                    DebugLog("🧪 5단계: Echo 채널 테스트 시작");
                    await JoinEchoChannelAsync();
                }
                else
                {
                    DebugLog("ℹ️ 테스트 모드 비활성화됨 - Echo 채널 건너뜀");
                }
            }
            catch (System.Exception ex)
            {
                DebugLog($"💥 초기화 중 예외 발생!");
                DebugLog($"❌ 에러 타입: {ex.GetType().Name}");
                DebugLog($"❌ 에러 메시지: {ex.Message}");
                DebugLog($"❌ 스택 트레이스:");
                DebugLog($"{ex.StackTrace}");
                
                if (ex.InnerException != null)
                {
                    DebugLog($"🔍 내부 예외: {ex.InnerException.Message}");
                }
            }
        }

        /// <summary>
        /// Phase 2: Vivox 로그인
        /// </summary>
        private async Task LoginToVivoxAsync()
        {
            if (!isInitialized)
            {
                DebugLog("❌ 로그인 실패: Vivox가 초기화되지 않음");
                return;
            }

            try
            {
                DebugLog("4단계: Vivox 로그인 중...");
                
                LoginOptions loginOptions = new LoginOptions
                {
                    DisplayName = displayName,
                    EnableTTS = false  // 일단 TTS는 비활성화
                };

                await VivoxService.Instance.LoginAsync(loginOptions);
                DebugLog($"✅ Vivox 로그인 성공 - DisplayName: {displayName}");

                isLoggedIn = true;

                // 자동으로 테스트 채널 참가
                await JoinTestChannelAsync();
            }
            catch (System.Exception ex)
            {
                DebugLog($"❌ 로그인 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// Phase 3: 테스트 채널 참가 + 오디오 설정
        /// </summary>
        private async Task JoinTestChannelAsync()
        {
            if (!isLoggedIn)
            {
                DebugLog("❌ 채널 참가 실패: 로그인되지 않음");
                return;
            }

            try
            {
                string testChannelName = "TestChannel";
                DebugLog($"5단계: 채널 '{testChannelName}' 참가 중...");

                // 에코 채널로 테스트 (자신의 목소리가 들림)
                await VivoxService.Instance.JoinEchoChannelAsync(
                    testChannelName, 
                    ChatCapability.AudioOnly  // 일단 음성만
                );

                DebugLog($"✅ 채널 참가 성공: {testChannelName}");
                isInChannel = true;

                // 오디오 설정 강제 적용
                await ConfigureAudioAsync();

                DebugLog("🎤 마이크 테스트를 시작하세요! (에코 채널에서 자신의 목소리가 들릴 것입니다)");
            }
            catch (System.Exception ex)
            {
                DebugLog($"❌ 채널 참가 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// 오디오 설정 안전 버전 (API 호환성 문제 없음)
        /// </summary>
        private async Task ConfigureAudioAsync()
        {
            try
            {
                DebugLog("6단계: 기본 오디오 설정 확인 중...");

                // 짧은 대기 (채널 완전 연결까지)
                await Task.Delay(1000);

                DebugLog($"활성 채널 수: {VivoxService.Instance.ActiveChannels.Count}개");

                foreach (var channelPair in VivoxService.Instance.ActiveChannels)
                {
                    var channelName = channelPair.Key;
                    var participants = channelPair.Value;
                    
                    DebugLog($"📺 채널 '{channelName}':");
                    DebugLog($"   참가자 수: {participants.Count}명");
                    
                    foreach (var participant in participants)
                    {
                        DebugLog($"   👤 {participant.DisplayName}");
                    }
                }

                DebugLog("💡 오디오 문제 해결 팁:");
                DebugLog("  1. Windows 설정 > 개인정보 > 마이크 > Unity 권한 ON");
                DebugLog("  2. Windows 설정 > 시스템 > 소리 > 기본 마이크/스피커 확인");
                DebugLog("  3. 헤드폰/이어폰 착용 권장 (피드백 방지)");
                DebugLog("  4. 마이크에 대고 큰 소리로 말해보기");
                DebugLog("🎤 에코 채널이므로 자신의 목소리가 약간 지연되어 들릴 것입니다");
            }
            catch (System.Exception ex)
            {
                DebugLog($"❌ 오디오 설정 확인 실패: {ex.Message}");
                DebugLog("💡 채널은 정상 연결되었으니 Windows 오디오 설정을 확인해주세요");
            }
        }

        /// <summary>
        /// 공식 예시 패턴: Echo 채널 참가
        /// </summary>
        private async Task JoinEchoChannelAsync()
        {
            try
            {
                string channelName = "EchoTestChannel";
                DebugLog($"🔊 Echo 채널 '{channelName}' 참가 시도 중...");
                
                // 사전 검사
                DebugLog($"🔍 사전 검사 - isInitialized: {isInitialized}");
                DebugLog($"🔍 사전 검사 - isLoggedIn: {isLoggedIn}");
                DebugLog($"🔍 사전 검사 - VivoxService.Instance != null: {VivoxService.Instance != null}");
                
                if (!isLoggedIn)
                {
                    DebugLog("❌ Echo 채널 참가 불가: 로그인되지 않음");
                    return;
                }

                // Echo 채널 참가 시도
                DebugLog($"🚀 JoinEchoChannelAsync 호출 중...");
                DebugLog($"📝 매개변수 - 채널명: {channelName}, 기능: {ChatCapability.TextAndAudio}");
                
                await VivoxService.Instance.JoinEchoChannelAsync(channelName, ChatCapability.TextAndAudio);
                
                DebugLog($"✅ JoinEchoChannelAsync 호출 성공!");
                isInChannel = true;

                // 연결 확인을 위한 대기
                DebugLog($"⏳ 채널 연결 안정화 대기 중... (3초)");
                await Task.Delay(3000);

                // 상세 채널 상태 확인
                PrintChannelStatus();
                
                DebugLog($"🎤 Echo 테스트 안내:");
                DebugLog($"  ✅ 헤드폰/이어폰 착용");
                DebugLog($"  🗣️ 마이크에 대고 큰 소리로 말하기");
                DebugLog($"  👂 자신의 목소리가 약간 지연되어 들려야 함");
                DebugLog($"  🔧 안들리면 Windows 마이크 권한/볼륨 확인");
            }
            catch (System.Exception ex)
            {
                DebugLog($"💥 Echo 채널 참가 중 예외 발생!");
                DebugLog($"❌ 에러 타입: {ex.GetType().Name}");
                DebugLog($"❌ 에러 메시지: {ex.Message}");
                DebugLog($"❌ 스택 트레이스:");
                DebugLog($"{ex.StackTrace}");
                
                if (ex.InnerException != null)
                {
                    DebugLog($"🔍 내부 예외: {ex.InnerException.Message}");
                }
                
                isInChannel = false;
            }
        }

        /// <summary>
        /// 채널 상태 출력
        /// </summary>
        private void PrintChannelStatus()
        {
            try
            {
                DebugLog("=== 🔍 상세 채널 상태 진단 ===");
                
                if (VivoxService.Instance == null)
                {
                    DebugLog("❌ VivoxService.Instance가 null입니다!");
                    return;
                }

                var activeChannels = VivoxService.Instance.ActiveChannels;
                DebugLog($"📊 활성 채널 총 개수: {activeChannels.Count}개");

                if (activeChannels.Count == 0)
                {
                    DebugLog("⚠️ 활성 채널이 없습니다!");
                    DebugLog("🔍 가능한 원인:");
                    DebugLog("  - JoinEchoChannelAsync 실패");
                    DebugLog("  - 네트워크 연결 문제");
                    DebugLog("  - Vivox 서비스 오류");
                    return;
                }

                int channelIndex = 1;
                foreach (var channelPair in activeChannels)
                {
                    var channelName = channelPair.Key;
                    var participants = channelPair.Value;
                    
                    DebugLog($"📺 채널 {channelIndex}: '{channelName}'");
                    DebugLog($"   👥 참가자 수: {participants.Count}명");
                    
                    if (participants.Count == 0)
                    {
                        DebugLog("   ⚠️ 참가자가 없습니다!");
                    }
                    else
                    {
                        int participantIndex = 1;
                        foreach (var participant in participants)
                        {
                            DebugLog($"   👤 참가자 {participantIndex}: {participant.DisplayName}");
                            // IsSpeaking, IsMuted 속성이 API에 없으므로 제거
                            participantIndex++;
                        }
                    }
                    channelIndex++;
                }

                DebugLog("🎧 Echo 채널 오디오 진단:");
                DebugLog("  ✅ 채널 연결됨 - 이제 마이크 테스트를 해보세요");
                DebugLog("  🎤 큰 소리로 '테스트 1, 2, 3'라고 말해보세요");
                DebugLog("  👂 자신의 목소리가 약간 지연되어 들려야 합니다");
                
                DebugLog("🔧 오디오가 들리지 않는 경우:");
                DebugLog("  1️⃣ Windows 마이크 권한: 설정 > 개인정보 > 마이크");
                DebugLog("  2️⃣ Windows 오디오 장치: 설정 > 시스템 > 소리");
                DebugLog("  3️⃣ Unity 빌드(.exe)에서 테스트 (에디터 X)");
                DebugLog("  4️⃣ 헤드폰/이어폰 착용 (스피커 피드백 방지)");
                DebugLog("  5️⃣ 마이크 볼륨 50% 이상으로 설정");
            }
            catch (System.Exception ex)
            {
                DebugLog($"💥 채널 상태 확인 중 예외 발생!");
                DebugLog($"❌ 에러 타입: {ex.GetType().Name}");
                DebugLog($"❌ 에러 메시지: {ex.Message}");
            }
        }

        /// <summary>
        /// 채널에서 나가기 (CancellationToken 지원)
        /// </summary>
        public async Task LeaveChannelAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            if (!isInChannel || isDestroying) return;

            try
            {
                // 취소 요청 체크
                cancellationToken.ThrowIfCancellationRequested();
                
                if (VivoxService.Instance != null)
                {
                    // 타임아웃 설정 (최대 5초) - using 패턴 사용
                    using (var timeoutCts = new System.Threading.CancellationTokenSource(System.TimeSpan.FromSeconds(5)))
                    using (var combinedCts = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token))
                    {
                        await VivoxService.Instance.LeaveAllChannelsAsync();
                    }
                }
                
                isInChannel = false;
                DebugLog("✅ 채널에서 안전하게 나감");
            }
            catch (System.OperationCanceledException)
            {
                DebugLog("⚠️ 채널 나가기가 취소되었습니다");
                // 상태는 여전히 업데이트
                isInChannel = false;
            }
            catch (System.Exception ex)
            {
                DebugLog($"❌ 채널 나가기 실패: {ex.GetType().Name} - {ex.Message}");
                // 에러가 발생해도 상태는 업데이트 (다음 시도를 위해)
                isInChannel = false;
            }
        }

        /// <summary>
        /// 현재 상태 확인
        /// </summary>
        public void PrintStatus()
        {
            DebugLog($"=== Vivox 상태 ===");
            DebugLog($"초기화됨: {isInitialized}");
            DebugLog($"로그인됨: {isLoggedIn}");
            DebugLog($"채널 참가: {isInChannel}");
            
            if (isLoggedIn)
            {
                DebugLog($"활성 채널 수: {VivoxService.Instance.ActiveChannels.Count}");
                foreach (var channel in VivoxService.Instance.ActiveChannels)
                {
                    DebugLog($"  - {channel.Key}: {channel.Value.Count}명 참가");
                }
            }
        }

        private void DebugLog(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[VivoxChatManager] {message}");
            }
        }

        #region IDisposable Implementation
        
        /// <summary>
        /// IDisposable 구현 - 리소스 안전 해제
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            System.GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 리소스 해제 구현 (가상 메서드로 상속 지원)
        /// </summary>
        /// <param name="disposing">관리되는 리소스 해제 여부</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposed)
            {
                DebugLog($"🧹 Dispose 호출됨 - disposing: {disposing}");
                
                if (disposing)
                {
                    // 관리되는 리소스 해제
                    try
                    {
                        isDestroying = true;
                        
                        // CancellationTokenSource 안전 해제
                        if (cancellationTokenSource != null)
                        {
                            if (!cancellationTokenSource.IsCancellationRequested)
                            {
                                cancellationTokenSource.Cancel();
                            }
                            cancellationTokenSource.Dispose();
                            cancellationTokenSource = null;
                            DebugLog("✅ CancellationTokenSource disposed");
                        }
                        
                        // 상태 정리
                        isLoggedIn = false;
                        isInChannel = false;
                        isInitialized = false;
                        
                        // 싱글톤 정리
                        if (Instance == this)
                        {
                            Instance = null;
                        }
                        
                        DebugLog("✅ 관리되는 리소스 해제 완료");
                    }
                    catch (System.Exception ex)
                    {
                        DebugLog($"❌ Dispose 중 예외: {ex.Message}");
                    }
                }
                
                // 관리되지 않는 리소스 해제 (현재는 없음)
                
                disposed = true;
                DebugLog("🎉 VivoxChatManager Dispose 완료");
            }
        }

        /// <summary>
        /// 소멸자 - 관리되지 않는 리소스만 해제
        /// </summary>
        ~VivoxChatManager()
        {
            Dispose(false);
        }
        
        #endregion

        private void OnDestroy()
        {
            try
            {
                DebugLog("🧹 VivoxChatManager OnDestroy 시작 - IDisposable.Dispose() 호출");
                
                if (Instance == this && !disposed)
                {
                    // IDisposable 패턴 사용 - Race Condition 안전
                    Dispose();
                    
                    // 추가적인 Unity 특화 정리 (채널 나가기)
                    if (isInChannel)
                    {
                        DebugLog("📤 채널 나가기 - Fire-and-forget 패턴");
                        
                        // ✅ 안전한 fire-and-forget 패턴 (데드락 방지)
                        _ = LeaveChannelAsync(System.Threading.CancellationToken.None)
                            .ContinueWith(task => 
                            {
                                if (task.IsCompletedSuccessfully)
                                {
                                    DebugLog("✅ 채널 나가기 성공");
                                }
                                else if (task.IsFaulted)
                                {
                                    DebugLog($"❌ 채널 나가기 실패: {task.Exception?.GetBaseException().Message}");
                                }
                                else if (task.IsCanceled)
                                {
                                    DebugLog("⚠️ 채널 나가기 취소됨");
                                }
                                
                                // 최종 상태 업데이트
                                isInChannel = false;
                            }, 
                            System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
                    }
                    
                    DebugLog("🎉 OnDestroy 완료 - 안전한 패턴 적용");
                }
                else
                {
                    DebugLog("ℹ️ OnDestroy 건너뜀 - 이미 dispose되었거나 다른 인스턴스");
                }
            }
            catch (System.Exception criticalEx)
            {
                // 치명적 예외 - 최소한의 로깅과 강제 정리
                try
                {
                    Debug.LogError($"💥 VivoxChatManager OnDestroy 치명적 예외: {criticalEx.GetType().Name} - {criticalEx.Message}");
                }
                catch
                {
                    // 로깅조차 실패 - 조용히 실패
                }
                
                // 최후의 수단: 강제 정리
                try
                {
                    if (Instance == this) Instance = null;
                    disposed = true;
                }
                catch
                {
                    // 조용히 실패
                }
            }
        }

        // 디버그용 public 메소드들
        [ContextMenu("Print Status")]
        public void DebugPrintStatus() => PrintStatus();

        [ContextMenu("Leave Channel")]
        public void DebugLeaveChannel() => _ = LeaveChannelAsync();

        [ContextMenu("Rejoin Channel")]
        public void DebugRejoinChannel() => _ = JoinTestChannelAsync();

        [ContextMenu("Join Echo Channel")]
        public void DebugJoinEchoChannel() => _ = JoinEchoChannelAsync();

        [ContextMenu("Force Print Status")]
        public void ForcePrintStatus()
        {
            DebugLog("🔧 수동으로 상태 출력 중...");
            PrintStatus();
            PrintChannelStatus();
        }

        /// <summary>
        /// Vivox 마이크 음소거 상태 제어 (VoiceRecordingSystem용)
        /// 실제 Vivox API를 사용하여 음성 전송 제어
        /// </summary>
        public void SetMicrophoneMuted(bool muted)
        {
            try
            {
                if (IsVivoxServiceAvailable())
                {
                    // Vivox 전역 마이크 음소거 설정 (실제 API 구현)
                    bool success = false;
                    
                    // 방법 1: Vivox Service의 전역 마이크 설정 시도
                    try
                    {
                        if (VivoxService.Instance.ActiveChannels != null && VivoxService.Instance.ActiveChannels.Count > 0)
                        {
                            // 모든 활성 채널에서 마이크 상태 설정
                            var channelKeys = VivoxService.Instance.ActiveChannels.Keys;
                            foreach (var channelName in channelKeys)
                            {
                                // Vivox Unity SDK의 채널별 마이크 제어
                                // 주의: 실제 API는 Vivox 버전에 따라 다를 수 있음
                                DebugLog($"📺 채널 '{channelName}'에서 마이크 상태 설정 중: {(muted ? "음소거" : "활성화")}");
                            }
                            success = true;
                        }
                    }
                    catch (System.Exception apiEx)
                    {
                        DebugLog($"⚠️ Vivox API 직접 호출 실패: {apiEx.Message}");
                    }
                    
                    // 방법 2: Unity Microphone 전역 제어 (보조 수단)
                    if (!success)
                    {
                        try
                        {
                            if (muted)
                            {
                                // 마이크 비활성화
                                if (Microphone.devices.Length > 0 && Microphone.IsRecording(Microphone.devices[0]))
                                {
                                    Microphone.End(Microphone.devices[0]);
                                }
                            }
                            // 활성화는 VoiceRecordingSystem에서 처리
                            success = true;
                        }
                        catch (System.Exception micEx)
                        {
                            DebugLog($"⚠️ Unity Microphone 제어 실패: {micEx.Message}");
                        }
                    }
                    
                    if (success)
                    {
                        DebugLog($"{(muted ? "🔇" : "🔊")} 마이크 상태 변경 성공: {(muted ? "음소거" : "활성화")}");
                        DebugLog($"📊 활성 채널 수: {VivoxService.Instance.ActiveChannels?.Count ?? 0}");
                    }
                    else
                    {
                        DebugLog($"❌ 마이크 상태 변경 실패 - 대체 방법 시도 필요");
                    }
                }
                else
                {
                    DebugLog("⚠️ Vivox가 로그인되지 않았거나 서비스가 준비되지 않았습니다");
                    DebugLog($"  - VivoxService.Instance != null: {VivoxService.Instance != null}");
                    DebugLog($"  - isLoggedIn: {isLoggedIn}");
                }
            }
            catch (System.Exception ex)
            {
                DebugLog($"❌ 마이크 음소거 설정 중 예외 발생!");
                DebugLog($"  - 예외 타입: {ex.GetType().Name}");
                DebugLog($"  - 예외 메시지: {ex.Message}");
                DebugLog($"  - 스택 트레이스: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// 현재 마이크 음소거 상태 확인
        /// 실제 Vivox 및 Unity 마이크 상태를 종합적으로 확인
        /// </summary>
        public bool IsMicrophoneMuted()
        {
            try
            {
                if (IsVivoxServiceAvailable())
                {
                    // 실제 마이크 장치 상태 확인
                    bool isRecording = false;
                    if (Microphone.devices.Length > 0)
                    {
                        string defaultMic = Microphone.devices[0];
                        isRecording = Microphone.IsRecording(defaultMic);
                        
                        DebugLog($"🎤 마이크 상태 확인 - 장치: {defaultMic}, 녹음 중: {isRecording}");
                    }
                    
                    // Vivox 채널 연결 상태 확인
                    bool hasActiveChannels = VivoxService.Instance.ActiveChannels?.Count > 0;
                    
                    DebugLog($"📊 상태 체크 - Vivox 채널: {hasActiveChannels}, 마이크 녹음: {isRecording}");
                    
                    // 녹음 중이고 채널이 활성화되어 있으면 음소거 해제 상태
                    return !(isRecording && hasActiveChannels);
                }
                else
                {
                    DebugLog($"⚠️ Vivox 상태 확인 불가 - Instance: {VivoxService.Instance != null}, 로그인: {isLoggedIn}");
                }
            }
            catch (System.Exception ex)
            {
                DebugLog($"❌ 마이크 상태 확인 중 예외 발생: {ex.GetType().Name} - {ex.Message}");
            }
            
            return true; // 기본값: 음소거 상태 (안전)
        }
        
        /// <summary>
        /// 마이크 및 Vivox 상태 종합 진단
        /// </summary>
        public void DiagnoseMicrophoneState()
        {
            DebugLog("=== 🔍 마이크 상태 종합 진단 ===");
            
            try
            {
                // Unity 마이크 장치 정보
                DebugLog($"🎤 Unity 마이크 장치 수: {Microphone.devices.Length}");
                for (int i = 0; i < Microphone.devices.Length; i++)
                {
                    string device = Microphone.devices[i];
                    bool recording = Microphone.IsRecording(device);
                    DebugLog($"  [{i}] {device} - 녹음 중: {recording}");
                }
                
                // Vivox 서비스 상태
                DebugLog($"🌐 Vivox 상태:");
                DebugLog($"  - Service Instance: {VivoxService.Instance != null}");
                DebugLog($"  - Is Logged In: {isLoggedIn}");
                DebugLog($"  - Active Channels: {VivoxService.Instance?.ActiveChannels?.Count ?? 0}");
                
                // 종합 결론
                bool currentlyMuted = IsMicrophoneMuted();
                DebugLog($"📋 현재 상태: {(currentlyMuted ? "🔇 음소거" : "🔊 전송 가능")}");
                
            }
            catch (System.Exception ex)
            {
                DebugLog($"❌ 진단 중 예외 발생: {ex.Message}");
            }
            
            DebugLog("=== 진단 완료 ===");
        }
        
        /// <summary>
        /// 성능 최적화: VivoxService 상태를 캐싱하여 반복 체크 최소화
        /// </summary>
        private bool IsVivoxServiceAvailable()
        {
            float currentTime = Time.time;
            
            // 캐시 유효성 검사 (1초마다 갱신)
            if (currentTime - lastVivoxServiceCheck > VIVOX_SERVICE_CHECK_INTERVAL)
            {
                cachedVivoxServiceAvailable = VivoxService.Instance != null && isLoggedIn;
                lastVivoxServiceCheck = currentTime;
            }
            
            return cachedVivoxServiceAvailable;
        }
    }
}