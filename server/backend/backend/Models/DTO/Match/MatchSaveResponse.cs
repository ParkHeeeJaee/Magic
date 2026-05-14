namespace backend.Models.DTO.Match
{
    public class MatchSaveResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public long MatchId { get; set; }
        public int ScoreChange { get; set; }
    }
}
