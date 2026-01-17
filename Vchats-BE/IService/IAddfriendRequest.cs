using Vchats_BE.Models;
using System.Collections.Generic;
using System.Threading.Tasks;


namespace Vchats_BE.IService
{
    public interface IAddfriendRequest
    {
        Task<FriendShip> SendRequest(int senderId, int receiverId);
        Task<bool> HandleRequest(int requestId);
        Task<IEnumerable<FriendShip>> GetPendingRequestsAsync(int userId);
        Task<IEnumerable<FriendShip>> GetRequestsAsync(int userId);
        Task<IEnumerable<User>> GetFriendsAsync(int userId);
        Task<IEnumerable<User>> GetStrangersAsync(int userId);
        Task<bool> RemoveFriendAsync(int userId, int friendId);
    }
}
