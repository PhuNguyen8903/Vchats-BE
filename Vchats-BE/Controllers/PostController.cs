using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Vchats_BE.IService;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PostController : ControllerBase
    {
        private readonly IPostService _postService;

        public PostController(IPostService postService)
        {
            _postService = postService;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                           ?? User.FindFirst("userId")?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
                throw new UnauthorizedAccessException("User ID not found in token");

            return int.Parse(userIdClaim);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreatePost([FromForm] CreatePostViewModel model)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _postService.CreatePost(userId, model);
                return Ok(new
                {
                    success = true,
                    message = "Tạo bài đăng thành công",
                    data = result
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { success = false, message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi server: " + ex.Message });
            }
        }


        [HttpGet("{userId}/{postId}")]
        public async Task<IActionResult> GetPost(int userId, string postId)
        {
            try
            {
                var post = await _postService.GetPostById(userId, postId);
                if (post == null)
                    return NotFound(new { success = false, message = "Bài đăng không tồn tại" });

                return Ok(new { success = true, data = post });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserPosts(int userId, [FromQuery] int limit = 20, [FromQuery] long? lastTimestamp = null)
        {
            try
            {
                var posts = await _postService.GetUserPosts(userId, limit, lastTimestamp);

                long? nextTimestamp = null;
                if (posts.Any())
                {
                    nextTimestamp = new DateTimeOffset(posts.Last().CreatedAt).ToUnixTimeSeconds();
                }

                return Ok(new
                {
                    success = true,
                    count = posts.Count,
                    data = posts,
                    nextTimestamp
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("feed")]
        public async Task<IActionResult> GetFeed([FromQuery] int limit = 20, [FromQuery] long? lastTimestamp = null)
        {
            try
            {
                var posts = await _postService.GetFeed(limit, lastTimestamp);

                long? nextTimestamp = null;
                if (posts.Any())
                {
                    nextTimestamp = new DateTimeOffset(posts.Last().CreatedAt).ToUnixTimeSeconds();
                }

                return Ok(new
                {
                    success = true,
                    count = posts.Count,
                    data = posts,
                    nextTimestamp
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetFeed Controller ERROR] {ex}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("my-posts")]
        [Authorize]
        public async Task<IActionResult> GetMyPosts([FromQuery] int limit = 20, [FromQuery] long? lastTimestamp = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                var posts = await _postService.GetUserPosts(userId, limit, lastTimestamp);

                long? nextTimestamp = null;
                if (posts.Any())
                {
                    nextTimestamp = new DateTimeOffset(posts.Last().CreatedAt).ToUnixTimeSeconds();
                }

                return Ok(new
                {
                    success = true,
                    count = posts.Count,
                    data = posts,
                    nextTimestamp
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpDelete("{userId}/{postId}")]
        [Authorize]
        public async Task<IActionResult> DeletePost(int userId, string postId)
        {
            try
            {
                var requestUserId = GetCurrentUserId();
                var result = await _postService.DeletePostAsync(userId, postId, requestUserId);

                if (!result)
                    return NotFound(new { success = false, message = "Bài đăng không tồn tại" });

                return Ok(new { success = true, message = "Xóa bài đăng thành công" });
            }
            catch (UnauthorizedAccessException)
            {
                return StatusCode(403, new { success = false, message = "Không có quyền xóa bài đăng này" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }


        [HttpPost("{userId}/{postId}/like")]
        [Authorize]
        public async Task<IActionResult> LikePost(int userId, string postId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var result = await _postService.LikePostAsync(currentUserId, postId, userId);

                if (!result)
                    return BadRequest(new { success = false, message = "Bạn đã thích bài đăng này rồi" });

                return Ok(new { success = true, message = "Đã thích bài đăng" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LikePost Controller ERROR] {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpDelete("{userId}/{postId}/like")]
        [Authorize]
        public async Task<IActionResult> UnlikePost(int userId, string postId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var result = await _postService.UnlikePostAsync(currentUserId, postId, userId);

                if (!result)
                    return BadRequest(new { success = false, message = "Bạn chưa thích bài đăng này" });

                return Ok(new { success = true, message = "Đã bỏ thích bài đăng" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UnlikePost Controller ERROR] {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("{postId}/like/check")]
        [Authorize]
        public async Task<IActionResult> CheckLikeStatus(string postId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var isLiked = await _postService.IsPostLikedByUserAsync(userId, postId);

                return Ok(new { success = true, isLiked });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CheckLikeStatus Controller ERROR] {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("{postId}/like/count")]
        public async Task<IActionResult> GetLikeCount(string postId)
        {
            try
            {
                var count = await _postService.GetPostLikeCountAsync(postId);

                return Ok(new { success = true, count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}