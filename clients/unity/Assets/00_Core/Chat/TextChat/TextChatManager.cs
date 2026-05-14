using UnityEngine;
using System.Collections.Generic;
using System;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 텍스트 채팅 전용 관리자
    /// 텍스트 메시지 처리 및 히스토리 관리
    /// </summary>
    public class TextChatManager : MonoBehaviour
    {
        [Header("Text Chat Settings")]
        [SerializeField] private bool enableTextChat = true;
        [SerializeField] private int maxChatMessages = 50;
        
        // 텍스트 채팅 상태
        private List<ChatMessage> chatMessages = new List<ChatMessage>();
        
        // 텍스트 채팅 이벤트
        public Action<string, string> OnTextMessageReceived; // (senderName, message)
        public Action<List<ChatMessage>> OnChatHistoryUpdated;
        
        // 싱글톤 패턴
        public static TextChatManager Instance { get; private set; }
        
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
        
        /// <summary>
        /// 텍스트 메시지 전송
        /// </summary>
        public void SendTextMessage(string message)
        {
            if (!enableTextChat || string.IsNullOrEmpty(message))
                return;
                
            // 실제 전송 로직은 VoiceChatManager나 네트워크 시스템과 연동
            var chatMessage = new ChatMessage("LocalPlayer", message);
            AddChatMessage(chatMessage);
            
            Debug.Log($"📝 텍스트 메시지 전송: {message}");
        }
        
        /// <summary>
        /// 채팅 메시지 추가 (수신 시)
        /// </summary>
        public void AddChatMessage(ChatMessage message)
        {
            chatMessages.Add(message);
            
            // 최대 메시지 수 제한
            if (chatMessages.Count > maxChatMessages)
            {
                chatMessages.RemoveAt(0);
            }
            
            // UI 업데이트 이벤트 발생
            OnTextMessageReceived?.Invoke(message.senderName, message.message);
            OnChatHistoryUpdated?.Invoke(new List<ChatMessage>(chatMessages));
        }
        
        /// <summary>
        /// 시스템 메시지 추가
        /// </summary>
        public void AddSystemMessage(string message)
        {
            var systemMessage = new ChatMessage("System", message, true);
            AddChatMessage(systemMessage);
        }
        
        /// <summary>
        /// 채팅 히스토리 가져오기
        /// </summary>
        public List<ChatMessage> GetChatHistory()
        {
            return new List<ChatMessage>(chatMessages);
        }
        
        /// <summary>
        /// 채팅 히스토리 초기화
        /// </summary>
        public void ClearChatHistory()
        {
            chatMessages.Clear();
            OnChatHistoryUpdated?.Invoke(new List<ChatMessage>(chatMessages));
        }
    }
}