using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace backend.Infrastructure.Persistence
{
    [Table("friend_requests")]
    public class FriendRequest
    {
        [Key]
        [Column("id")]
        public long Id { get; set; }

        [Required]
        [Column("from_user_id")]
        public long FromUserId { get; set; }

        [Required]
        [Column("to_user_id")]
        public long ToUserId { get; set; }

        [Required]
        [Column("status")]
        [MaxLength(20)]
        public string Status { get; set; } = "PENDING";

        [Required]
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("FromUserId")]
        public virtual User? FromUser { get; set; }

        [ForeignKey("ToUserId")]
        public virtual User? ToUser { get; set; }
    }
}
