namespace backend.Services.Interfaces
{
    public interface IRedisService
    {
        Task<bool> SetRefreshTokenAsync(string userId, string refreshToken, TimeSpan expiration);
        Task<string?> GetRefreshTokenAsync(string userId);
        Task<bool> RemoveRefreshTokenAsync(string userId);
        Task<bool> ExistsRefreshTokenAsync(string userId);
    }
}
