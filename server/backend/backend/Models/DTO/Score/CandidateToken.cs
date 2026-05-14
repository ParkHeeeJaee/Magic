namespace backend.Models.DTO.Score
{
    public sealed class CandidateToken
    {
        public string lemma { get; }
        public string pos { get; }
        public int base_score { get; }
        public List<string> style_tags { get; }
        public Dictionary<string, double> style_weights { get; }
        public bool updated { get; set; }

        public CandidateToken(string lemma, string pos, int base_score, List<string> style_tags, Dictionary<string, double> style_weights)
        {
            this.lemma = lemma;
            this.pos = pos;
            this.base_score = base_score;
            this.style_tags = style_tags;
            this.style_weights = style_weights;
            this.updated = false;
        }

        public override string ToString()
        => $"lemma='{lemma}', pos='{pos}', base={base_score}, tags=[{string.Join(",", style_tags ?? new())}], updated={updated}";
    }
}