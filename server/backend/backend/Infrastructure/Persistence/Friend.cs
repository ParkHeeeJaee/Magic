using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace backend.Infrastructure.Persistence
{
    [Table("friends")]
    public class Friend
    {
        [Key]
        [Column("user_id")]
        public long UserId { get; set; }

        [Key]
        [Column("friend_id")]
        public long FriendId { get; set; }

        [Required]
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User? User { get; set; }

        [ForeignKey("FriendId")]
        public virtual User? FriendUser { get; set; }
    }
}
