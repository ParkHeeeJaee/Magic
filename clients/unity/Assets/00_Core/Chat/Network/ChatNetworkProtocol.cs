using UnityEngine;
using Fusion;
using System;
using Unity.Collections;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 네트워크 채팅 시스템 프로토콜 정의
    /// 메시지 타입, 구조체, 상수 등을 관리
    /// </summary>
    public static class ChatNetworkProtocol
    {
        // 네트워크 메시지 타입
        public enum MessageType : byte
        {
            TextMessage = 1,        // 일반 텍스트 메시지
            SystemMessage = 2,      // 시스템 메시지
            VoiceStateChanged = 3,  // 음성 채팅 상태 변경
            PlayerJoined = 4,       // 플레이어 입장
            PlayerLeft = 5,         // 플레이어 퇴장
            HistoryRequest = 6,     // 히스토리 요청
            HistoryResponse = 7     // 히스토리 응답
        }
        
        // 네트워크 메시지 우선순위
        public enum MessagePriority : byte
        {
            Low = 1,        // 일반 채팅 메시지
            Normal = 2,     // 시스템 메시지
            High = 3,       // 음성 상태 변경
            Critical = 4    // 연결/해제 알림
        }
        
        // 프로토콜 상수
        public static class Constants
        {
            public const int MAX_MESSAGE_LENGTH = 256;
            public const int MAX_SENDER_NAME_LENGTH = 32;
            public const int MAX_HISTORY_MESSAGES = 100;
            public const int MESSAGE_TIMEOUT_MS = 5000;
            public const float HEARTBEAT_INTERVAL = 30.0f;
        }
        
        // 메시지 검증
        public static class Validation
        {
            public static bool IsValidMessage(string message)
            {
                return !string.IsNullOrEmpty(message) && 
                       message.Length <= Constants.MAX_MESSAGE_LENGTH &&
                       !ContainsForbiddenContent(message);
            }
            
            public static bool IsValidSenderName(string senderName)
            {
                return !string.IsNullOrEmpty(senderName) && 
                       senderName.Length <= Constants.MAX_SENDER_NAME_LENGTH &&
                       !senderName.Contains("<") && !senderName.Contains(">");
            }
            
            private static bool ContainsForbiddenContent(string message)
            {
                // 기본적인 필터링 로직
                string[] forbidden = { "<script>", "javascript:", "vbscript:" };
                string lowerMessage = message.ToLower();
                
                foreach (string item in forbidden)
                {
                    if (lowerMessage.Contains(item))
                        return true;
                }
                
                return false;
            }
        }
        
        // 메시지 포맷팅
        public static class Formatter
        {
            public static string FormatTimestamp(DateTime dateTime)
            {
                return dateTime.ToString("HH:mm:ss");
            }
            
            public static string FormatSystemMessage(string content)
            {
                return $"[시스템] {content}";
            }
            
            public static string FormatVoiceStateMessage(string playerName, bool isMuted)
            {
                return $"{playerName}님이 마이크를 {(isMuted ? "음소거" : "활성화")}했습니다.";
            }
            
            public static string FormatPlayerJoinMessage(string playerName)
            {
                return $"{playerName}님이 채팅에 참가했습니다.";
            }
            
            public static string FormatPlayerLeaveMessage(string playerName)
            {
                return $"{playerName}님이 채팅을 나갔습니다.";
            }
        }
        
        // 네트워크 성능 모니터링
        public static class Performance
        {
            private static int sentMessages = 0;
            private static int receivedMessages = 0;
            private static float lastResetTime = 0f;
            
            public static void RecordSentMessage()
            {
                sentMessages++;
            }
            
            public static void RecordReceivedMessage()
            {
                receivedMessages++;
            }
            
            public static (int sent, int received, float messagesPerSecond) GetStats()
            {
                float timeSinceReset = Time.time - lastResetTime;
                float messagesPerSecond = timeSinceReset > 0 ? (sentMessages + receivedMessages) / timeSinceReset : 0;
                
                return (sentMessages, receivedMessages, messagesPerSecond);
            }
            
            public static void ResetStats()
            {
                sentMessages = 0;
                receivedMessages = 0;
                lastResetTime = Time.time;
            }
        }
        
        // 에러 코드 정의
        public enum ErrorCode : int
        {
            None = 0,
            MessageTooLong = 1001,
            InvalidSenderName = 1002,
            ForbiddenContent = 1003,
            NetworkTimeout = 2001,
            ServerUnavailable = 2002,
            AuthenticationFailed = 3001,
            RateLimitExceeded = 4001,
            UnknownError = 9999
        }
        
        // 에러 메시지
        public static class ErrorMessages
        {
            public static string GetErrorMessage(ErrorCode errorCode)
            {
                return errorCode switch
                {
                    ErrorCode.MessageTooLong => "메시지가 너무 깁니다.",
                    ErrorCode.InvalidSenderName => "잘못된 발신자 이름입니다.",
                    ErrorCode.ForbiddenContent => "금지된 내용이 포함되어 있습니다.",
                    ErrorCode.NetworkTimeout => "네트워크 시간 초과입니다.",
                    ErrorCode.ServerUnavailable => "서버를 사용할 수 없습니다.",
                    ErrorCode.AuthenticationFailed => "인증에 실패했습니다.",
                    ErrorCode.RateLimitExceeded => "메시지 전송 한도를 초과했습니다.",
                    _ => "알 수 없는 오류입니다."
                };
            }
        }
    }
    
    /// <summary>
    /// 네트워크 채팅 메시지 구조체
    /// Fusion NetworkStruct를 사용하여 효율적인 네트워크 전송
    /// </summary>
    [System.Serializable]
    public struct NetworkChatMessage : INetworkStruct
    {
        public NetworkString<_32> senderName;
        public NetworkString<_256> content;
        public ChatNetworkProtocol.MessageType messageType;
        public ChatNetworkProtocol.MessagePriority priority;
        public int timestamp; // Unix timestamp
        public bool isLocalMessage;
        
        public NetworkChatMessage(string sender, string message, ChatNetworkProtocol.MessageType type, bool isLocal = false)
        {
            senderName = sender;
            content = message;
            messageType = type;
            priority = GetPriorityForType(type);
            timestamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            isLocalMessage = isLocal;
        }
        
        private static ChatNetworkProtocol.MessagePriority GetPriorityForType(ChatNetworkProtocol.MessageType type)
        {
            return type switch
            {
                ChatNetworkProtocol.MessageType.TextMessage => ChatNetworkProtocol.MessagePriority.Low,
                ChatNetworkProtocol.MessageType.SystemMessage => ChatNetworkProtocol.MessagePriority.Normal,
                ChatNetworkProtocol.MessageType.VoiceStateChanged => ChatNetworkProtocol.MessagePriority.High,
                ChatNetworkProtocol.MessageType.PlayerJoined => ChatNetworkProtocol.MessagePriority.Critical,
                ChatNetworkProtocol.MessageType.PlayerLeft => ChatNetworkProtocol.MessagePriority.Critical,
                _ => ChatNetworkProtocol.MessagePriority.Normal
            };
        }
        
        public DateTime GetDateTime()
        {
            return DateTimeOffset.FromUnixTimeSeconds(timestamp).DateTime;
        }
        
        public bool IsValid()
        {
            return ChatNetworkProtocol.Validation.IsValidSenderName(senderName.ToString()) &&
                   ChatNetworkProtocol.Validation.IsValidMessage(content.ToString());
        }
    }
}