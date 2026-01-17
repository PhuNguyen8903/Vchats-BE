using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Vchats_BE.IService;

namespace Vchats_BE.HUB
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly IMessageService _messageService;
        private readonly IConversationService _conversationService;

        public ChatHub(IMessageService messageService, IConversationService conversationService)
        {
            _messageService = messageService;
            _conversationService = conversationService;
        }

        public override async Task OnConnectedAsync()
        {
            Console.WriteLine($"🔌 SignalR Connected: UserId={Context.UserIdentifier}, ConnectionId={Context.ConnectionId}");
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Console.WriteLine($"🔌 SignalR Disconnected: UserId={Context.UserIdentifier}");
            await base.OnDisconnectedAsync(exception);
        }

        // Gửi typing signal cho đúng partner
        public async Task Typing(int conversationId)
        {
            if (!int.TryParse(Context.UserIdentifier, out var senderId))
                throw new HubException("Invalid user");

            var partnerId = await _conversationService.GetPartnerIdAsync(conversationId, senderId);

            await Clients.User(partnerId.ToString()).SendAsync("typing", new
            {
                conversationId,
                userId = senderId
            });
        }

        // Gửi tin nhắn
        public async Task SendMessage(int conversationId, string content)
        {
            if (!int.TryParse(Context.UserIdentifier, out var senderId))
                throw new HubException("Invalid user");

            var dto = await _messageService.SaveMessageAsync(senderId, conversationId, content);
            var receiverId = await _conversationService.GetPartnerIdAsync(conversationId, senderId);

            // Gửi cho người GỬI (isMine = true)
            await Clients.User(senderId.ToString()).SendAsync("messageReceived", new
            {
                conversationId,
                id = dto.Id,
                senderId = dto.SenderId,
                senderName = dto.SenderName,
                senderAvatar = dto.SenderAvatar,
                content = dto.Content,
                sentAt = dto.SentAt,
                isSeen = dto.IsSeen,
                isMine = true  // ← TRUE cho người gửi
            });

            // Gửi cho người NHẬN (isMine = false)
            await Clients.User(receiverId.ToString()).SendAsync("messageReceived", new
            {
                conversationId,
                id = dto.Id,
                senderId = dto.SenderId,
                senderName = dto.SenderName,
                senderAvatar = dto.SenderAvatar,
                content = dto.Content,
                sentAt = dto.SentAt,
                isSeen = dto.IsSeen,
                isMine = false  // ← FALSE cho người nhận
            });

            // Update conversation cho cả 2
            await Clients.Users(senderId.ToString(), receiverId.ToString())
                .SendAsync("conversationUpdated", new
                {
                    conversationId,
                    lastMessage = dto.Content,
                    lastMessageAt = dto.SentAt
                });
        }

        // Đánh dấu đã xem
        public async Task MarkAsRead(int conversationId)
        {
            if (!int.TryParse(Context.UserIdentifier, out var userId))
                throw new HubException("Invalid user");

            await _messageService.MarkAsReadAsync(conversationId, userId);

            var partnerId = await _conversationService.GetPartnerIdAsync(conversationId, userId);

            // Gửi sự kiện đã xem cho partner
            await Clients.User(partnerId.ToString()).SendAsync("messageSeen", new
            {
                conversationId,
                userId
            });
        }
    }
}