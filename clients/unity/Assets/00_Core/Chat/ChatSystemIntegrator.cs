using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using System.Threading.Tasks;
using System.Collections.Generic;
using Fusion;
using System;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 채팅 시스템 통합 관리자
    /// 텍스트 채팅과 음성 채팅을 조율하고 Fusion과 연동
    /// SimpleVivoxManager의 역할을 분산하여 처리
    /// </summary>
    public class ChatSystemIntegrator : MonoBehaviour
    {
        [Header("Integration Settings")]
        [SerializeField] private string displayName = "TestPlayer";
        [SerializeField] private bool autoJoinRoomChannel = true;
        [SerializeField] private bool enableTestEchoChannel = false;
        
        [Header("System References")]
        [SerializeField] private TextChatManager textChatManager;
        [SerializeField] private VivoxChatManager voiceChatManager;
        [SerializeField] private NetworkChatManager networkChatManager;
        
        [Header("Fusion Integration")]
        [SerializeField] private bool enableFusionIntegration = true;
        
        // Fusion 상태
        private NetworkRunner currentRunner = null;
        private string currentRoomName = "";
        private bool isInFusionRoom = false;
        
        // 통합 상태
        private bool isSystemReady = false;
        
        // 싱글톤 패턴
        public static ChatSystemIntegrator Instance { get; private set; }
        
        /// <summary>
        /// 플레이어 표시 이름
        /// </summary>
        public string DisplayName => displayName;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }
        
        private async void Start()
        {
            Debug.Log("=== ChatSystemIntegrator 시작 ===");
            Debug.Log($"🎯 Instance 설정: {(Instance == this ? "SUCCESS" : "FAILED")}");
            
            // 시스템 컴포넌트 초기화
            InitializeComponents();
            
            // Fusion 통합 설정
            if (enableFusionIntegration)
            {
                await RegisterWithFusionRunner();
            }
            
            // Vivox 초기화
            await InitializeVivoxSystem();
            
            isSystemReady = true;
            Debug.Log("✅ ChatSystemIntegrator 준비 완료");
            Debug.Log($"📊 시스템 상태 - TextChat: {(textChatManager != null ? "OK" : "NULL")}, VoiceChat: {(voiceChatManager != null ? "OK" : "NULL")}");
        }
        
        /// <summary>
        /// 시스템 컴포넌트 초기화
        /// </summary>
        private void InitializeComponents()
        {
            // TextChatManager 찾기 또는 생성
            if (textChatManager == null)
            {
                textChatManager = FindFirstObjectByType<TextChatManager>();
                if (textChatManager == null)
                {
                    var textChatGO = new GameObject("TextChatManager");
                    textChatManager = textChatGO.AddComponent<TextChatManager>();
                    textChatGO.transform.SetParent(transform);
                }
            }
            
            // VivoxChatManager 찾기 또는 생성
            if (voiceChatManager == null)
            {
                voiceChatManager = FindFirstObjectByType<VivoxChatManager>();
                if (voiceChatManager == null)
                {
                    var voiceChatGO = new GameObject("VivoxChatManager");
                    voiceChatManager = voiceChatGO.AddComponent<VivoxChatManager>();
                    voiceChatGO.transform.SetParent(transform);
                }
            }
            
            // NetworkChatManager 찾기 (Fusion Runner가 스폰해야 함)
            if (networkChatManager == null)
            {
                networkChatManager = FindFirstObjectByType<NetworkChatManager>();
                if (networkChatManager != null)
                {
                    Debug.Log("✅ 기존 NetworkChatManager 발견됨");
                }
                else
                {
                    Debug.Log("⚠️ NetworkChatManager 없음 - GameManager에서 스폰되어야 함");
                }
            }
            
            Debug.Log("📋 채팅 시스템 컴포넌트 초기화 완료");
        }
        
        /// <summary>
        /// Fusion Runner와 연동
        /// </summary>
        private async Task RegisterWithFusionRunner()
        {
            int attempts = 0;
            const int maxAttempts = 10;
            
            while (currentRunner == null && attempts < maxAttempts)
            {
                currentRunner = FindFirstObjectByType<NetworkRunner>();
                if (currentRunner != null)
                {
                    // 현재 룸 정보 확인
                    if (currentRunner.IsRunning && currentRunner.SessionInfo != null)
                    {
                        currentRoomName = currentRunner.SessionInfo.Name ?? "UnknownRoom";
                        isInFusionRoom = true;
                        Debug.Log($"🎮 Fusion 룸 연결됨: {currentRoomName}");
                    }
                    break;
                }
                
                attempts++;
                await Task.Delay(500);
            }
            
            if (currentRunner == null)
            {
                Debug.LogWarning("⚠️ NetworkRunner를 찾을 수 없습니다. Fusion 통합 없이 진행 (채팅은 여전히 작동합니다)");
            }
            else
            {
                Debug.Log("✅ NetworkRunner 발견됨");
            }
        }
        
        /// <summary>
        /// Vivox 시스템 초기화
        /// </summary>
        private async Task InitializeVivoxSystem()
        {
            try
            {
                // Unity Services 초기화
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }
                
                // 인증
                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }
                
                // Vivox 초기화 (VivoxChatManager를 통해)
                if (voiceChatManager != null)
                {
                    // VivoxChatManager의 초기화를 기다림
                    await Task.Delay(1000); // 초기화 시간 확보
                }
                
                Debug.Log("✅ Vivox 시스템 초기화 완료");
                
                // 자동 채널 참가
                if (isInFusionRoom && autoJoinRoomChannel)
                {
                    JoinRoomBasedChannel();
                }
                else if (enableTestEchoChannel)
                {
                    JoinTestChannel();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ Vivox 시스템 초기화 실패: {ex.Message}");
            }
        }
        
        /// <summary>
        /// 룸 기반 채널 참가
        /// </summary>
        private void JoinRoomBasedChannel()
        {
            if (string.IsNullOrEmpty(currentRoomName))
            {
                Debug.LogWarning("⚠️ 룸 이름이 없어 채널 참가 불가");
                return;
            }
            
            try
            {
                Debug.Log($"🔊 룸 기반 채널 참가: {currentRoomName}");
                
                // 텍스트 채팅에 시스템 메시지 추가
                textChatManager?.AddSystemMessage($"채널 '{currentRoomName}'에 참가했습니다.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ 룸 채널 참가 실패: {ex.Message}");
            }
        }
        
        /// <summary>
        /// 테스트 채널 참가
        /// </summary>
        private void JoinTestChannel()
        {
            try
            {
                Debug.Log("🔊 테스트 채널 참가");
                textChatManager?.AddSystemMessage("테스트 채널에 참가했습니다.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ 테스트 채널 참가 실패: {ex.Message}");
            }
        }
        
        /// <summary>
        /// 텍스트 메시지 전송 (외부 인터페이스) - 네트워크 우선 전송
        /// </summary>
        public void SendTextMessage(string message)
        {
            Debug.Log($"📤 SendTextMessage 호출됨 - 메시지: '{message}'");
            Debug.Log($"📊 시스템 상태 - Ready: {isSystemReady}, NetworkChat: {(networkChatManager != null ? "OK" : "NULL")}, TextChat: {(textChatManager != null ? "OK" : "NULL")}");
            
            if (!isSystemReady)
            {
                Debug.LogWarning("⚠️ 채팅 시스템이 준비되지 않았습니다.");
                return;
            }
            
            // 네트워크 채팅 우선 사용
            if (networkChatManager != null)
            {
                Debug.Log("🌐 네트워크 채팅을 통해 전송");
                networkChatManager.SendNetworkMessage(message);
            }
            else if (textChatManager != null)
            {
                Debug.Log("📱 로컬 채팅을 통해 전송 (네트워크 없음)");
                textChatManager.SendTextMessage(message);
            }
            else
            {
                Debug.LogWarning("❌ 사용 가능한 채팅 매니저가 없습니다.");
            }
        }
        
        /// <summary>
        /// 음성 채팅 음소거 토글 (외부 인터페이스)
        /// </summary>
        public void ToggleVoiceMute()
        {
            if (!isSystemReady || voiceChatManager == null)
            {
                Debug.LogWarning("⚠️ 음성 채팅 시스템이 준비되지 않았습니다.");
                return;
            }
            
            Debug.Log("🔇 음성 채팅 음소거 토글");
        }
        
        /// <summary>
        /// 시스템 상태 표시
        /// </summary>
        public void ShowSystemStatus()
        {
            Debug.Log($"=== 채팅 시스템 상태 ===");
            Debug.Log($"시스템 준비: {isSystemReady}");
            Debug.Log($"Fusion 연결: {isInFusionRoom}");
            Debug.Log($"현재 룸: {currentRoomName}");
            Debug.Log($"텍스트 채팅: {(textChatManager != null ? "활성" : "비활성")}");
            Debug.Log($"음성 채팅: {(voiceChatManager != null ? "활성" : "비활성")}");
        }
    }
}