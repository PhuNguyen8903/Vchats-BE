namespace Vchats_BE.ViewModels
{
    public class ConversationDTO
    {
        public int Id { get; set; }
        public int PartnerId { get; set; } 
        public string PartnerName { get; set; }
        public string? PartnerAvatar { get; set; }
        public string? LastMessage { get; set; }
        public DateTimeOffset? LastMessageAt { get; set; }
        public bool IsLastMessageFromMe { get; set; }
        public bool IsLastMessageSeen { get; set; }
    }
}
