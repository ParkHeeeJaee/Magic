using backend.Models.DTO.Friend;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FriendController : ControllerBase
    {
        private readonly IFriendService _friendService;

        public FriendController(IFriendService friendService)
        {
            _friendService = friendService;
        }

        /// <summary>
        /// 친구 목록 조회
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<FriendListResponseDto>> GetFriends()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized();

            var result = await _friendService.GetFriendsAsync(userId.Value);
            return Ok(result);
        }

        /// <summary>
        /// 친구 삭제
        /// </summary>
        [HttpDelete("{friendId}")]
        public async Task<ActionResult> RemoveFriend(long friendId)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized();

            var success = await _friendService.RemoveFriendAsync(userId.Value, friendId);
            if (!success)
                return BadRequest("친구 삭제에 실패했습니다.");

            return Ok(new { message = "친구가 삭제되었습니다." });
        }

        /// <summary>
        /// 친구 요청 보내기
        /// </summary>
        [HttpPost("request")]
        public async Task<ActionResult> SendFriendRequest([FromBody] SendFriendRequestDto request)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized();

            var success = await _friendService.SendFriendRequestAsync(userId.Value, request.ToUserId);
            if (!success)
                return BadRequest("친구 요청을 보낼 수 없습니다. 이미 친구이거나 요청이 존재할 수 있습니다.");

            return Ok(new { message = "친구 요청이 전송되었습니다." });
        }

        /// <summary>
        /// 받은 친구 요청 목록 조회
        /// </summary>
        [HttpGet("request/received")]
        public async Task<ActionResult<List<FriendRequestResponseDto>>> GetReceivedFriendRequests()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized();

            var requests = await _friendService.GetReceivedFriendRequestsAsync(userId.Value);
            return Ok(requests);
        }

        /// <summary>
        /// 보낸 친구 요청 목록 조회
        /// </summary>
        [HttpGet("request/sent")]
        public async Task<ActionResult<List<FriendRequestResponseDto>>> GetSentFriendRequests()
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized();

            var requests = await _friendService.GetSentFriendRequestsAsync(userId.Value);
            return Ok(requests);
        }

        /// <summary>
        /// 친구 요청 처리 (수락/거절)
        /// </summary>
        [HttpPost("request/process")]
        public async Task<ActionResult> ProcessFriendRequest([FromBody] ProcessFriendRequestDto request)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized();

            var success = await _friendService.ProcessFriendRequestAsync(userId.Value, request.FromUserId, request.Action);
            if (!success)
                return BadRequest("친구 요청 처리에 실패했습니다.");

            var message = request.Action.ToUpper() == "ACCEPT" ? "친구 요청을 수락했습니다." : "친구 요청을 거절했습니다.";
            return Ok(new { message });
        }

        /// <summary>
        /// 친구 요청 취소
        /// </summary>
        [HttpDelete("request/{toUserId}")]
        public async Task<ActionResult> CancelFriendRequest(long toUserId)
        {
            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized();

            var success = await _friendService.CancelFriendRequestAsync(userId.Value, toUserId);
            if (!success)
                return BadRequest("친구 요청 취소에 실패했습니다.");

            return Ok(new { message = "친구 요청이 취소되었습니다." });
        }

        private long? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (long.TryParse(userIdClaim, out long userId))
                return userId;
            return null;
        }
    }
}
