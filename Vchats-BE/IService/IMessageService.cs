using Vchats_BE.ViewModels;

namespace Vchats_BE.IService
{
    public interface IMessageService
    {
        Task<MessageDTO> SaveMessageAsync(int senderId, int conversationId, string content);
        Task<List<MessageDTO>> GetMessagesAsync(int conversationId, int userId, int page = 1, int pageSize = 20);
        Task MarkAsReadAsync(int conversationId, int userId);
    }
}
