using backend.Infrastructure.Persistence;
using backend.Models.DTO.Friend;

namespace backend.Repository.Interfaces
{
    public interface IFriendRepository
    {
        // 친구 요청 관련
        Task<FriendRequest?> GetFriendRequestByIdAsync(long requestId);
        Task<FriendRequest?> GetFriendRequestAsync(long fromUserId, long toUserId);
        Task<FriendRequest?> GetPendingFriendRequestAsync(long fromUserId, long toUserId);
        Task<FriendRequest?> GetPendingSentFriendRequestAsync(long fromUserId, long toUserId);
        Task<List<FriendRequestResponseDto>> GetReceivedFriendRequestsAsync(long userId);
        Task<List<FriendRequestResponseDto>> GetSentFriendRequestsAsync(long userId);
        Task<FriendRequest> CreateFriendRequestAsync(long fromUserId, long toUserId);
        Task UpdateFriendRequestStatusAsync(long requestId, string status);
        Task DeleteFriendRequestAsync(long requestId);
        Task DeleteAcceptedFriendRequestAsync(long fromUserId, long toUserId);
        Task<bool> HasPendingRequestAsync(long fromUserId, long toUserId);

        // 친구 관계 관련
        Task<List<FriendDto>> GetFriendsAsync(long userId);
        Task<Friend?> GetFriendshipAsync(long userId, long friendId);
        Task<Friend> CreateFriendshipAsync(long userId, long friendId);
        Task DeleteFriendshipAsync(long userId, long friendId);
        Task<bool> AreFriendsAsync(long userId, long friendId);
        Task<bool> IsFriendRequestExistsAsync(long fromUserId, long toUserId);
    }
}
