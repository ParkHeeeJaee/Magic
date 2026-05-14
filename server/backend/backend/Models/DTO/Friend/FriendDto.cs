using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTO.Friend
{
    public class FriendDto
    {
        public long UserId { get; set; }
        public long FriendId { get; set; }
        public string FriendNickname { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class FriendListResponseDto
    {
        public List<FriendDto> Friends { get; set; } = new List<FriendDto>();
        public int TotalCount { get; set; }
    }

    public class RemoveFriendDto
    {
        [Required]
        public long FriendId { get; set; }
    }
}
