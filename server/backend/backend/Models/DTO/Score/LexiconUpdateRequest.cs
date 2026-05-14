namespace backend.Models.DTO.Score
{
    public class LexiconUpdateRequest
    {
        public string lemma { get; set; }
        public string pos { get; set; }
        public int base_score { get; set; }
        public List<string>? style_tags { get; set; }
        public Dictionary<string, double>? style_weights { get; set; }
    }
}