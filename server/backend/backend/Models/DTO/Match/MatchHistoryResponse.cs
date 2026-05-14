namespace backend.Models.DTO.Match
{
    public class MatchHistoryResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<MatchHistoryItem> Matches { get; set; } = new List<MatchHistoryItem>();
    }

    public class MatchHistoryItem
    {
        public long Id { get; set; }
        public long UserId { get; set; }
        public string UserNickname { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty; // "WIN" or "LOSE"
        public DateTime CreatedAt { get; set; }
    }
}
