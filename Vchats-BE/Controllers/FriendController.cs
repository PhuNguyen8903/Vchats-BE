using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vchats_BE.IService;
using Vchats_BE.ViewModels;
using Vchats_BE.Models;
using Vchats_BE.Mapping;

namespace Vchats_BE.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FriendController : ControllerBase
    {
        private readonly IAddfriendRequest _friendService;
        private readonly WebDbContext _context;
        private readonly DefaultAvatar _defaultAvatar;

        public FriendController(IAddfriendRequest friendService, WebDbContext context, DefaultAvatar defaultAvatar)
        {
            _friendService = friendService;
            _context = context;
            _defaultAvatar = defaultAvatar;
        }

        private async Task<int?> GetCurrentUserIdAsync()
        {
            var cognitoSub = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(cognitoSub))
                return null;

            var user = await _context.Users
                .Where(u => u.CognitoSub == cognitoSub)
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            return user > 0 ? user : null;
        }

        [Authorize]
        [HttpPost("Send")]
        public async Task<IActionResult> SendRequest([FromQuery] int receiverId)
        {
            try
            {
                var senderId = await GetCurrentUserIdAsync();
                if (senderId == null)
                    return Unauthorized("User not authenticated");

                var result = await _friendService.SendRequest(senderId.Value, receiverId);

                return Ok(new
                {
                    message = "Gửi lời mời kết bạn thành công",
                    data = new
                    {
                        result.Id,
                        result.Status,
                        result.CreatedAt
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPut("Handle")]
        public async Task<IActionResult> HandleRequest([FromQuery] int requestId, string status)
        {
            try
            {
                var userId = await GetCurrentUserIdAsync();
                if (userId == null)
                    return Unauthorized("User not authenticated");

                if (status != "Accepted" && status != "Reject")
                    return BadRequest(new { message = "Trạng thái không hợp lệ." });

                var request = await _context.FriendRequests.FindAsync(requestId);
                if (request == null)
                    return NotFound(new { message = "Không tìm thấy yêu cầu kết bạn." });

                request.Status = status;
                await _context.SaveChangesAsync();

                var success = await _friendService.HandleRequest(requestId);

                if (!success)
                    return NotFound(new { message = "Không tìm thấy yêu cầu kết bạn." });

                return Ok(new
                {
                    message = status == "Accepted"
                        ? "Đã chấp nhận lời mời kết bạn."
                        : "Đã từ chối lời mời kết bạn."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpGet("Stranger")]
        public async Task<IActionResult> GetStrangers()
        {
            try
            {
                var userId = await GetCurrentUserIdAsync();
                if (userId == null)
                    return Unauthorized("User not authenticated");

                var users = await _friendService.GetStrangersAsync(userId.Value);

                var vm = users.Select(u => new FriendViewModel.FriendUser
                {
                    Id = u.Id,
                    UserName = u.UserName,
                    Avatar = _defaultAvatar.ConvertBytesToDataUrl(u.Avatar)
                });

                return Ok(vm);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpGet("Pending")]
        public async Task<IActionResult> GetPendingRequests()
        {
            try
            {
                var userId = await GetCurrentUserIdAsync();
                if (userId == null)
                    return Unauthorized("User not authenticated");

                var requests = await _friendService.GetPendingRequestsAsync(userId.Value);

                var vm = requests.Select(fr => new FriendViewModel.FriendRequest
                {
                    Id = fr.Id,
                    Status = fr.Status,
                    CreatedAt = fr.CreatedAt,
                    Sender = new FriendViewModel.FriendUser
                    {
                        Id = fr.Sender.Id,
                        UserName = fr.Sender.UserName,
                        Avatar = _defaultAvatar.ConvertBytesToDataUrl(fr.Sender.Avatar)
                    },
                    Receiver = new FriendViewModel.FriendUser
                    {
                        Id = fr.Receiver.Id,
                        UserName = fr.Receiver.UserName,
                        Avatar = _defaultAvatar.ConvertBytesToDataUrl(fr.Receiver.Avatar)
                    }
                });

                return Ok(vm);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpGet("Request")]
        public async Task<IActionResult> GetRequests()
        {
            try
            {
                var userId = await GetCurrentUserIdAsync();
                if (userId == null)
                    return Unauthorized("User not authenticated");

                var requests = await _friendService.GetRequestsAsync(userId.Value);

                var vm = requests.Select(fr => new FriendViewModel.FriendRequest
                {
                    Id = fr.Id,
                    Status = fr.Status,
                    CreatedAt = fr.CreatedAt,
                    Sender = new FriendViewModel.FriendUser
                    {
                        Id = fr.Sender.Id,
                        UserName = fr.Sender.UserName,
                        Avatar = _defaultAvatar.ConvertBytesToDataUrl(fr.Sender.Avatar)
                    },
                    Receiver = new FriendViewModel.FriendUser
                    {
                        Id = fr.Receiver.Id,
                        UserName = fr.Receiver.UserName,
                        Avatar = _defaultAvatar.ConvertBytesToDataUrl(fr.Receiver.Avatar)
                    }
                });

                return Ok(vm);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpDelete("Cancel/{requestId}")]
        public async Task<IActionResult> CancelRequest(int requestId)
        {
            try
            {
                var userId = await GetCurrentUserIdAsync();
                if (userId == null)
                    return Unauthorized("User not authenticated");

                var request = await _context.FriendRequests.FindAsync(requestId);
                if (request == null)
                    return NotFound(new { message = "Không tìm thấy yêu cầu." });

                // Kiểm tra xem user hiện tại có phải là người gửi không
                if (request.SenderId != userId.Value)
                    return Forbid("Bạn không có quyền hủy yêu cầu này.");

                _context.FriendRequests.Remove(request);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Đã hủy lời mời kết bạn." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpGet("List")]
        public async Task<IActionResult> GetListFriend()
        {
            try
            {
                var userId = await GetCurrentUserIdAsync();
                if (userId == null)
                    return Unauthorized("User not authenticated");

                var friends = await _friendService.GetFriendsAsync(userId.Value);

                var vm = friends.Select(f => new FriendViewModel.FriendUser
                {
                    Id = f.Id,
                    UserName = f.UserName,
                    Avatar = _defaultAvatar.ConvertBytesToDataUrl(f.Avatar)
                });

                return Ok(vm);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpDelete("Remove/{friendId}")]
        public async Task<IActionResult> RemoveFriend(int friendId)
        {
            try
            {
                var userId = await GetCurrentUserIdAsync();
                if (userId == null)
                    return Unauthorized("User not authenticated");

                var success = await _friendService.RemoveFriendAsync(userId.Value, friendId);

                if (!success)
                    return NotFound(new { message = "Không tìm thấy bạn bè này." });

                return Ok(new { message = "Đã gỡ kết bạn thành công." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}