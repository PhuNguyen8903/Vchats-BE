using Vchats_BE.ViewModels;

namespace Vchats_BE.IService
{
    public interface IPostService
    {
        Task<PostViewModel> CreatePost(int userId, CreatePostViewModel model);
        Task<PostViewModel> GetPostById(int userId, string postId);
        Task<List<PostViewModel>> GetUserPosts(int userId, int limit = 20, long? lastTimestamp = null);
        Task<List<PostViewModel>> GetFeed(int limit = 20, long? lastTimestamp = null);
        Task<bool> DeletePostAsync(int userId, string postId, int requestUserId);
        Task<bool> LikePostAsync(int userId, string postId, int postOwnerId);
        Task<bool> UnlikePostAsync(int userId, string postId, int postOwnerId);
        Task<bool> IsPostLikedByUserAsync(int userId, string postId);
        Task<int> GetPostLikeCountAsync(string postId);
    }
}