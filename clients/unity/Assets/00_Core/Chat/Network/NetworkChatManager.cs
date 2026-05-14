using UnityEngine;
using Fusion;
using System.Collections.Generic;
using System;
using Unity.Collections;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 네트워크 기반 텍스트 채팅 시스템
    /// Fusion RPC를 사용하여 실시간 메시지 동기화
    /// </summary>
    public class NetworkChatManager : NetworkBehaviour
    {
        [Header("Network Chat Settings")]
        [SerializeField] private bool enableChatLogging = true;
        
        // 로컬 텍스트 채팅 시스템과 연동
        private TextChatManager localTextChatManager;
        private VivoxChatManager vivoxChatManager;
        
        // 네트워크 메시지 히스토리 (모든 클라이언트 동기화)
        [Networked] public NetworkString<_32> LastSenderName { get; set; }
        [Networked, Capacity(256)] public string LastMessage { get; set; }
        [Networked] public int MessageCount { get; set; }
        
        // 네트워크 이벤트
        public Action<string, string, bool> OnNetworkMessageReceived; // (sender, message, isLocal)
        
        // 싱글톤 패턴
        public static NetworkChatManager Instance { get; private set; }
        
        public override void Spawned()
        {
            // 싱글톤 설정
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                // 중복 인스턴스 제거
                Runner.Despawn(Object);
                return;
            }
            
            // 로컬 텍스트 채팅 매니저 연결
            localTextChatManager = TextChatManager.Instance ?? FindFirstObjectByType<TextChatManager>();
            if (localTextChatManager == null)
            {
                Debug.LogWarning("⚠️ NetworkChatManager: TextChatManager를 찾을 수 없습니다!");
            }
            
            // Vivox 채팅 매니저 연결
            vivoxChatManager = VivoxChatManager.Instance ?? FindFirstObjectByType<VivoxChatManager>();
            if (vivoxChatManager != null)
            {
                // Vivox 이벤트 구독
                vivoxChatManager.OnPlayerJoinedVoiceChat += OnVivoxPlayerJoined;
                vivoxChatManager.OnPlayerLeftVoiceChat += OnVivoxPlayerLeft;
                vivoxChatManager.OnPlayerVoiceStateChanged += OnVivoxPlayerStateChanged;
                Debug.Log("✅ Vivox 이벤트 구독 완료");
            }
            
            Debug.Log($"🌐 NetworkChatManager 네트워크 스폰 완료 - Runner: {Runner.name}");
            Debug.Log($"📊 클라이언트 정보 - GameMode: {Runner.GameMode}, IsClient: {Runner.IsClient}");
            
            // 기존 메시지 히스토리 요청 (Host가 아닌 경우)
            if (Runner.GameMode != GameMode.Host)
            {
                RequestMessageHistory();
            }
        }
        
        /// <summary>
        /// 텍스트 메시지 네트워크 전송 (외부 API)
        /// </summary>
        public void SendNetworkMessage(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;
                
            if (Runner == null || !Runner.IsRunning)
            {
                Debug.LogWarning("⚠️ NetworkRunner가 실행되지 않음 - 로컬 전용으로 전송");
                localTextChatManager?.SendTextMessage(message);
                return;
            }
            
            // 플레이어 이름 가져오기 (ChatSystemIntegrator에서)
            string senderName = GetPlayerDisplayName();
            
            Debug.Log($"📤 네트워크 메시지 전송 - 발신자: {senderName}, 메시지: '{message}'");
            
            // RPC를 통해 모든 클라이언트에 브로드캐스트
            BroadcastTextMessageRPC(senderName, message);
        }
        
        /// <summary>
        /// 모든 클라이언트에 텍스트 메시지 브로드캐스트
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.All)]
        private void BroadcastTextMessageRPC(string senderName, string message)
        {
            bool isLocalMessage = IsLocalPlayer(senderName);
            
            Debug.Log($"📨 RPC 메시지 수신 - 발신자: {senderName}, 로컬: {isLocalMessage}");
            Debug.Log($"📄 메시지 내용: '{message}'");
            
            // 네트워크 상태 업데이트 (Host만)
            if (Runner.GameMode == GameMode.Host)
            {
                LastSenderName = senderName;
                LastMessage = message;
                MessageCount++;
            }
            
            // 로컬 텍스트 채팅에 메시지 추가
            if (localTextChatManager != null)
            {
                var chatMessage = new ChatMessage(senderName, message, false);
                localTextChatManager.AddChatMessage(chatMessage);
            }
            
            // 네트워크 메시지 이벤트 발생
            OnNetworkMessageReceived?.Invoke(senderName, message, isLocalMessage);
            
            // 로깅
            if (enableChatLogging)
            {
                Debug.Log($"💬 [{DateTime.Now:HH:mm:ss}] {senderName}: {message}");
            }
        }
        
        /// <summary>
        /// 시스템 메시지 네트워크 전송
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.All)]
        public void BroadcastSystemMessageRPC(string systemMessage)
        {
            Debug.Log($"📢 시스템 메시지 수신: {systemMessage}");
            
            // 로컬 텍스트 채팅에 시스템 메시지 추가
            if (localTextChatManager != null)
            {
                localTextChatManager.AddSystemMessage(systemMessage);
            }
            
            // 네트워크 이벤트 발생 (시스템 메시지는 로컬이 아님)
            OnNetworkMessageReceived?.Invoke("System", systemMessage, false);
        }
        
        /// <summary>
        /// 메시지 히스토리 요청 (새로 접속한 클라이언트용)
        /// </summary>
        private void RequestMessageHistory()
        {
            if (Runner.GameMode == GameMode.Host)
                return;
                
            Debug.Log("📜 메시지 히스토리 요청 중...");
            RequestHistoryRPC();
        }
        
        /// <summary>
        /// 메시지 히스토리 요청 RPC
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RequestHistoryRPC()
        {
            // Host가 현재까지의 메시지 히스토리 전송
            if (Runner.IsServer && localTextChatManager != null)
            {
                var history = localTextChatManager.GetChatHistory();
                Debug.Log($"📚 히스토리 전송 - {history.Count}개 메시지");
                
                foreach (var msg in history)
                {
                    // 시스템 메시지와 일반 메시지 구분하여 전송
                    if (msg.isSystemMessage)
                    {
                        SendHistorySystemMessageRPC(msg.message);
                    }
                    else
                    {
                        SendHistoryMessageRPC(msg.senderName, msg.message);
                    }
                }
            }
        }
        
        /// <summary>
        /// 히스토리 메시지 전송 (새 클라이언트에게)
        /// </summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void SendHistoryMessageRPC(string senderName, string message)
        {
            if (Runner.GameMode != GameMode.Host) // Host는 이미 메시지를 가지고 있음
            {
                if (localTextChatManager != null)
                {
                    var chatMessage = new ChatMessage(senderName, message, false);
                    localTextChatManager.AddChatMessage(chatMessage);
                }
            }
        }
        
        /// <summary>
        /// 히스토리 시스템 메시지 전송 (새 클라이언트에게)
        /// </summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void SendHistorySystemMessageRPC(string systemMessage)
        {
            if (Runner.GameMode != GameMode.Host) // Host는 이미 메시지를 가지고 있음
            {
                localTextChatManager?.AddSystemMessage(systemMessage);
            }
        }
        
        /// <summary>
        /// 플레이어 표시 이름 가져오기
        /// </summary>
        private string GetPlayerDisplayName()
        {
            // ChatSystemIntegrator에서 이름 가져오기
            if (ChatSystemIntegrator.Instance != null)
            {
                return ChatSystemIntegrator.Instance.DisplayName;
            }
            
            // Runner의 Local Player 정보 사용
            if (Runner != null && Runner.LocalPlayer != null)
            {
                return $"Player_{Runner.LocalPlayer.PlayerId}";
            }
            
            // 기본값
            return "Unknown_Player";
        }
        
        /// <summary>
        /// 로컬 플레이어 메시지인지 확인
        /// </summary>
        private bool IsLocalPlayer(string senderName)
        {
            string localPlayerName = GetPlayerDisplayName();
            return senderName.Equals(localPlayerName, StringComparison.OrdinalIgnoreCase);
        }
        
        /// <summary>
        /// 네트워크 채팅 통계 정보
        /// </summary>
        public void ShowNetworkChatStats()
        {
            Debug.Log("=== 🌐 네트워크 채팅 통계 ===");
            Debug.Log($"총 메시지 수: {MessageCount}");
            Debug.Log($"마지막 발신자: {LastSenderName}");
            Debug.Log($"마지막 메시지: {LastMessage}");
            Debug.Log($"연결된 클라이언트: {Runner?.SessionInfo?.PlayerCount ?? 0}");
            Debug.Log($"GameMode: {Runner?.GameMode}, IsClient: {Runner?.IsClient}");
            Debug.Log("=== 통계 완료 ===");
        }
        
        /// <summary>
        /// 플레이어 연결/해제 알림
        /// </summary>
        public void NotifyPlayerJoined(string playerName)
        {
            BroadcastSystemMessageRPC($"{playerName}님이 채팅에 참가했습니다.");
        }
        
        public void NotifyPlayerLeft(string playerName)
        {
            BroadcastSystemMessageRPC($"{playerName}님이 채팅을 나갔습니다.");
        }
        
        /// <summary>
        /// Vivox 플레이어 참가 이벤트 처리
        /// </summary>
        private void OnVivoxPlayerJoined(string playerName)
        {
            Debug.Log($"🎤 Vivox 플레이어 참가: {playerName}");
            BroadcastSystemMessageRPC($"{playerName}님이 음성 채팅에 참가했습니다.");
        }
        
        /// <summary>
        /// Vivox 플레이어 나가기 이벤트 처리
        /// </summary>
        private void OnVivoxPlayerLeft(string playerName)
        {
            Debug.Log($"🎤 Vivox 플레이어 나가기: {playerName}");
            BroadcastSystemMessageRPC($"{playerName}님이 음성 채팅에서 나갔습니다.");
        }
        
        /// <summary>
        /// Vivox 플레이어 음성 상태 변경 이벤트 처리
        /// </summary>
        private void OnVivoxPlayerStateChanged(string playerName, bool isMuted)
        {
            Debug.Log($"🎤 Vivox 플레이어 상태 변경: {playerName} - 음소거: {isMuted}");
            BroadcastSystemMessageRPC($"{playerName}님이 마이크를 {(isMuted ? "음소거" : "활성화")}했습니다.");
        }
        
        /// <summary>
        /// 음성 채팅 상태 동기화 RPC
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.All)]
        public void SyncVoiceChatStateRPC(string playerName, bool isInVoiceChat, bool isMuted)
        {
            Debug.Log($"🎤 음성 채팅 상태 동기화 - {playerName}: 참가={isInVoiceChat}, 음소거={isMuted}");
            
            // 상태 정보를 UI에 반영할 수 있도록 이벤트 발생
            // 추후 UI 시스템에서 활용
        }
        
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // Vivox 이벤트 구독 해제
            if (vivoxChatManager != null)
            {
                vivoxChatManager.OnPlayerJoinedVoiceChat -= OnVivoxPlayerJoined;
                vivoxChatManager.OnPlayerLeftVoiceChat -= OnVivoxPlayerLeft;
                vivoxChatManager.OnPlayerVoiceStateChanged -= OnVivoxPlayerStateChanged;
            }
            
            if (Instance == this)
            {
                Instance = null;
            }
            
            Debug.Log("🌐 NetworkChatManager 네트워크 디스폰 완료");
        }
    }
}