using backend.Models.DTO.Ranking;

namespace backend.Services.Interfaces
{
    public interface IRankingService
    {
        Task<SoloRankingResponse> GetAllSoloRankingsAsync();
        Task<TeamRankingResponse> GetAllTeamRankingsAsync();
    }
}
