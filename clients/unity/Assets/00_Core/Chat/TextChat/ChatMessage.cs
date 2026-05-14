using System;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 채팅 메시지 데이터 구조
    /// </summary>
    [System.Serializable]
    public class ChatMessage
    {
        public string senderName;
        public string message;
        public string timestamp;
        public bool isSystemMessage;
        
        public ChatMessage(string sender, string msg, bool isSystem = false)
        {
            senderName = sender;
            message = msg;
            timestamp = DateTime.Now.ToString("HH:mm:ss");
            isSystemMessage = isSystem;
        }
    }
}