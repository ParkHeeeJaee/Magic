using backend.Models.DTO.Ranking;
using backend.Infrastructure.Persistence;

namespace backend.Repository.Interfaces
{
    public interface IRankingRepository
    {
        Task<List<SoloRankingData>> GetAllSoloRankingsAsync();
        Task<List<TeamRankingData>> GetAllTeamRankingsAsync();
        Task<SoloRanking?> GetSoloRankingByUserIdAsync(long userId);
        Task<TeamRanking?> GetTeamRankingByUserIdAsync(long userId);
        Task<SoloRanking> UpdateSoloRankingAsync(SoloRanking ranking);
        Task<TeamRanking> UpdateTeamRankingAsync(TeamRanking ranking);
        Task SaveChangesAsync();
    }
}
