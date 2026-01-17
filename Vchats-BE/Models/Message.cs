using Microsoft.VisualBasic;

namespace Vchats_BE.Models
{
    public class Message
    {
        public int Id { get; set; }
        public string? FileUrl { get; set; }
        public string? FileType { get; set; }
        public string? Content { get; set; }
        public int SenderId { get; set; }
        public User Sender { get; set; }

        public int ConversationId { get; set; }
        public Conversation Conversation { get; set; }

        public DateTimeOffset SentAt { get; set; }

        public bool IsDeleted { get; set; }

        public bool IsSeen { get; set; }
        public DateTimeOffset? SeenAt { get; set; }
    }

}
