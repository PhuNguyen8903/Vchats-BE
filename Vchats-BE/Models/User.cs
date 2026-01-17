using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Vchats_BE.Models;

namespace Vchats_BE.Models
{
    public class User
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string Phonenumber { get; set; }
        public string? Password { get; set; }
        public byte[]? Avatar { get; set; }
        public string? CognitoSub { get; set; }  
        public bool EmailVerified { get; set; }
        public int RoleId { get; set; }
        public Roles? Role { get; set; }
        public List<Conversation>? ConversationsAsUser1 { get; set; } 
        public List<Conversation>? ConversationsAsUser2 { get; set; }
        public List<Message>? SentMessages { get; set; }
        public List<FriendShip>? FriendshipsInitiated { get; set; }
    }
}
