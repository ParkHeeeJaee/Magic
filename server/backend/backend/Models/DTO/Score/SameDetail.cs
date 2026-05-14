namespace backend.Models.DTO.Score
{
    public sealed class SameDetail
    {
        public string tag { get; }
        public int k { get; }
        public double bonus { get; }

        public SameDetail(string tag, int k, double bonus)
        {
            this.tag = tag;
            this.k = k;
            this.bonus = bonus;
        }
    }
}
