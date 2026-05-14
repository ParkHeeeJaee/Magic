using backend.Models.DTO.Match;

namespace backend.Services.Interfaces
{
    public interface IMatchService
    {
        Task<MatchSaveResponse> SaveMatchResultAsync(MatchSaveRequest request, long userId);
        Task<MatchHistoryResponse> GetUserMatchHistoryAsync(long userId);
    }
}
