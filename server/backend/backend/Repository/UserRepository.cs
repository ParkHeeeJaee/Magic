using Microsoft.EntityFrameworkCore;
using backend.Infrastructure.Persistence;
using backend.Repository.Interfaces;
using backend.Models.DTO.User;

namespace backend.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly ApplicationDbContext _context;

        public UserRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByIdAsync(long id)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<User?> GetByNicknameAsync(string nickname)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Nickname == nickname);
        }

        public async Task<User?> GetByUuidAsync(string uuid)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Uuid == uuid);
        }

        public async Task<List<User>> GetAllAsync()
        {
            return await _context.Users.ToListAsync();
        }

        public async Task<User> CreateAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task<bool> ExistsByEmailAsync(string email)
        {
            return await _context.Users
                .AnyAsync(u => u.Email == email);
        }

        public async Task<bool> ExistsByNicknameAsync(string nickname)
        {
            return await _context.Users
                .AnyAsync(u => u.Nickname == nickname);
        }

        public async Task<bool> DeleteByIdAsync(long id)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return false;
            }
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<User?> UpdateAsync(long id, User user)
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (existingUser == null)
            {
                return null;
            }

            // 업데이트할 필드들만 변경
            if (!string.IsNullOrEmpty(user.Email))
            {
                existingUser.Email = user.Email.ToLowerInvariant();
            }
            if (!string.IsNullOrEmpty(user.Nickname))
            {
                existingUser.Nickname = user.Nickname;
            }
            if (!string.IsNullOrEmpty(user.Password))
            {
                existingUser.Password = user.Password;
            }

            existingUser.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return existingUser;
        }

        public async Task<User?> UpdateAsync(User user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<UserData?> GetUserWithRankingsAsync(long id)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return null;
            }

            // 솔로 랭킹 정보 조회
            var soloRanking = await _context.SoloRankings
                .FirstOrDefaultAsync(sr => sr.UserId == id);

            // 팀 랭킹 정보 조회
            var teamRanking = await _context.TeamRankings
                .FirstOrDefaultAsync(tr => tr.UserId == id);

            // 솔로 순위 계산 (점수 기준 내림차순)
            var soloRank = await GetSoloRankAsync(id);

            // 팀 순위 계산 (점수 기준 내림차순)
            var teamRank = await GetTeamRankAsync(id);

            return new UserData
            {
                Id = user.Id,
                Email = user.Email,
                Nickname = user.Nickname,
                Uuid = user.Uuid,
                Character = user.Character,
                CreatedAt = user.CreatedAt,
                SoloScore = soloRanking?.Score ?? 1000,
                SoloWins = soloRanking?.Wins ?? 0,
                SoloLosses = soloRanking?.Losses ?? 0,
                SoloRank = soloRank,
                TeamScore = teamRanking?.Score ?? 1000,
                TeamWins = teamRanking?.Wins ?? 0,
                TeamLosses = teamRanking?.Losses ?? 0,
                TeamRank = teamRank
            };
        }

        private async Task<int> GetSoloRankAsync(long userId)
        {
            var sql = $@"
                SELECT user_rank FROM (
                    SELECT 
                        user_id,
                        RANK() OVER (ORDER BY COALESCE(score, 1000) DESC) as user_rank
                    FROM solo_rankings
                ) ranked_users
                WHERE user_id = {userId}";

            var result = await _context.Database
                .SqlQueryRaw<RankResult>(sql)
                .FirstOrDefaultAsync();

            return result?.user_rank ?? 1;
        }

        private async Task<int> GetTeamRankAsync(long userId)
        {
            var sql = $@"
                SELECT user_rank FROM (
                    SELECT 
                        user_id,
                        RANK() OVER (ORDER BY COALESCE(score, 1000) DESC) as user_rank
                    FROM team_rankings
                ) ranked_users
                WHERE user_id = {userId}";

            var result = await _context.Database
                .SqlQueryRaw<RankResult>(sql)
                .FirstOrDefaultAsync();

            return result?.user_rank ?? 1;
        }

        private class RankResult
        {
            public int user_rank { get; set; }
        }
    }
}