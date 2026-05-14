using backend.Infrastructure.Persistence;

namespace backend.Repository.Interfaces
{
    public interface IMatchRepository
    {
        Task<Match> CreateMatchAsync(Match match);
        Task<List<Match>> GetUserMatchHistoryAsync(long userId);
    }
}
