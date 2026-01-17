using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Vchats_BE.IService;

namespace Vchats_BE.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IMessageService _messageService;
        private readonly IConversationService _conversationService;
        private readonly IWebHostEnvironment _env;

        public ChatController(
            IMessageService messageService,
            IConversationService conversationService,
            IWebHostEnvironment env)
        {
            _messageService = messageService;
            _conversationService = conversationService;
            _env = env;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                           ?? User.Identity?.Name;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                throw new UnauthorizedAccessException("Invalid user ID in token");
            }

            return userId;
        }

        // Get list conversation
        [Authorize]
        [HttpGet("getconservation")]
        public async Task<IActionResult> GetUserConversations()
        {
            try
            {
                int userId = GetUserId();
                var result = await _conversationService.GetUserConversationsAsync(userId);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetConversations Error]: {ex.Message}");
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // Create conversation
        [Authorize]
        [HttpPost("createchat")]
        public async Task<IActionResult> CreateConversation(int partnerId)
        {
            try
            {
                int userId = GetUserId();
                var conv = await _conversationService.CreateConversationAsync(userId, partnerId);
                return Ok(conv);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // Load lich su tin nhan
        [Authorize]
        [HttpGet("getmessages/{conversationId}")]
        public async Task<IActionResult> GetMessages(int conversationId, int page = 1, int pageSize = 20)
        {
            try
            {
                int userId = GetUserId();
                var msgs = await _messageService.GetMessagesAsync(conversationId, userId, page, pageSize);
                return Ok(msgs);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Danh dau da xem
        [Authorize]
        [HttpPut("messages/read")]
        public async Task<IActionResult> MarkAsRead(int conversationId)
        {
            try
            {
                int userId = GetUserId();
                await _messageService.MarkAsReadAsync(conversationId, userId);
                return Ok(new { message = "Messages marked as read" });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Delete chat
        [Authorize]
        [HttpDelete("deleteconversation/{conversationId}")]
        public async Task<IActionResult> DeleteConversation(int conversationId)
        {
            try
            {
                int userId = GetUserId();
                await _conversationService.DeleteConversationAsync(conversationId, userId);
                return Ok(new { message = "Conversation deleted successfully" });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}