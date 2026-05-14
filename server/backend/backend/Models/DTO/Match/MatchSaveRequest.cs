using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTO.Match
{
    public class MatchSaveRequest
    {
        [Required]
        public string Result { get; set; } = string.Empty; // "WIN" or "LOSE"
    }
}
