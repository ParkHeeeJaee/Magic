using Microsoft.AspNetCore.Mvc;
using backend.Models.DTO.Ranking;
using backend.Services.Interfaces;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RankController : ControllerBase
    {
        private readonly IRankingService _rankingService;
        private readonly ILogger<RankController> _logger;

        public RankController(IRankingService rankingService, ILogger<RankController> logger)
        {
            _rankingService = rankingService;
            _logger = logger;
        }

        /// <summary>
        /// 모든 사용자의 솔로 랭킹 조회
        /// </summary>
        /// <returns>솔로 랭킹 목록 (순위, 닉네임, 점수, 승, 패)</returns>
        [HttpGet("solo")]
        [ProducesResponseType(typeof(SoloRankingResponse), 200)]
        [ProducesResponseType(typeof(SoloRankingResponse), 500)]
        public async Task<ActionResult<SoloRankingResponse>> GetSoloRankings()
        {
            try
            {
                _logger.LogInformation("솔로 랭킹 조회 요청");

                var result = await _rankingService.GetAllSoloRankingsAsync();

                if (result.Success)
                {
                    _logger.LogInformation("솔로 랭킹 조회 성공: {Count}명", result.Data?.Count ?? 0);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("솔로 랭킹 조회 실패: {Message}", result.Message);
                    return StatusCode(500, result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "솔로 랭킹 조회 중 예외 발생");
                return StatusCode(500, new SoloRankingResponse
                {
                    Success = false,
                    Message = "서버 내부 오류가 발생했습니다."
                });
            }
        }

        /// <summary>
        /// 모든 사용자의 팀 랭킹 조회
        /// </summary>
        /// <returns>팀 랭킹 목록 (순위, 닉네임, 점수, 승, 패)</returns>
        [HttpGet("team")]
        [ProducesResponseType(typeof(TeamRankingResponse), 200)]
        [ProducesResponseType(typeof(TeamRankingResponse), 500)]
        public async Task<ActionResult<TeamRankingResponse>> GetTeamRankings()
        {
            try
            {
                _logger.LogInformation("팀 랭킹 조회 요청");

                var result = await _rankingService.GetAllTeamRankingsAsync();

                if (result.Success)
                {
                    _logger.LogInformation("팀 랭킹 조회 성공: {Count}명", result.Data?.Count ?? 0);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("팀 랭킹 조회 실패: {Message}", result.Message);
                    return StatusCode(500, result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "팀 랭킹 조회 중 예외 발생");
                return StatusCode(500, new TeamRankingResponse
                {
                    Success = false,
                    Message = "서버 내부 오류가 발생했습니다."
                });
            }
        }
    }
}
