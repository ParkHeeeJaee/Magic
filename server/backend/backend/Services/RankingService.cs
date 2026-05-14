using backend.Models.DTO.Ranking;
using backend.Repository.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services
{
    public class RankingService : IRankingService
    {
        private readonly IRankingRepository _rankingRepository;

        public RankingService(IRankingRepository rankingRepository)
        {
            _rankingRepository = rankingRepository;
        }

        public async Task<SoloRankingResponse> GetAllSoloRankingsAsync()
        {
            try
            {
                var rankings = await _rankingRepository.GetAllSoloRankingsAsync();

                return new SoloRankingResponse
                {
                    Success = true,
                    Message = "솔로 랭킹 조회가 성공적으로 완료되었습니다.",
                    Data = rankings
                };
            }
            catch (Exception ex)
            {
                return new SoloRankingResponse
                {
                    Success = false,
                    Message = $"솔로 랭킹 조회 중 오류가 발생했습니다: {ex.Message}"
                };
            }
        }

        public async Task<TeamRankingResponse> GetAllTeamRankingsAsync()
        {
            try
            {
                var rankings = await _rankingRepository.GetAllTeamRankingsAsync();

                return new TeamRankingResponse
                {
                    Success = true,
                    Message = "팀 랭킹 조회가 성공적으로 완료되었습니다.",
                    Data = rankings
                };
            }
            catch (Exception ex)
            {
                return new TeamRankingResponse
                {
                    Success = false,
                    Message = $"팀 랭킹 조회 중 오류가 발생했습니다: {ex.Message}"
                };
            }
        }
    }
}
