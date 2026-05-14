using Microsoft.EntityFrameworkCore;
using backend.Infrastructure.Persistence;
using backend.Repository.Interfaces;
using backend.Models.DTO.Ranking;

namespace backend.Repository
{
    public class RankingRepository : IRankingRepository
    {
        private readonly ApplicationDbContext _context;

        public RankingRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<SoloRankingData>> GetAllSoloRankingsAsync()
        {
            // 모든 사용자와 솔로 랭킹 정보를 조회
            var rankings = await _context.Users
                .Join(_context.SoloRankings,
                    user => user.Id,
                    ranking => ranking.UserId,
                    (user, ranking) => new { user, ranking })
                .OrderByDescending(x => x.ranking.Score)
                .ThenBy(x => x.user.Nickname)
                .Select(x => new SoloRankingData
                {
                    UserId = x.user.Id,
                    Nickname = x.user.Nickname,
                    Score = x.ranking.Score,
                    Wins = x.ranking.Wins,
                    Losses = x.ranking.Losses,
                    Rank = 0 // 순위는 나중에 계산
                })
                .ToListAsync();

            // RANK() 함수와 같은 방식으로 순위 계산
            int currentRank = 1;
            int previousScore = -1;
            
            for (int i = 0; i < rankings.Count; i++)
            {
                if (previousScore != -1 && rankings[i].Score != previousScore)
                {
                    currentRank = i + 1;
                }
                
                rankings[i].Rank = currentRank;
                previousScore = rankings[i].Score;
            }

            return rankings;
        }

        public async Task<List<TeamRankingData>> GetAllTeamRankingsAsync()
        {
            // 모든 사용자와 팀 랭킹 정보를 조회
            var rankings = await _context.Users
                .Join(_context.TeamRankings,
                    user => user.Id,
                    ranking => ranking.UserId,
                    (user, ranking) => new { user, ranking })
                .OrderByDescending(x => x.ranking.Score)
                .ThenBy(x => x.user.Nickname)
                .Select(x => new TeamRankingData
                {
                    UserId = x.user.Id,
                    Nickname = x.user.Nickname,
                    Score = x.ranking.Score,
                    Wins = x.ranking.Wins,
                    Losses = x.ranking.Losses,
                    Rank = 0 // 순위는 나중에 계산
                })
                .ToListAsync();

            // RANK() 함수와 같은 방식으로 순위 계산
            int currentRank = 1;
            int previousScore = -1;
            
            for (int i = 0; i < rankings.Count; i++)
            {
                if (previousScore != -1 && rankings[i].Score != previousScore)
                {
                    currentRank = i + 1;
                }
                
                rankings[i].Rank = currentRank;
                previousScore = rankings[i].Score;
            }

            return rankings;
        }

        public async Task<SoloRanking?> GetSoloRankingByUserIdAsync(long userId)
        {
            return await _context.SoloRankings
                .FirstOrDefaultAsync(sr => sr.UserId == userId);
        }

        public async Task<TeamRanking?> GetTeamRankingByUserIdAsync(long userId)
        {
            return await _context.TeamRankings
                .FirstOrDefaultAsync(tr => tr.UserId == userId);
        }

        public async Task<SoloRanking> UpdateSoloRankingAsync(SoloRanking ranking)
        {
            ranking.UpdatedAt = DateTime.UtcNow;
            _context.SoloRankings.Update(ranking);
            await _context.SaveChangesAsync();
            return ranking;
        }

        public async Task<TeamRanking> UpdateTeamRankingAsync(TeamRanking ranking)
        {
            ranking.UpdatedAt = DateTime.UtcNow;
            _context.TeamRankings.Update(ranking);
            await _context.SaveChangesAsync();
            return ranking;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
