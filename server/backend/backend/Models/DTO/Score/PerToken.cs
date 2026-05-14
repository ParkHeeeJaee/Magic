namespace backend.Models.DTO.Score
{
    public sealed class PerToken
    {
        public string lemma { get; }
        public string pos { get; }
        public int base_score { get; }
        public List<string> style_tags { get; }
        public bool valid { get; }

        public PerToken(string lemma, string pos, int base_score, List<string> style_tags, bool valid)
        {
            this.lemma = lemma;
            this.pos = pos;
            this.base_score = base_score;
            this.style_tags = style_tags;
            this.valid = valid;
        }

        public override string ToString()
        => $"lemma='{lemma}', pos='{pos}', base={base_score}, tags=[{string.Join(",", style_tags ?? new())}], valid={valid}";
    }
}
