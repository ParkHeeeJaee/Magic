using backend.Models.DTO.User;
using backend.Models.DTO.Auth;

namespace backend.Services.Interfaces
{
    public interface IUserService
    {
        Task<UserRegisterResponse> RegisterAsync(UserRegisterRequest request);
        Task<UserLoginResponse> LoginAsync(UserLoginRequest request);
        Task<TokenRefreshResponse> RefreshTokenAsync(TokenRefreshRequest request);
        Task<bool> LogoutAsync(string userId);
        Task<bool> DeleteAccountAsync(string userId);
        Task<UserUpdateResponse> UpdateUserAsync(string userId, UserUpdateRequest request);
        Task<CharacterUpdateResponse> UpdateCharacterAsync(string userId, CharacterUpdateRequest request);
        Task<UserData?> GetUserWithRankingsAsync(string userId);
    }
}