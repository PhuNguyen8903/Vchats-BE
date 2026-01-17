using AutoMapper;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.EntityFrameworkCore;
using Vchats_BE.IService;
using Vchats_BE.Mapping;
using Vchats_BE.Models;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Service
{
    public class PostService : IPostService
    {
        private readonly IAmazonS3 _s3Client;
        private readonly IDynamoDBContext _dynamoDBContext;
        private readonly WebDbContext _dbContext;
        private readonly IConfiguration _configuration;
        private readonly DefaultAvatar _defaultAvatar;
        private readonly IMapper _mapper;
        private readonly string _bucketName;

        public PostService(
            IAmazonS3 s3Client,
            IDynamoDBContext dynamoDBContext,
            WebDbContext dbContext,
            IConfiguration configuration,
            DefaultAvatar defaultAvatar,
            IMapper mapper)
        {
            _s3Client = s3Client;
            _dynamoDBContext = dynamoDBContext;
            _dbContext = dbContext;
            _configuration = configuration;
            _defaultAvatar = defaultAvatar;
            _mapper = mapper;
            _bucketName = configuration["AWS:S3:BucketName"]; // ✅ FIXED
        }

        private async Task<PostViewModel> MapToViewModelAsync(Posts post)
        {
            var viewModel = _mapper.Map<PostViewModel>(post);

            var user = await _dbContext.Users
                .Where(u => u.Id == post.UserId)
                .Select(u => new { u.UserName, u.Avatar })
                .FirstOrDefaultAsync();

            viewModel.UserName = user?.UserName ?? "Unknown User";
            viewModel.UserAvatar = user?.Avatar != null
                ? _defaultAvatar.ConvertBytesToDataUrl(user.Avatar)
                : _defaultAvatar.GetDefaultAvatarBase64();

            return viewModel;
        }

        private async Task<List<PostViewModel>> MapToViewModelsAsync(List<Posts> posts)
        {
            if (posts == null || !posts.Any())
                return new List<PostViewModel>();

            var viewModels = _mapper.Map<List<PostViewModel>>(posts);

            var userIds = posts.Select(p => p.UserId).Distinct().ToList();

            var users = await _dbContext.Users
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, u.UserName, u.Avatar })
                .ToListAsync();

            var userDict = users.ToDictionary(
                u => u.Id,
                u => new
                {
                    u.UserName,
                    Avatar = _defaultAvatar.ConvertBytesToDataUrl(u.Avatar)
                }
            );

            foreach (var viewModel in viewModels)
            {
                if (userDict.TryGetValue(viewModel.UserId, out var user))
                {
                    viewModel.UserName = user.UserName;
                    viewModel.UserAvatar = user.Avatar;
                }
                else
                {
                    viewModel.UserName = "Unknown User";
                    viewModel.UserAvatar = _defaultAvatar.GetDefaultAvatarBase64();
                }
            }

            return viewModels;
        }

        public async Task<PostViewModel> CreatePost(int userId, CreatePostViewModel model)
        {
            Console.WriteLine($"[CreatePost] Starting for userId={userId}");

            if (string.IsNullOrWhiteSpace(model.Content) && (model.Images == null || !model.Images.Any()))
                throw new ArgumentException("Bài đăng phải có nội dung hoặc hình ảnh");

            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
                throw new KeyNotFoundException($"User với ID {userId} không tồn tại");

            if (model.Images != null && model.Images.Any())
            {
                if (model.Images.Count > 10)
                    throw new ArgumentException("Chỉ được upload tối đa 10 hình");

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".mp4", ".mov" };

                foreach (var image in model.Images)
                {
                    var extension = Path.GetExtension(image.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(extension))
                        throw new ArgumentException($"File type {extension} không được hỗ trợ");
                    if (image.Length>10*1024*1024)
                        throw new ArgumentException($"File {image.FileName} phải nhỏ hơn 10MB");
                }
            }

            var post = new Posts
            {
                UserId = userId,
                Content = model.Content?.Trim()
            };

            try
            {
                if (model.Images != null && model.Images.Any())
                {
                    var mediaUrls = new List<string>();

                    foreach (var image in model.Images)
                    {
                        var imageKey = $"posts/{post.PostId}/{Guid.NewGuid()}{Path.GetExtension(image.FileName).ToLowerInvariant()}";

                        Console.WriteLine($"[CreatePost] Uploading to S3: {imageKey}");

                        using var stream = image.OpenReadStream();
                        var uploadRequest = new PutObjectRequest
                        {
                            BucketName = _bucketName,
                            Key = imageKey,
                            InputStream = stream,
                            ContentType = image.ContentType,
                            Metadata =
                            {
                                ["original-filename"] = image.FileName,
                                ["uploaded-by"] = userId.ToString(),
                                ["upload-date"] = DateTime.UtcNow.ToString("O")
                            }
                        };

                        await _s3Client.PutObjectAsync(uploadRequest);

                        var imageUrl = $"https://{_bucketName}.s3.ap-southeast-1.amazonaws.com/{imageKey}";
                        mediaUrls.Add(imageUrl);
                        Console.WriteLine($"[CreatePost] Uploaded: {imageUrl}");
                    }

                    post.MediaUrl = string.Join(",", mediaUrls);
                }

                Console.WriteLine($"[CreatePost] Saving to DynamoDB: PostId={post.PostId}");
                await _dynamoDBContext.SaveAsync(post);
                Console.WriteLine($"[CreatePost] Saved successfully");

                return await MapToViewModelAsync(post);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CreatePost ERROR] {ex.Message}");

                if (!string.IsNullOrEmpty(post.MediaUrl))
                {
                    await CleanupS3Media(post.MediaUrl);
                }

                throw new Exception($"Lỗi khi tạo bài đăng: {ex.Message}", ex);
            }
        }

        public async Task<PostViewModel> GetPostById(int userId, string postId)
        {
            var post = await _dynamoDBContext.LoadAsync<Posts>(userId, postId);
            if (post == null) return null;

            return await MapToViewModelAsync(post);
        }

        public async Task<List<PostViewModel>> GetUserPosts(int userId, int limit = 20, long? lastTimestamp = null)
        {
            try
            {
                Console.WriteLine($"[GetUserPosts] userId={userId}, limit={limit}");
                var search = _dynamoDBContext.QueryAsync<Posts>(userId);
                var allPosts = await search.GetRemainingAsync();

                Console.WriteLine($"[GetUserPosts] Found {allPosts?.Count ?? 0} posts");

                if (allPosts == null || !allPosts.Any())
                {
                    return new List<PostViewModel>();
                }

                var filteredPosts = lastTimestamp.HasValue
                    ? allPosts.Where(p => p.CreatedAt < lastTimestamp.Value).ToList()
                    : allPosts;

                var posts = filteredPosts
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(limit)
                    .ToList();

                return await MapToViewModelsAsync(posts);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetUserPosts ERROR] {ex.Message}");
                Console.WriteLine($"[GetUserPosts STACK] {ex.StackTrace}");
                throw;
            }
        }

        public async Task<List<PostViewModel>> GetFeed(int limit = 20, long? lastTimestamp = null)
        {
            try
            {
                Console.WriteLine($"[GetFeed] limit={limit}, lastTimestamp={lastTimestamp}");
                var conditions = new List<ScanCondition>
                {
                    new ScanCondition("FeedPartition", ScanOperator.Equal, "FEED")
                };

                if (lastTimestamp.HasValue)
                {
                    conditions.Add(new ScanCondition("CreatedAt", ScanOperator.LessThan, lastTimestamp.Value));
                }

                var search = _dynamoDBContext.ScanAsync<Posts>(conditions);
                var allPosts = await search.GetRemainingAsync();

                Console.WriteLine($"[GetFeed] Scanned {allPosts?.Count ?? 0} posts");

                if (allPosts == null || !allPosts.Any())
                {
                    return new List<PostViewModel>();
                }

                var posts = allPosts
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(limit)
                    .ToList();

                return await MapToViewModelsAsync(posts);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetFeed ERROR] {ex.Message}");
                Console.WriteLine($"[GetFeed STACK] {ex.StackTrace}");
                throw;
            }
        }

        public async Task<bool> DeletePostAsync(int userId, string postId, int requestUserId)
        {
            var post = await _dynamoDBContext.LoadAsync<Posts>(userId, postId);
            if (post == null) return false;

            if (post.UserId != requestUserId)
                throw new UnauthorizedAccessException("Không có quyền xóa bài đăng này");

            try
            {
                if (!string.IsNullOrEmpty(post.MediaUrl))
                {
                    await CleanupS3Media(post.MediaUrl);
                }

                await _dynamoDBContext.DeleteAsync<Posts>(userId, postId);

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"Lỗi khi xóa bài đăng: {ex.Message}", ex);
            }
        }

        private async Task CleanupS3Media(string mediaUrl)
        {
            if (string.IsNullOrEmpty(mediaUrl)) return;

            var urls = mediaUrl.Split(',', StringSplitOptions.RemoveEmptyEntries);

            foreach (var url in urls)
            {
                try
                {
                    var uri = new Uri(url);
                    var key = uri.AbsolutePath.TrimStart('/');

                    await _s3Client.DeleteObjectAsync(_bucketName, key);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error deleting S3 object: {ex.Message}");
                }
            }
        }

        public async Task<bool> LikePostAsync(int userId, string postId, int postOwnerId)
        {
            try
            {
                Console.WriteLine($"[LikePost] userId={userId}, postId={postId}, postOwnerId={postOwnerId}");

                // Check if already liked
                var existingLike = await _dynamoDBContext.LoadAsync<PostLike>(postId, userId);
                if (existingLike != null)
                {
                    Console.WriteLine("[LikePost] Already liked");
                    return false;
                }

                // Create like
                var like = new PostLike
                {
                    PostId = postId,
                    UserId = userId
                };

                await _dynamoDBContext.SaveAsync(like);

                // Update like count in post
                var post = await _dynamoDBContext.LoadAsync<Posts>(postOwnerId, postId);
                if (post != null)
                {
                    post.LikeCount++;
                    await _dynamoDBContext.SaveAsync(post);
                    Console.WriteLine($"[LikePost] Updated like count to {post.LikeCount}");
                }

                Console.WriteLine("[LikePost] Like saved successfully");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LikePost ERROR] {ex.Message}");
                Console.WriteLine($"[LikePost STACK] {ex.StackTrace}");
                throw;
            }
        }

        public async Task<bool> UnlikePostAsync(int userId, string postId, int postOwnerId)
        {
            try
            {
                Console.WriteLine($"[UnlikePost] userId={userId}, postId={postId}, postOwnerId={postOwnerId}");

                // Check if like exists
                var existingLike = await _dynamoDBContext.LoadAsync<PostLike>(postId, userId);
                if (existingLike == null)
                {
                    Console.WriteLine("[UnlikePost] Not liked");
                    return false;
                }

                // Delete like
                await _dynamoDBContext.DeleteAsync<PostLike>(postId, userId);

                // Update like count in post
                var post = await _dynamoDBContext.LoadAsync<Posts>(postOwnerId, postId);
                if (post != null && post.LikeCount > 0)
                {
                    post.LikeCount--;
                    await _dynamoDBContext.SaveAsync(post);
                    Console.WriteLine($"[UnlikePost] Updated like count to {post.LikeCount}");
                }

                Console.WriteLine("[UnlikePost] Unlike successful");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UnlikePost ERROR] {ex.Message}");
                Console.WriteLine($"[UnlikePost STACK] {ex.StackTrace}");
                throw;
            }
        }

        public async Task<bool> IsPostLikedByUserAsync(int userId, string postId)
        {
            try
            {
                var like = await _dynamoDBContext.LoadAsync<PostLike>(postId, userId);
                return like != null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[IsPostLiked ERROR] {ex.Message}");
                return false;
            }
        }

        public async Task<int> GetPostLikeCountAsync(string postId)
        {
            try
            {
                var conditions = new List<ScanCondition>
        {
            new ScanCondition("PostId", ScanOperator.Equal, postId)
        };

                var search = _dynamoDBContext.ScanAsync<PostLike>(conditions);
                var likes = await search.GetRemainingAsync();
                return likes?.Count ?? 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetPostLikeCount ERROR] {ex.Message}");
                return 0;
            }
        }
    }
}