namespace backend.Models.DTO.Score
{
    public class PagedResult<T>
    {
        public int total { get; }
        public List<T> items { get; }

        public PagedResult(int total, List<T> items)
        {
            this.total = total;
            this.items = items;
        }
    }
}