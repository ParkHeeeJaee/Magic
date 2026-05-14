using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTO.Friend
{
    public class FriendRequestDto
    {
        public long Id { get; set; }
        public long FromUserId { get; set; }
        public long ToUserId { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class SendFriendRequestDto
    {
        [Required]
        public long ToUserId { get; set; }
    }

    public class ProcessFriendRequestDto
    {
        [Required]
        public long FromUserId { get; set; }
        
        [Required]
        public string Action { get; set; } = string.Empty; // "ACCEPT" or "REJECT"
    }

    public class FriendRequestResponseDto
    {
        public long Id { get; set; }
        public long FromUserId { get; set; }
        public string FromUserNickname { get; set; } = string.Empty;
        public long ToUserId { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
