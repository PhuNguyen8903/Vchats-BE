using Microsoft.EntityFrameworkCore;
using Vchats_BE.IService;
using Vchats_BE.Models;

namespace Vchats_BE.Service
{
    public class FriendService : IAddfriendRequest
    {
        private readonly WebDbContext _context;

        public FriendService(WebDbContext context)
        {
            _context = context;
        }

        public async Task<FriendShip> SendRequest(int senderId, int receiverId)
        {
            if (senderId == receiverId)
                throw new Exception("error : ko the gui ket ban cho chinh minh");

            var requested = await _context.FriendRequests
                .FirstOrDefaultAsync(fr =>
                    (fr.SenderId == senderId && fr.ReceiverId == receiverId) ||
                    (fr.SenderId == receiverId && fr.ReceiverId == senderId)
                );

            if (requested != null)
                throw new Exception("Yêu cầu kết bạn đã tồn tại hoặc hai người đã là bạn.");

            var request = new FriendShip
            {
                SenderId = senderId,
                ReceiverId = receiverId,
                Status = "Pending",
                CreatedAt = DateTimeOffset.UtcNow
            };

            _context.FriendRequests.Add(request);
            await _context.SaveChangesAsync();
            return request;
        }

        public async Task<bool> HandleRequest(int requestId)
        {
            var request = await _context.FriendRequests.FirstOrDefaultAsync(fr => fr.Id == requestId);
            if (request == null) return false;

            if (request.Status == "Accepted")
            {
                var r1 = new Relationship
                {
                    UserId = request.SenderId,
                    FriendId = request.ReceiverId,
                    RelationshipType = "Friend",
                    CreatedAt = DateTimeOffset.UtcNow
                };

                var r2 = new Relationship
                {
                    UserId = request.ReceiverId,
                    FriendId = request.SenderId,
                    RelationshipType = "Friend",
                    CreatedAt = DateTimeOffset.UtcNow
                };

                _context.Relationships.AddRange(r1, r2);
                await _context.SaveChangesAsync();
                return true;
            }
            else if (request.Status == "Reject")
            {
                _context.FriendRequests.Remove(request);
                await _context.SaveChangesAsync();
                return true;
            }

            return false;
        }

        public async Task<IEnumerable<User>> GetStrangersAsync(int userId)
        {
            // Danh sách user IDs cần loại bỏ
            var excludedUserIds = new HashSet<int> { userId }; // Bắt đầu với chính user hiện tại

            // Danh sách bạn bè
            var friends = await _context.Relationships
                .Where(r => r.UserId == userId)
                .Select(r => r.FriendId)
                .ToListAsync();

            foreach (var friendId in friends)
            {
                excludedUserIds.Add(friendId);
            }

            // Danh sách user có pending
            var pending = await _context.FriendRequests
                .Where(f => (f.SenderId == userId || f.ReceiverId == userId) && f.Status == "Pending")
                .Select(f => f.SenderId == userId ? f.ReceiverId : f.SenderId)
                .ToListAsync();

            foreach (var pendingId in pending)
            {
                excludedUserIds.Add(pendingId);
            }

            // Loại bỏ admin users
            var adminRoleId = await _context.Roles
                .Where(r => r.Rolename == "Admin")
                .Select(r => r.RoleId)
                .FirstOrDefaultAsync();

            if (adminRoleId > 0) // Kiểm tra adminRoleId có hợp lệ không
            {
                var adminUsers = await _context.Users
                    .Where(u => u.RoleId == adminRoleId)
                    .Select(u => u.Id)
                    .ToListAsync();

                foreach (var adminId in adminUsers)
                {
                    excludedUserIds.Add(adminId);
                }
            }

            // Lấy strangers - những user KHÔNG nằm trong danh sách loại trừ
            var strangers = await _context.Users
                .Where(u => !excludedUserIds.Contains(u.Id))
                .ToListAsync();

            return strangers;
        }

        public async Task<IEnumerable<FriendShip>> GetPendingRequestsAsync(int userId)
        {
            return await _context.FriendRequests
                .Include(fr => fr.Sender)
                .Include(fr => fr.Receiver)
                .Where(fr => fr.ReceiverId == userId && fr.Status == "Pending")
                .ToListAsync();
        }

        public async Task<IEnumerable<FriendShip>> GetRequestsAsync(int userId)
        {
            return await _context.FriendRequests
                .Include(fr => fr.Sender)
                .Include(fr => fr.Receiver)
                .Where(fr => fr.SenderId == userId && fr.Status == "Pending")
                .ToListAsync();
        }

        public async Task<IEnumerable<User>> GetFriendsAsync(int userId)
        {
            return await _context.Relationships
                .Include(r => r.Friend)
                .Where(r => r.UserId == userId)
                .Select(r => r.Friend!)
                .ToListAsync();
        }

        public async Task<bool> RemoveFriendAsync(int userId, int friendId)
        {
            var relationship1 = await _context.Relationships.FirstOrDefaultAsync(rs => rs.UserId == userId && rs.FriendId == friendId);
            var relationship2 = await _context.Relationships.FirstOrDefaultAsync(rs => rs.UserId == friendId && rs.FriendId == userId);

            if (relationship1 == null && relationship2 == null) return false;

            if (relationship1 != null)
                _context.Relationships.Remove(relationship1);

            if (relationship2 != null)
                _context.Relationships.Remove(relationship2);
            // xoa ban ghi request cu trong db
            var oldRequest = await _context.FriendRequests
                .FirstOrDefaultAsync(fr =>
                    (fr.SenderId == userId && fr.ReceiverId == friendId) ||
                    (fr.SenderId == friendId && fr.ReceiverId == userId)
                );
            if (oldRequest != null)
                _context.FriendRequests.Remove(oldRequest);

            await _context.SaveChangesAsync();
            return true;
        }

    }
}