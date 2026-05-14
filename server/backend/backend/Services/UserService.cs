using System.Security.Cryptography;
using BCrypt.Net;
using backend.Infrastructure.Persistence;
using backend.Models.DTO.User;
using backend.Models.DTO.Auth;
using backend.Repository.Interfaces;
using backend.Services.Interfaces;

namespace backend.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IJwtService _jwtService;
        private readonly IRedisService _redisService;
        private readonly IConfiguration _configuration;

        public UserService(IUserRepository userRepository, IJwtService jwtService, IRedisService redisService, IConfiguration configuration)
        {
            _userRepository = userRepository;
            _jwtService = jwtService;
            _redisService = redisService;
            _configuration = configuration;
        }

        public async Task<UserRegisterResponse> RegisterAsync(UserRegisterRequest request)
        {
            try
            {
                // 이메일 중복 검사
                if (await _userRepository.ExistsByEmailAsync(request.Email))
                {
                    return new UserRegisterResponse
                    {
                        Success = false,
                        Message = "이미 사용 중인 이메일입니다."
                    };
                }

                // 닉네임 중복 검사
                if (await _userRepository.ExistsByNicknameAsync(request.Nickname))
                {
                    return new UserRegisterResponse
                    {
                        Success = false,
                        Message = "이미 사용 중인 닉네임입니다."
                    };
                }

                // UUID 생성
                string uuid = Guid.NewGuid().ToString();

                // 비밀번호 해싱
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);

                // 사용자 생성
                var newUser = new User
                {
                    Email = request.Email.ToLowerInvariant(),
                    Nickname = request.Nickname,
                    Password = hashedPassword,
                    Uuid = uuid,
                    Provider = AuthProvider.LOCAL,
                    Role = UserRole.USER,
                };

                // 데이터베이스에 저장
                var createdUser = await _userRepository.CreateAsync(newUser);

                return new UserRegisterResponse
                {
                    Success = true,
                    Message = "회원가입이 성공적으로 완료되었습니다.",
                    Data = new UserData
                    {
                        Id = createdUser.Id,
                        Email = createdUser.Email,
                        Nickname = createdUser.Nickname,
                        Uuid = createdUser.Uuid,
                        CreatedAt = createdUser.CreatedAt
                    }
                };
            }
            catch (Exception ex)
            {
                return new UserRegisterResponse
                {
                    Success = false,
                    Message = $"회원가입 중 오류가 발생했습니다: {ex.Message}"
                };
            }
        }

        public async Task<UserLoginResponse> LoginAsync(UserLoginRequest request)
        {
            try
            {
                // 사용자 조회
                var user = await _userRepository.GetByEmailAsync(request.Email.ToLowerInvariant());
                if (user == null)
                {
                    return new UserLoginResponse
                    {
                        Success = false,
                        Message = "이메일 또는 비밀번호가 올바르지 않습니다."
                    };
                }

                // 비밀번호 검증
                if (!BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
                {
                    return new UserLoginResponse
                    {
                        Success = false,
                        Message = "이메일 또는 비밀번호가 올바르지 않습니다."
                    };
                }

                // JWT 토큰 생성
                var accessToken = _jwtService.GenerateAccessToken(user);
                var refreshToken = _jwtService.GenerateRefreshToken();

                // 리프레시 토큰을 Redis에 저장
                var expirationDays = int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"] ?? "7");
                var expiration = TimeSpan.FromDays(expirationDays);
                await _redisService.SetRefreshTokenAsync(user.Id.ToString(), refreshToken, expiration);

                var accessTokenExpirationMinutes = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "15");

                // 사용자 랭킹 정보 포함하여 조회
                var userWithRankings = await _userRepository.GetUserWithRankingsAsync(user.Id);
                
                return new UserLoginResponse
                {
                    Success = true,
                    Message = "로그인이 성공적으로 완료되었습니다.",
                    Data = new LoginData
                    {
                        AccessToken = accessToken,
                        RefreshToken = refreshToken,
                        TokenType = "Bearer",
                        ExpiresIn = accessTokenExpirationMinutes * 60, // 초 단위로 변환
                        User = userWithRankings ?? new UserData
                        {
                            Id = user.Id,
                            Email = user.Email,
                            Nickname = user.Nickname,
                            Uuid = user.Uuid,
                            Character = user.Character,
                            CreatedAt = user.CreatedAt,
                            SoloScore = 1000,
                            SoloWins = 0,
                            SoloLosses = 0,
                            SoloRank = 1,
                            TeamScore = 1000,
                            TeamWins = 0,
                            TeamLosses = 0,
                            TeamRank = 1
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return new UserLoginResponse
                {
                    Success = false,
                    Message = $"로그인 중 오류가 발생했습니다: {ex.Message}"
                };
            }
        }

        public async Task<TokenRefreshResponse> RefreshTokenAsync(TokenRefreshRequest request)
        {
            try
            {
                // Redis에서 리프레시 토큰으로 사용자 ID 찾기
                // 실제 구현에서는 리프레시 토큰을 키로 사용하여 사용자 ID를 저장해야 합니다.
                // 현재는 간단히 모든 사용자를 순회하여 리프레시 토큰을 찾는 방식으로 구현
                // 이 부분은 실제 프로덕션에서는 더 효율적인 방법으로 구현해야 합니다.
                // 예: 리프레시 토큰을 키로 하여 사용자 ID를 저장하는 별도 테이블 또는 Redis 구조 사용
                // 임시로 모든 사용자에 대해 리프레시 토큰을 확인 (비효율적이지만 동작함)
                // SSAFY 사용자만들 대상으로 만들 거기 떄문에 일단 이대로 설계계
                var allUsers = await _userRepository.GetAllAsync();
                string? userId = null;
                
                foreach (var currentUser in allUsers)
                {
                    var storedRefreshToken = await _redisService.GetRefreshTokenAsync(currentUser.Id.ToString());
                    if (storedRefreshToken == request.RefreshToken)
                    {
                        userId = currentUser.Id.ToString();
                        break;
                    }
                }

                if (string.IsNullOrEmpty(userId))
                {
                    return new TokenRefreshResponse
                    {
                        Success = false,
                        Message = "유효하지 않은 리프레시 토큰입니다."
                    };
                }

                // 사용자 정보 조회
                var user = await _userRepository.GetByIdAsync(long.Parse(userId));
                if (user == null)
                {
                    return new TokenRefreshResponse
                    {
                        Success = false,
                        Message = "사용자를 찾을 수 없습니다."
                    };
                }

                // 새로운 액세스 토큰 생성
                var newAccessToken = _jwtService.GenerateAccessToken(user);
                var accessTokenExpirationMinutes = int.Parse(_configuration["Jwt:AccessTokenExpirationMinutes"] ?? "15");

                return new TokenRefreshResponse
                {
                    Success = true,
                    Message = "토큰이 성공적으로 갱신되었습니다.",
                    Data = new TokenData
                    {
                        AccessToken = newAccessToken,
                        TokenType = "Bearer",
                        ExpiresIn = accessTokenExpirationMinutes * 60
                    }
                };
            }
            catch (Exception ex)
            {
                return new TokenRefreshResponse
                {
                    Success = false,
                    Message = $"토큰 갱신 중 오류가 발생했습니다: {ex.Message}"
                };
            }
        }

        public async Task<bool> LogoutAsync(string userId)
        {
            try
            {
                // Redis에서 리프레시 토큰 제거
                return await _redisService.RemoveRefreshTokenAsync(userId);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteAccountAsync(string userId)
        {
            try
            {
                if (!long.TryParse(userId, out var id))
                {
                    return false;
                }

                // 1) 사용자 DB 삭제
                var deleted = await _userRepository.DeleteByIdAsync(id);
                if (!deleted)
                {
                    return false;
                }

                // 2) 관련 리프레시 토큰 제거
                await _redisService.RemoveRefreshTokenAsync(userId);

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<UserUpdateResponse> UpdateUserAsync(string userId, UserUpdateRequest request)
        {
            try
            {
                if (!long.TryParse(userId, out var id))
                {
                    return new UserUpdateResponse
                    {
                        Success = false,
                        Message = "유효하지 않은 사용자 ID입니다."
                    };
                }

                // 사용자 존재 확인
                var existingUser = await _userRepository.GetByIdAsync(id);
                if (existingUser == null)
                {
                    return new UserUpdateResponse
                    {
                        Success = false,
                        Message = "사용자를 찾을 수 없습니다."
                    };
                }

                // 현재 비밀번호 검증
                if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, existingUser.Password))
                {
                    return new UserUpdateResponse
                    {
                        Success = false,
                        Message = "현재 비밀번호가 올바르지 않습니다."
                    };
                }

                // 이메일 중복 검사 (다른 사용자가 사용 중인지 확인)
                if (!string.IsNullOrEmpty(request.Email) && request.Email != existingUser.Email)
                {
                    if (await _userRepository.ExistsByEmailAsync(request.Email))
                    {
                        return new UserUpdateResponse
                        {
                            Success = false,
                            Message = "이미 사용 중인 이메일입니다."
                        };
                    }
                }

                // 닉네임 중복 검사 (다른 사용자가 사용 중인지 확인)
                if (!string.IsNullOrEmpty(request.Nickname) && request.Nickname != existingUser.Nickname)
                {
                    if (await _userRepository.ExistsByNicknameAsync(request.Nickname))
                    {
                        return new UserUpdateResponse
                        {
                            Success = false,
                            Message = "이미 사용 중인 닉네임입니다."
                        };
                    }
                }

                // 업데이트할 사용자 객체 생성
                var updateUser = new User
                {
                    Email = request.Email ?? existingUser.Email,
                    Nickname = request.Nickname ?? existingUser.Nickname,
                    Password = !string.IsNullOrEmpty(request.Password) 
                        ? BCrypt.Net.BCrypt.HashPassword(request.Password) 
                        : existingUser.Password
                };

                // 사용자 정보 업데이트
                var updatedUser = await _userRepository.UpdateAsync(id, updateUser);
                if (updatedUser == null)
                {
                    return new UserUpdateResponse
                    {
                        Success = false,
                        Message = "사용자 정보 업데이트에 실패했습니다."
                    };
                }

                return new UserUpdateResponse
                {
                    Success = true,
                    Message = "사용자 정보가 성공적으로 업데이트되었습니다.",
                    Data = new UserData
                    {
                        Id = updatedUser.Id,
                        Email = updatedUser.Email,
                        Nickname = updatedUser.Nickname,
                        Uuid = updatedUser.Uuid,
                        CreatedAt = updatedUser.CreatedAt
                    }
                };
            }
            catch (Exception ex)
            {
                return new UserUpdateResponse
                {
                    Success = false,
                    Message = $"사용자 정보 업데이트 중 오류가 발생했습니다: {ex.Message}"
                };
            }
        }

        public async Task<CharacterUpdateResponse> UpdateCharacterAsync(string userId, CharacterUpdateRequest request)
        {
            try
            {
                if (!long.TryParse(userId, out var id))
                {
                    return new CharacterUpdateResponse
                    {
                        Success = false,
                        Message = "유효하지 않은 사용자 ID입니다."
                    };
                }

                // 사용자 조회
                var user = await _userRepository.GetByIdAsync(id);
                if (user == null)
                {
                    return new CharacterUpdateResponse
                    {
                        Success = false,
                        Message = "사용자를 찾을 수 없습니다."
                    };
                }

                // Character 업데이트
                user.Character = request.Character;
                await _userRepository.UpdateAsync(user);

                return new CharacterUpdateResponse
                {
                    Success = true,
                    Message = "캐릭터가 성공적으로 변경되었습니다.",
                    Data = new CharacterUpdateData
                    {
                        Character = user.Character.Value
                    }
                };
            }
            catch (Exception ex)
            {
                return new CharacterUpdateResponse
                {
                    Success = false,
                    Message = $"캐릭터 변경 중 오류가 발생했습니다: {ex.Message}"
                };
            }
        }

        public async Task<UserData?> GetUserWithRankingsAsync(string userId)
        {
            try
            {
                if (!long.TryParse(userId, out var id))
                {
                    return null;
                }

                return await _userRepository.GetUserWithRankingsAsync(id);
            }
            catch (Exception ex)
            {
                // 로깅은 필요에 따라 추가
                Console.WriteLine(ex.Message);
                return null;
            }
        }
    }
}