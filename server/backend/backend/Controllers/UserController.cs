using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using backend.Models.DTO.User;
using backend.Models.DTO.Auth;
using backend.Services.Interfaces;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UserController> _logger;

        public UserController(IUserService userService, ILogger<UserController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// 사용자 회원가입
        /// </summary>
        /// <param name="request">회원가입 요청 정보</param>
        /// <returns>회원가입 결과</returns>
        [HttpPost("register")]
        [ProducesResponseType(typeof(UserRegisterResponse), 200)]
        [ProducesResponseType(typeof(UserRegisterResponse), 400)]
        [ProducesResponseType(500)]
        public async Task<ActionResult<UserRegisterResponse>> Register([FromBody] UserRegisterRequest request)
        {
            try
            {
                // 모델 유효성 검사
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    return BadRequest(new UserRegisterResponse
                    {
                        Success = false,
                        Message = string.Join(", ", errors)
                    });
                }

                _logger.LogInformation("회원가입 요청: {Email}", request.Email);

                var result = await _userService.RegisterAsync(request);

                if (result.Success)
                {
                    _logger.LogInformation("회원가입 성공: {Email}", request.Email);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("회원가입 실패: {Email}, 이유: {Message}", request.Email, result.Message);
                    return BadRequest(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "회원가입 중 예외 발생: {Email}", request.Email);
                return StatusCode(500, new UserRegisterResponse
                {
                    Success = false,
                    Message = "서버 내부 오류가 발생했습니다."
                });
            }
        }

        /// <summary>
        /// 사용자 로그인
        /// </summary>
        /// <param name="request">로그인 요청 정보</param>
        /// <returns>로그인 결과 및 JWT 토큰</returns>
        [HttpPost("login")]
        [ProducesResponseType(typeof(UserLoginResponse), 200)]
        [ProducesResponseType(typeof(UserLoginResponse), 400)]
        [ProducesResponseType(500)]
        public async Task<ActionResult<UserLoginResponse>> Login([FromBody] UserLoginRequest request)
        {
            try
            {
                // 모델 유효성 검사
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    return BadRequest(new UserLoginResponse
                    {
                        Success = false,
                        Message = string.Join(", ", errors)
                    });
                }

                _logger.LogInformation("로그인 요청: {Email}", request.Email);

                var result = await _userService.LoginAsync(request);

                if (result.Success)
                {
                    _logger.LogInformation("로그인 성공: {Email}", request.Email);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("로그인 실패: {Email}, 이유: {Message}", request.Email, result.Message);
                    return BadRequest(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "로그인 중 예외 발생: {Email}", request.Email);
                return StatusCode(500, new UserLoginResponse
                {
                    Success = false,
                    Message = "서버 내부 오류가 발생했습니다."
                });
            }
        }

        /// <summary>
        /// JWT 토큰 갱신
        /// </summary>
        /// <param name="request">리프레시 토큰</param>
        /// <returns>새로운 액세스 토큰</returns>
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(TokenRefreshResponse), 200)]
        [ProducesResponseType(typeof(TokenRefreshResponse), 400)]
        [ProducesResponseType(500)]
        public async Task<ActionResult<TokenRefreshResponse>> RefreshToken([FromBody] TokenRefreshRequest request)
        {
            try
            {
                // 모델 유효성 검사
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    return BadRequest(new TokenRefreshResponse
                    {
                        Success = false,
                        Message = string.Join(", ", errors)
                    });
                }

                _logger.LogInformation("토큰 갱신 요청");

                var result = await _userService.RefreshTokenAsync(request);

                if (result.Success)
                {
                    _logger.LogInformation("토큰 갱신 성공");
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("토큰 갱신 실패: {Message}", result.Message);
                    return BadRequest(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "토큰 갱신 중 예외 발생");
                return StatusCode(500, new TokenRefreshResponse
                {
                    Success = false,
                    Message = "서버 내부 오류가 발생했습니다."
                });
            }
        }

        /// <summary>
        /// 사용자 로그아웃
        /// </summary>
        /// <returns>로그아웃 결과</returns>
        [Authorize]
        [HttpPost("logout")]
        [ProducesResponseType(200)]
        [ProducesResponseType(500)]
        public async Task<ActionResult> Logout()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { Success = false, Message = "유효하지 않은 토큰입니다." });
                }

                _logger.LogInformation("로그아웃 요청: {UserId}", userId);

                var result = await _userService.LogoutAsync(userId);

                if (result)
                {
                    _logger.LogInformation("로그아웃 성공: {UserId}", userId);
                    return Ok(new { Success = true, Message = "로그아웃이 성공적으로 완료되었습니다." });
                }
                else
                {
                    _logger.LogWarning("로그아웃 실패: {UserId}", userId);
                    return StatusCode(500, new { Success = false, Message = "로그아웃 중 오류가 발생했습니다." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "로그아웃 중 예외 발생: {UserId}", User?.FindFirstValue(ClaimTypes.NameIdentifier));
                return StatusCode(500, new { Success = false, Message = "서버 내부 오류가 발생했습니다." });
            }
        }

        /// <summary>
        /// 사용자 정보 업데이트 (자기 자신)
        /// </summary>
        /// <param name="request">업데이트할 사용자 정보</param>
        /// <returns>업데이트 결과</returns>
        [Authorize]
        [HttpPut]
        [ProducesResponseType(typeof(UserUpdateResponse), 200)]
        [ProducesResponseType(typeof(UserUpdateResponse), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<ActionResult<UserUpdateResponse>> UpdateMe([FromBody] UserUpdateRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new UserUpdateResponse
                    {
                        Success = false,
                        Message = "유효하지 않은 토큰입니다."
                    });
                }

                // 모델 유효성 검사
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    return BadRequest(new UserUpdateResponse
                    {
                        Success = false,
                        Message = string.Join(", ", errors)
                    });
                }

                _logger.LogInformation("사용자 정보 업데이트 요청: {UserId}", userId);

                var result = await _userService.UpdateUserAsync(userId, request);

                if (result.Success)
                {
                    _logger.LogInformation("사용자 정보 업데이트 성공: {UserId}", userId);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("사용자 정보 업데이트 실패: {UserId}, 이유: {Message}", userId, result.Message);
                    return BadRequest(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "사용자 정보 업데이트 중 예외 발생: {UserId}", User?.FindFirstValue(ClaimTypes.NameIdentifier));
                return StatusCode(500, new UserUpdateResponse
                {
                    Success = false,
                    Message = "서버 내부 오류가 발생했습니다."
                });
            }
        }

        /// <summary>
        /// 회원탈퇴 (자기 자신)
        /// </summary>
        /// <returns>탈퇴 결과</returns>
        [Authorize]
        [HttpDelete]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<ActionResult> DeleteMe()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { Success = false, Message = "유효하지 않은 토큰입니다." });
                }

                _logger.LogInformation("회원탈퇴 요청: {UserId}", userId);

                var ok = await _userService.DeleteAccountAsync(userId);
                if (!ok)
                {
                    _logger.LogWarning("회원탈퇴 실패: {UserId}", userId);
                    return StatusCode(500, new { Success = false, Message = "회원탈퇴 중 오류가 발생했습니다." });
                }

                _logger.LogInformation("회원탈퇴 성공: {UserId}", userId);
                return Ok(new { Success = true, Message = "회원탈퇴가 완료되었습니다." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "회원탈퇴 중 예외 발생: {UserId}", User?.FindFirstValue(ClaimTypes.NameIdentifier));
                return StatusCode(500, new { Success = false, Message = "서버 내부 오류가 발생했습니다." });
            }
        }

        /// <summary>
        /// 사용자 정보 조회 (자기 자신, 랭킹 정보 포함)
        /// </summary>
        /// <returns>사용자 정보 및 랭킹 정보</returns>
        [Authorize]
        [HttpGet]
        [ProducesResponseType(typeof(UserData), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<ActionResult<UserData>> GetMe()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { Success = false, Message = "유효하지 않은 토큰입니다." });
                }

                _logger.LogInformation("사용자 정보 조회 요청: {UserId}", userId);

                var userData = await _userService.GetUserWithRankingsAsync(userId);
                if (userData == null)
                {
                    _logger.LogWarning("사용자 정보 조회 실패: {UserId}", userId);
                    return NotFound(new { Success = false, Message = "사용자를 찾을 수 없습니다." });
                }

                _logger.LogInformation("사용자 정보 조회 성공: {UserId}", userId);
                return Ok(userData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "사용자 정보 조회 중 예외 발생: {UserId}", User?.FindFirstValue(ClaimTypes.NameIdentifier));
                return StatusCode(500, new { Success = false, Message = "서버 내부 오류가 발생했습니다." });
            }
        }

        /// <summary>
        /// 사용자 캐릭터 변경
        /// </summary>
        /// <param name="request">캐릭터 변경 요청 정보</param>
        /// <returns>캐릭터 변경 결과</returns>
        [Authorize]
        [HttpPost("character")]
        [ProducesResponseType(typeof(CharacterUpdateResponse), 200)]
        [ProducesResponseType(typeof(CharacterUpdateResponse), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(500)]
        public async Task<ActionResult<CharacterUpdateResponse>> UpdateCharacter([FromBody] CharacterUpdateRequest request)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new CharacterUpdateResponse
                    {
                        Success = false,
                        Message = "유효하지 않은 토큰입니다."
                    });
                }

                // 모델 유효성 검사
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    return BadRequest(new CharacterUpdateResponse
                    {
                        Success = false,
                        Message = string.Join(", ", errors)
                    });
                }

                _logger.LogInformation("캐릭터 변경 요청: {UserId}, Character: {Character}", userId, request.Character);

                var result = await _userService.UpdateCharacterAsync(userId, request);

                if (result.Success)
                {
                    _logger.LogInformation("캐릭터 변경 성공: {UserId}, Character: {Character}", userId, request.Character);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("캐릭터 변경 실패: {UserId}, 이유: {Message}", userId, result.Message);
                    return BadRequest(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "캐릭터 변경 중 예외 발생: {UserId}", User?.FindFirstValue(ClaimTypes.NameIdentifier));
                return StatusCode(500, new CharacterUpdateResponse
                {
                    Success = false,
                    Message = "서버 내부 오류가 발생했습니다."
                });
            }
        }
    }
}