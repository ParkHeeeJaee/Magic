namespace backend.Infrastructure.Persistence
{
    public class SoloRanking
    {
        public long UserId { get; set; }
        public int Score { get; set; } = 1000;
        public int Wins { get; set; } = 0;
        public int Losses { get; set; } = 0;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        
        // Navigation property
        public User User { get; set; } = null!;
    }
}
