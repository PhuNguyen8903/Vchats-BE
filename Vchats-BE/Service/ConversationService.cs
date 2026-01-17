using Microsoft.EntityFrameworkCore;
using Vchats_BE.IService;
using Vchats_BE.Mapping;
using Vchats_BE.Models;
using Vchats_BE.ViewModels;

public class ConversationService : IConversationService
{
    private readonly WebDbContext _context;
    private readonly DefaultAvatar _defaultAvatar;

    public ConversationService(WebDbContext context, DefaultAvatar defaultAvatar)
    {
        _context = context;
        _defaultAvatar = defaultAvatar;
    }

    public async Task<Conversation?> GetConversationByIdAsync(int conversationId)
    {
        return await _context.Conversations
            .Include(c => c.User1)
            .Include(c => c.User2)
            .FirstOrDefaultAsync(c => c.Id == conversationId);
    }

    public async Task<ConversationDTO> CreateConversationAsync(int user1Id, int user2Id)
    {
        if (user1Id == user2Id)
            throw new ArgumentException("Cannot create conversation with yourself");

        var existing = await _context.Conversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                (c.User1Id == user1Id && c.User2Id == user2Id) ||
                (c.User1Id == user2Id && c.User2Id == user1Id));

        Conversation conv;

        if (existing != null)
        {
            conv = existing;
        }
        else
        {
            conv = new Conversation
            {
                User1Id = user1Id,
                User2Id = user2Id,
                CreatedAt = DateTime.UtcNow
            };

            _context.Conversations.Add(conv);
            await _context.SaveChangesAsync();
        }

        var partnerId = conv.User1Id == user1Id ? conv.User2Id : conv.User1Id;

        var partner = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == partnerId);

        return new ConversationDTO
        {
            Id = conv.Id,
            PartnerId = partner.Id,
            PartnerName = partner.UserName,
            PartnerAvatar = _defaultAvatar.ConvertBytesToDataUrl(partner.Avatar),
            LastMessage = null,
            LastMessageAt = null,
            IsLastMessageSeen = true,
            IsLastMessageFromMe = false
        };
    }


    public async Task<List<ConversationDTO>> GetUserConversationsAsync(int userId)
    {
        var conversations = await _context.Conversations
            .Include(c => c.User1)
            .Include(c => c.User2)
            .Where(c => c.User1Id == userId || c.User2Id == userId)
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .Select(c => new
            {
                Conversation = c,
                Partner = c.User1Id == userId ? c.User2 : c.User1,
                LastMessage = _context.Messages
                    .Where(m => m.ConversationId == c.Id)
                    .OrderByDescending(m => m.SentAt)
                    .Select(m => new
                    {
                        m.Content,
                        m.SentAt,
                        m.SenderId,
                        m.IsSeen
                    })
                    .FirstOrDefault()
            })
            .ToListAsync();


        return conversations.Select(item => new ConversationDTO
        {
            Id = item.Conversation.Id,
            PartnerId = item.Partner.Id,
            PartnerName = item.Partner.UserName,
            PartnerAvatar = _defaultAvatar.ConvertBytesToDataUrl(item.Partner.Avatar),

            LastMessage = item.LastMessage?.Content
                       ?? item.Conversation.LastMessagePreview
                       ?? "",

            LastMessageAt = item.LastMessage?.SentAt
                         ?? item.Conversation.LastMessageAt
                         ?? item.Conversation.CreatedAt,

            IsLastMessageFromMe = item.LastMessage?.SenderId == userId,
            IsLastMessageSeen = item.LastMessage?.IsSeen ?? false
        })
        .ToList();
    }

    public async Task<int> GetPartnerIdAsync(int conversationId, int userId)
    {
        var conv = await _context.Conversations
            .AsNoTracking()
            .Where(c => c.Id == conversationId)
            .Select(c => new { c.User1Id, c.User2Id })
            .FirstOrDefaultAsync();

        if (conv == null)
            throw new Exception("Conversation not found");

        if (conv.User1Id == userId)
            return conv.User2Id;

        if (conv.User2Id == userId)
            return conv.User1Id;

        throw new UnauthorizedAccessException("User is not part of this conversation");
    }

    // delete conversation
    public async Task DeleteConversationAsync(int conversationId, int userId)
    {
        var conversation = await GetConversationByIdAsync(conversationId);

        if (conversation == null)
            throw new Exception("Conversation not found");

        if (conversation.User1Id != userId && conversation.User2Id != userId)
            throw new UnauthorizedAccessException("User is not part of this conversation");

        var messages = await _context.Messages
            .Where(m => m.ConversationId == conversationId)
            .ToListAsync();

        _context.Messages.RemoveRange(messages);

        _context.Conversations.Remove(conversation);

        await _context.SaveChangesAsync();
    }
}