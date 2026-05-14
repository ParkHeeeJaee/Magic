namespace backend.Models.DTO.Score
{
    public sealed class CrossDetail
    {
        public string[] pair { get; }
        public int i { get; }
        public int j { get; }
        public int abs_gap { get; }
        public int valid_gap { get; }
        public double weight { get; }
        public double s0 { get; }
        public double add { get; }

        public CrossDetail(string[] pair, int i, int j, int abs_gap, int valid_gap, double weight, double s0, double add)
        {
            this.pair = pair;
            this.i = i;
            this.j = j;
            this.abs_gap = abs_gap;
            this.valid_gap = valid_gap;
            this.weight = weight;
            this.s0 = s0;
            this.add = add;
        }
    }
}
