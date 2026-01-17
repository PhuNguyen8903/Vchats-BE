using Vchats_BE.Models;

namespace Vchats_BE.ViewModels
{
    public class MessageDTO
    {
        public int Id { get; set; }
        public int SenderId { get; set; } 
        public string SenderName { get; set; }
        public string? SenderAvatar { get; set; }
        public string Content { get; set; }
        public DateTimeOffset SentAt { get; set; }
        public bool IsSeen { get; set; }
        public bool IsMine { get; set; }
    }
}
