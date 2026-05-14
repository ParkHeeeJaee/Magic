using Microsoft.AspNetCore.Mvc;
using backend.Models.DTO.Photon;
using backend.Services.Interfaces;
using System.Security.Claims;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PhotonController : ControllerBase
    {
        private readonly IJwtService _jwtService;
        private readonly ILogger<PhotonController> _logger;

        public PhotonController(IJwtService jwtService, ILogger<PhotonController> logger)
        {
            _jwtService = jwtService;
            _logger = logger;
        }

        [HttpPost("auth")]
        public IActionResult Authenticate([FromBody] PhotonAuthRequest request)
        {
            try
            {
                // 파라미터 유효성 검사
                if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.UserId))
                {
                    _logger.LogWarning("Invalid parameters: Token or UserId is null or empty");
                    return Ok(PhotonAuthResponse.InvalidParameters());
                }

                // JWT 토큰 검증
                if (!_jwtService.ValidateToken(request.Token))
                {
                    _logger.LogWarning("Authentication failed: Invalid token for UserId {UserId}", request.UserId);
                    return Ok(PhotonAuthResponse.AuthenticationFailed());
                }

                // 토큰에서 사용자 정보 추출
                var principal = _jwtService.GetPrincipalFromExpiredToken(request.Token);
                if (principal == null)
                {
                    _logger.LogWarning("Authentication failed: Could not extract principal from token for UserId {UserId}", request.UserId);
                    return Ok(PhotonAuthResponse.AuthenticationFailed());
                }

                // 토큰의 사용자 ID와 요청의 사용자 ID 비교
                var tokenUserId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserId != request.UserId)
                {
                    _logger.LogWarning("Authentication failed: UserId mismatch. Token UserId: {TokenUserId}, Request UserId: {RequestUserId}", 
                        tokenUserId, request.UserId);
                    return Ok(PhotonAuthResponse.AuthenticationFailed());
                }

                _logger.LogInformation("Authentication successful for UserId {UserId}", request.UserId);
                return Ok(PhotonAuthResponse.Success(request.UserId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during authentication for UserId {UserId}", request.UserId);
                return Ok(PhotonAuthResponse.AuthenticationFailed());
            }
        }
    }
}
