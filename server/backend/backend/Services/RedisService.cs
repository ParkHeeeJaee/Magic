using StackExchange.Redis;
using backend.Services.Interfaces;

namespace backend.Services
{
    public class RedisService : IRedisService
    {
        private readonly IDatabase _database;
        private readonly IConfiguration _configuration;
        private readonly int _refreshTokenExpirationDays;

        public RedisService(IConnectionMultiplexer redis, IConfiguration configuration)
        {
            _database = redis.GetDatabase();
            _configuration = configuration;
            _refreshTokenExpirationDays = int.Parse(_configuration["Jwt:RefreshTokenExpirationDays"] ?? "7");
        }

        public async Task<bool> SetRefreshTokenAsync(string userId, string refreshToken, TimeSpan expiration)
        {
            try
            {
                var key = $"refresh_token:{userId}";
                await _database.StringSetAsync(key, refreshToken, expiration);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<string?> GetRefreshTokenAsync(string userId)
        {
            try
            {
                var key = $"refresh_token:{userId}";
                var value = await _database.StringGetAsync(key);
                return value.HasValue ? value.ToString() : null;
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> RemoveRefreshTokenAsync(string userId)
        {
            try
            {
                var key = $"refresh_token:{userId}";
                return await _database.KeyDeleteAsync(key);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ExistsRefreshTokenAsync(string userId)
        {
            try
            {
                var key = $"refresh_token:{userId}";
                return await _database.KeyExistsAsync(key);
            }
            catch
            {
                return false;
            }
        }
    }
}