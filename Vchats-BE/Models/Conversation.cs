namespace Vchats_BE.Models
{
    public class Conversation
    {
        public int Id { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public int User1Id { get; set; }
        public User User1 { get; set; } 

        public int User2Id { get; set; }
        public User User2 { get; set; }


        public DateTimeOffset? LastMessageAt { get; set; }
        public string? LastMessagePreview { get; set; }
        public int? LastMessageSenderId { get; set; }

        public List<Message> Messages { get; set; } 
    }
}
