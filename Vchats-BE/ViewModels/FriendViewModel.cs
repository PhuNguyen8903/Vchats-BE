namespace Vchats_BE.ViewModels
{
    public class FriendViewModel
    {
        public class FriendUser
        {
            public int Id { get; set; }
            public string UserName { get; set; }
            public string? Avatar { get; set; } 
        }

        public class FriendRequest
        {
            public int Id { get; set; }
            public string Status { get; set; }
            public FriendUser Sender { get; set; }
            public FriendUser Receiver { get; set; }
            public DateTimeOffset CreatedAt { get; set; }
        }

        public class FriendOverview
        {
            public List<FriendUser> Suggestions { get; set; } = new();
            public List<FriendRequest> PendingRequests { get; set; } = new();
            public List<FriendUser> Friends { get; set; } = new();
        }
    }
}
