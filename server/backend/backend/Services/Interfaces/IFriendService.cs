using backend.Models.DTO.Friend;

namespace backend.Services.Interfaces
{
    public interface IFriendService
    {
        // 친구 목록 조회
        Task<FriendListResponseDto> GetFriendsAsync(long userId);

        // 친구 삭제
        Task<bool> RemoveFriendAsync(long userId, long friendId);

        // 친구 요청 보내기
        Task<bool> SendFriendRequestAsync(long fromUserId, long toUserId);

        // 받은 친구 요청 목록 조회
        Task<List<FriendRequestResponseDto>> GetReceivedFriendRequestsAsync(long userId);

        // 보낸 친구 요청 목록 조회
        Task<List<FriendRequestResponseDto>> GetSentFriendRequestsAsync(long userId);

        // 친구 요청 처리 (수락/거절)
        Task<bool> ProcessFriendRequestAsync(long userId, long fromUserId, string action);

        // 친구 요청 취소
        Task<bool> CancelFriendRequestAsync(long userId, long toUserId);
    }
}
