using Vchats_BE.Models;
using Vchats_BE.ViewModels;

public interface IConversationService
{
    Task<Conversation?> GetConversationByIdAsync(int conversationId);
    Task<ConversationDTO> CreateConversationAsync(int user1Id, int user2Id);
    Task<List<ConversationDTO>> GetUserConversationsAsync(int userId);
    Task<int> GetPartnerIdAsync(int conversationId, int userId);
    Task DeleteConversationAsync(int conversationId, int userId);
}
