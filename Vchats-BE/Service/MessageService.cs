using Microsoft.EntityFrameworkCore;
using Vchats_BE.IService;
using Vchats_BE.Mapping;
using Vchats_BE.Models;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Service
{
    public class MessageService : IMessageService
    {
        private readonly WebDbContext _context;
        private readonly DefaultAvatar _defaultAvatar;

        public MessageService(WebDbContext context, DefaultAvatar defaultAvatar)
        {
            _context = context;
            _defaultAvatar = defaultAvatar;
        }

        public async Task<MessageDTO> SaveMessageAsync(int senderId, int conversationId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                throw new ArgumentException("Message content cannot be empty");

            if (content.Length > 5000)
                throw new ArgumentException("Message is too long");

            var conversation = await _context.Conversations
                .Include(c => c.User1)
                .Include(c => c.User2)
                .FirstOrDefaultAsync(c => c.Id == conversationId);

            if (conversation == null)
                throw new Exception("Conversation not found");

            if (conversation.User1Id != senderId && conversation.User2Id != senderId)
                throw new UnauthorizedAccessException("User is not part of this conversation");

            var message = new Message
            {
                SenderId = senderId,
                ConversationId = conversationId,
                Content = content.Trim(),
                SentAt = DateTimeOffset.UtcNow,
                IsSeen = false
            };

            _context.Messages.Add(message);

            conversation.LastMessageAt = message.SentAt;
            conversation.LastMessagePreview = content.Trim();
            conversation.LastMessageSenderId = senderId;

            await _context.SaveChangesAsync();

            var sender = conversation.User1Id == senderId
                ? conversation.User1
                : conversation.User2;

            return new MessageDTO
            {
                Id = message.Id,
                SenderId = senderId,
                SenderName = sender?.UserName ?? "Unknown",
                SenderAvatar = _defaultAvatar.ConvertBytesToDataUrl(sender?.Avatar),
                Content = message.Content,
                SentAt = message.SentAt,
                IsSeen = false,
                IsMine = true
            };
        }

        public async Task MarkAsReadAsync(int conversationId, int userId)
        {
            var conversation = await _context.Conversations
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == conversationId);

            if (conversation == null)
                throw new Exception("Conversation not found");

            if (conversation.User1Id != userId && conversation.User2Id != userId)
                throw new UnauthorizedAccessException("User is not part of this conversation");

            var unreadMessages = await _context.Messages
                .Where(m => m.ConversationId == conversationId
                         && m.SenderId != userId
                         && !m.IsSeen)
                .ToListAsync();

            if (unreadMessages.Count == 0)
                return;

            var seenAt = DateTimeOffset.UtcNow;
            foreach (var msg in unreadMessages)
            {
                msg.IsSeen = true;
                msg.SeenAt = seenAt;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<List<MessageDTO>> GetMessagesAsync(int conversationId, int userId, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var hasAccess = await _context.Conversations
                .AsNoTracking()
                .AnyAsync(c => c.Id == conversationId
                            && (c.User1Id == userId || c.User2Id == userId));

            if (!hasAccess)
                throw new UnauthorizedAccessException("User is not part of this conversation");

            var msgs = await _context.Messages
                .Where(m => m.ConversationId == conversationId)
                .OrderByDescending(m => m.SentAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(m => m.Sender)
                .ToListAsync();

            msgs.Reverse();

            return msgs.Select(m => new MessageDTO
            {
                Id = m.Id,
                SenderId = m.SenderId,
                SenderName = m.Sender?.UserName ?? "Unknown",
                SenderAvatar = _defaultAvatar.ConvertBytesToDataUrl(m.Sender?.Avatar),
                Content = m.Content,
                SentAt = m.SentAt,
                IsSeen = m.IsSeen,
                IsMine = m.SenderId == userId
            }).ToList();
        }
    }
}