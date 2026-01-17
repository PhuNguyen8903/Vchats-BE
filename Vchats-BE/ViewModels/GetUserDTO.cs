using Vchats_BE.Models;

namespace Vchats_BE.ViewModels
{
    public class GetUserDTO 
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string Username { get; set; }
        public List<string> Roles { get; set; }
        public List<string> Permissions { get; set; }
        public string Avatar { get; set; }
    }
}
