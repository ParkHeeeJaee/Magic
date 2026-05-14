using backend.Infrastructure.Persistence;
using backend.Models.DTO.Friend;
using backend.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backend.Repository
{
    public class FriendRepository : IFriendRepository
    {
        private readonly ApplicationDbContext _context;

        public FriendRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        // 친구 요청 관련 메서드들
        public async Task<FriendRequest?> GetFriendRequestByIdAsync(long requestId)
        {
            return await _context.FriendRequests
                .Include(fr => fr.FromUser)
                .Include(fr => fr.ToUser)
                .FirstOrDefaultAsync(fr => fr.Id == requestId);
        }

        public async Task<FriendRequest?> GetFriendRequestAsync(long fromUserId, long toUserId)
        {
            return await _context.FriendRequests
                .FirstOrDefaultAsync(fr => fr.FromUserId == fromUserId && fr.ToUserId == toUserId);
        }

        public async Task<FriendRequest?> GetPendingFriendRequestAsync(long fromUserId, long toUserId)
        {
            return await _context.FriendRequests
                .FirstOrDefaultAsync(fr => fr.FromUserId == fromUserId && fr.ToUserId == toUserId && fr.Status == "PENDING");
        }

        public async Task<FriendRequest?> GetPendingSentFriendRequestAsync(long fromUserId, long toUserId)
        {
            return await _context.FriendRequests
                .FirstOrDefaultAsync(fr => fr.FromUserId == fromUserId && fr.ToUserId == toUserId && fr.Status == "PENDING");
        }

        public async Task<List<FriendRequestResponseDto>> GetReceivedFriendRequestsAsync(long userId)
        {
            return await _context.FriendRequests
                .Where(fr => fr.ToUserId == userId && fr.Status == "PENDING")
                .Include(fr => fr.FromUser)
                .Select(fr => new FriendRequestResponseDto
                {
                    Id = fr.Id,
                    FromUserId = fr.FromUserId,
                    FromUserNickname = fr.FromUser!.Nickname,
                    ToUserId = fr.ToUserId,
                    Status = fr.Status,
                    CreatedAt = fr.CreatedAt
                })
                .OrderByDescending(fr => fr.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<FriendRequestResponseDto>> GetSentFriendRequestsAsync(long userId)
        {
            return await _context.FriendRequests
                .Where(fr => fr.FromUserId == userId && fr.Status == "PENDING")
                .Include(fr => fr.ToUser)
                .Select(fr => new FriendRequestResponseDto
                {
                    Id = fr.Id,
                    FromUserId = fr.FromUserId,
                    ToUserId = fr.ToUserId,
                    Status = fr.Status,
                    CreatedAt = fr.CreatedAt
                })
                .OrderByDescending(fr => fr.CreatedAt)
                .ToListAsync();
        }

        public async Task<FriendRequest> CreateFriendRequestAsync(long fromUserId, long toUserId)
        {
            var friendRequest = new FriendRequest
            {
                FromUserId = fromUserId,
                ToUserId = toUserId,
                Status = "PENDING",
                CreatedAt = DateTime.UtcNow
            };

            _context.FriendRequests.Add(friendRequest);
            await _context.SaveChangesAsync();
            return friendRequest;
        }

        public async Task UpdateFriendRequestStatusAsync(long requestId, string status)
        {
            var friendRequest = await _context.FriendRequests.FindAsync(requestId);
            if (friendRequest != null)
            {
                friendRequest.Status = status;
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteFriendRequestAsync(long requestId)
        {
            var friendRequest = await _context.FriendRequests.FindAsync(requestId);
            if (friendRequest != null)
            {
                _context.FriendRequests.Remove(friendRequest);
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteAcceptedFriendRequestAsync(long fromUserId, long toUserId)
        {
            var friendRequest = await _context.FriendRequests
                .FirstOrDefaultAsync(fr => fr.FromUserId == fromUserId && fr.ToUserId == toUserId && fr.Status == "ACCEPTED");
            
            if (friendRequest != null)
            {
                _context.FriendRequests.Remove(friendRequest);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> HasPendingRequestAsync(long fromUserId, long toUserId)
        {
            return await _context.FriendRequests
                .AnyAsync(fr => fr.FromUserId == fromUserId && fr.ToUserId == toUserId && fr.Status == "PENDING");
        }

        // 친구 관계 관련 메서드들
        public async Task<List<FriendDto>> GetFriendsAsync(long userId)
        {
            return await _context.Friends
                .Where(f => f.UserId == userId)
                .Include(f => f.FriendUser)
                .Select(f => new FriendDto
                {
                    UserId = f.UserId,
                    FriendId = f.FriendId,
                    FriendNickname = f.FriendUser!.Nickname,
                    CreatedAt = f.CreatedAt
                })
                .OrderBy(f => f.FriendNickname)
                .ToListAsync();
        }

        public async Task<Friend?> GetFriendshipAsync(long userId, long friendId)
        {
            return await _context.Friends
                .FirstOrDefaultAsync(f => f.UserId == userId && f.FriendId == friendId);
        }

        public async Task<Friend> CreateFriendshipAsync(long userId, long friendId)
        {
            var friendship = new Friend
            {
                UserId = userId,
                FriendId = friendId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Friends.Add(friendship);
            await _context.SaveChangesAsync();
            return friendship;
        }

        public async Task DeleteFriendshipAsync(long userId, long friendId)
        {
            var friendship = await _context.Friends
                .FirstOrDefaultAsync(f => f.UserId == userId && f.FriendId == friendId);
            
            if (friendship != null)
            {
                _context.Friends.Remove(friendship);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> AreFriendsAsync(long userId, long friendId)
        {
            return await _context.Friends
                .AnyAsync(f => f.UserId == userId && f.FriendId == friendId);
        }

        public async Task<bool> IsFriendRequestExistsAsync(long fromUserId, long toUserId)
        {
            return await _context.FriendRequests
                .AnyAsync(fr => fr.FromUserId == fromUserId && fr.ToUserId == toUserId);
        }
    }
}
