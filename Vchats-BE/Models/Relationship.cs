namespace Vchats_BE.Models
{
    public class Relationship
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        public int FriendId { get; set; }
        public User? Friend { get; set; }
        public string RelationshipType { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
    }
}
