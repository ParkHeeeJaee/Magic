using backend.Infrastructure.Persistence;
using backend.Models.DTO.Friend;
using backend.Repository.Interfaces;
using backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace backend.Services
{
    public class FriendService : IFriendService
    {
        private readonly IFriendRepository _friendRepository;
        private readonly ApplicationDbContext _context;

        public FriendService(IFriendRepository friendRepository, ApplicationDbContext context)
        {
            _friendRepository = friendRepository;
            _context = context;
        }

        public async Task<FriendListResponseDto> GetFriendsAsync(long userId)
        {
            var friends = await _friendRepository.GetFriendsAsync(userId);
            
            return new FriendListResponseDto
            {
                Friends = friends,
                TotalCount = friends.Count
            };
        }

        public async Task<bool> RemoveFriendAsync(long userId, long friendId)
        {
            try
            {
                // 양방향 친구 관계 삭제
                await _friendRepository.DeleteFriendshipAsync(userId, friendId);
                await _friendRepository.DeleteFriendshipAsync(friendId, userId);
                
                // ACCEPTED 상태의 친구 요청도 삭제
                await _friendRepository.DeleteAcceptedFriendRequestAsync(userId, friendId);
                await _friendRepository.DeleteAcceptedFriendRequestAsync(friendId, userId);
                
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> SendFriendRequestAsync(long fromUserId, long toUserId)
        {
            try
            {
                // 자기 자신에게 요청하는지 확인
                if (fromUserId == toUserId)
                    return false;

                // 이미 친구인지 확인
                if (await _friendRepository.AreFriendsAsync(fromUserId, toUserId))
                    return false;

                // 이미 요청이 존재하는지 확인
                if (await _friendRepository.IsFriendRequestExistsAsync(fromUserId, toUserId))
                    return false;

                // 상대방이 나에게 보낸 요청이 있는지 확인
                if (await _friendRepository.IsFriendRequestExistsAsync(toUserId, fromUserId))
                    return false;

                // 사용자 존재 여부 확인
                var toUser = await _context.Users.FindAsync(toUserId);
                if (toUser == null)
                    return false;

                await _friendRepository.CreateFriendRequestAsync(fromUserId, toUserId);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<FriendRequestResponseDto>> GetReceivedFriendRequestsAsync(long userId)
        {
            return await _friendRepository.GetReceivedFriendRequestsAsync(userId);
        }

        public async Task<List<FriendRequestResponseDto>> GetSentFriendRequestsAsync(long userId)
        {
            return await _friendRepository.GetSentFriendRequestsAsync(userId);
        }

        public async Task<bool> ProcessFriendRequestAsync(long userId, long fromUserId, string action)
        {
            try
            {
                var friendRequest = await _friendRepository.GetPendingFriendRequestAsync(fromUserId, userId);
                
                if (friendRequest == null)
                    return false;

                if (action.ToUpper() == "ACCEPT")
                {
                    // 친구 요청 수락
                    await _friendRepository.UpdateFriendRequestStatusAsync(friendRequest.Id, "ACCEPTED");
                    
                    // 양방향 친구 관계 생성
                    await _friendRepository.CreateFriendshipAsync(friendRequest.FromUserId, friendRequest.ToUserId);
                    await _friendRepository.CreateFriendshipAsync(friendRequest.ToUserId, friendRequest.FromUserId);
                }
                else if (action.ToUpper() == "REJECT")
                {
                    // 친구 요청 거절 (요청 삭제)
                    await _friendRepository.DeleteFriendRequestAsync(friendRequest.Id);
                }
                else
                {
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> CancelFriendRequestAsync(long userId, long toUserId)
        {
            try
            {
                var friendRequest = await _friendRepository.GetPendingSentFriendRequestAsync(userId, toUserId);
                
                if (friendRequest == null)
                    return false;

                await _friendRepository.DeleteFriendRequestAsync(friendRequest.Id);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
