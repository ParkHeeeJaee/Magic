namespace backend.Models.DTO.Score
{
    public sealed class ScoreResult
    {
        public int N { get; }
        public double base_raw { get; }
        public double Base { get; }
        public double S_same { get; }
        public double S_cross { get; }
        public double S { get; }
        public double cap { get; }
        public double S_capped { get; }
        public double Score { get; }

        public List<SameDetail> same_details { get; }
        public List<CrossDetail> cross_details { get; }
        public List<PerToken> per_token { get; }

        public ScoreResult(
            int N, double base_raw, double Base, double S_same, double S_cross, double S, double cap, double S_capped, double Score,
            List<SameDetail> same_details, List<CrossDetail> cross_details, List<PerToken> per_token)
        {
            this.N = N;
            this.base_raw = base_raw;
            this.Base = Base;
            this.S_same = S_same;
            this.S_cross = S_cross;
            this.S = S;
            this.cap = cap;
            this.S_capped = S_capped;
            this.Score = Score;
            this.same_details = same_details;
            this.cross_details = cross_details;
            this.per_token = per_token;
        }
    }
}
