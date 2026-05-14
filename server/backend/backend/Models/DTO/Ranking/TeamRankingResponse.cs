namespace backend.Models.DTO.Ranking
{
    public class TeamRankingResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<TeamRankingData>? Data { get; set; }
    }

    public class TeamRankingData
    {
        public long UserId { get; set; }
        public string Nickname { get; set; } = string.Empty;
        public int Score { get; set; }
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int Rank { get; set; }
    }
}
