using backend.Infrastructure.Persistence;
using backend.Models.DTO.Match;
using backend.Repository.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services
{
    public class MatchService : IMatchService
    {
        private readonly IMatchRepository _matchRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRankingRepository _rankingRepository;

        public MatchService(IMatchRepository matchRepository, IUserRepository userRepository, IRankingRepository rankingRepository)
        {
            _matchRepository = matchRepository;
            _userRepository = userRepository;
            _rankingRepository = rankingRepository;
        }

        public async Task<MatchSaveResponse> SaveMatchResultAsync(MatchSaveRequest request, long userId)
        {
            try
            {
                // 사용자 존재 확인
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    return new MatchSaveResponse
                    {
                        Success = false,
                        Message = "사용자를 찾을 수 없습니다."
                    };
                }

                // Result 값 검증
                if (!Enum.TryParse<MatchResult>(request.Result, out var result))
                {
                    return new MatchSaveResponse
                    {
                        Success = false,
                        Message = "잘못된 대전 결과입니다. (WIN 또는 LOSE)"
                    };
                }

                // 새 매치 생성
                var match = new Match
                {
                    UserId = userId,
                    Result = result,
                    CreatedAt = DateTime.UtcNow
                };

                var savedMatch = await _matchRepository.CreateMatchAsync(match);

                // 랭킹 점수 업데이트
                var scoreChange = await UpdateRankingScoreAsync(userId, result);

                return new MatchSaveResponse
                {
                    Success = true,
                    Message = "게임 결과가 성공적으로 저장되었습니다.",
                    MatchId = savedMatch.Id,
                    ScoreChange = scoreChange
                };
            }
            catch (Exception ex)
            {
                return new MatchSaveResponse
                {
                    Success = false,
                    Message = $"게임 결과 저장 중 오류가 발생했습니다: {ex.Message}"
                };
            }
        }

        private async Task<int> UpdateRankingScoreAsync(long userId, MatchResult result)
        {
            try
            {
                var scoreChange = result == MatchResult.WIN ? 20 : -20;

                // Solo 랭킹 업데이트
                var soloRanking = await _rankingRepository.GetSoloRankingByUserIdAsync(userId);
                if (soloRanking != null)
                {
                    soloRanking.Score += scoreChange;
                    if (result == MatchResult.WIN)
                        soloRanking.Wins += 1;
                    else
                        soloRanking.Losses += 1;
                    
                    soloRanking.UpdatedAt = DateTime.UtcNow;
                    await _rankingRepository.UpdateSoloRankingAsync(soloRanking);
                }

                return scoreChange;
            }
            catch (Exception ex)
            {
                // 랭킹 업데이트 실패는 로그만 남기고 0 반환
                Console.WriteLine($"랭킹 점수 업데이트 실패: {ex.Message}");
                return 0;
            }
        }

        public async Task<MatchHistoryResponse> GetUserMatchHistoryAsync(long userId)
        {
            try
            {
                var matches = await _matchRepository.GetUserMatchHistoryAsync(userId);
                
                var matchHistoryItems = matches.Select(m => new MatchHistoryItem
                {
                    Id = m.Id,
                    UserId = m.UserId,
                    UserNickname = m.User?.Nickname ?? "Unknown",
                    Result = m.Result.ToString(),
                    CreatedAt = m.CreatedAt
                }).ToList();

                return new MatchHistoryResponse
                {
                    Success = true,
                    Message = "게임 기록을 성공적으로 조회했습니다.",
                    Matches = matchHistoryItems
                };
            }
            catch (Exception ex)
            {
                return new MatchHistoryResponse
                {
                    Success = false,
                    Message = $"게임 기록 조회 중 오류가 발생했습니다: {ex.Message}",
                    Matches = new List<MatchHistoryItem>()
                };
            }
        }


    }
}
