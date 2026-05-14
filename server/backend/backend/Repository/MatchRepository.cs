using Microsoft.EntityFrameworkCore;
using backend.Infrastructure.Persistence;
using backend.Repository.Interfaces;

namespace backend.Repository
{
    public class MatchRepository : IMatchRepository
    {
        private readonly ApplicationDbContext _context;

        public MatchRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Match> CreateMatchAsync(Match match)
        {
            _context.Matches.Add(match);
            await _context.SaveChangesAsync();
            return match;
        }

        public async Task<List<Match>> GetUserMatchHistoryAsync(long userId)
        {
            return await _context.Matches
                .Include(m => m.User)
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();
        }



    }
}
