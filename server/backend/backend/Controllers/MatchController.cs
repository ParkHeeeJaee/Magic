using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using backend.Models.DTO.Match;
using backend.Services.Interfaces;
using System.Security.Claims;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MatchController : ControllerBase
    {
        private readonly IMatchService _matchService;

        public MatchController(IMatchService matchService)
        {
            _matchService = matchService;
        }

        [HttpPost("save")]
        public async Task<ActionResult<MatchSaveResponse>> SaveMatchResult([FromBody] MatchSaveRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new MatchSaveResponse
                {
                    Success = false,
                    Message = "잘못된 요청 데이터입니다."
                });
            }

            // JWT 토큰에서 사용자 ID 추출
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out long userId))
            {
                return Unauthorized(new MatchSaveResponse
                {
                    Success = false,
                    Message = "인증되지 않은 사용자입니다."
                });
            }

            var result = await _matchService.SaveMatchResultAsync(request, userId);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpGet("history")]
        public async Task<ActionResult<MatchHistoryResponse>> GetMyMatchHistory()
        {
            // JWT 토큰에서 사용자 ID 추출
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out long userId))
            {
                return Unauthorized(new MatchHistoryResponse
                {
                    Success = false,
                    Message = "인증되지 않은 사용자입니다."
                });
            }

            var result = await _matchService.GetUserMatchHistoryAsync(userId);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }


    }
}
