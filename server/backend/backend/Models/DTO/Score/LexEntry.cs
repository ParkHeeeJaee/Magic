namespace backend.Models.DTO.Score
{
    public sealed class LexEntry
    {
        public string lemma { get; }
        public string pos { get; }
        public int base_score { get; }
        public List<string> style_tags { get; }
        public Dictionary<string, double> style_weights { get; }

        public LexEntry(string lemma, string pos, int base_score, List<string> style_tags,
            Dictionary<string, double>? style_weights = null)
        {
            this.lemma = lemma;
            this.pos = pos;
            this.base_score = base_score;
            this.style_tags = style_tags;
            this.style_weights = style_weights ?? new Dictionary<string, double>();
        }
    }

    public sealed class LexiconRow
    {
        public string? lemma { get; set; }
        public string? pos { get; set; }
        public int base_score { get; set; }
        public List<string>? style_tags { get; set; }
        public Dictionary<string, int>? style_weights { get; set; }
    }

    public sealed class Token
    {
        public string lemma { get; set; } = "";
        public string pos { get; set; } = "NNP";
    }
}
