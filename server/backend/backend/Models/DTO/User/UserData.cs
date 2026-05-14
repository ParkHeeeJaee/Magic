namespace backend.Models.DTO.User
{
    public class UserData
    {
        public long Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Nickname { get; set; } = string.Empty;
        public string Uuid { get; set; } = string.Empty;
        public int? Character { get; set; }
        public DateTime CreatedAt { get; set; }
        
        // 랭킹 정보
        public int SoloScore { get; set; } = 1000;
        public int SoloWins { get; set; } = 0;
        public int SoloLosses { get; set; } = 0;
        public int SoloRank { get; set; } = 1;
        public int TeamScore { get; set; } = 1000;
        public int TeamWins { get; set; } = 0;
        public int TeamLosses { get; set; } = 0;
        public int TeamRank { get; set; } = 1;
    }
}
