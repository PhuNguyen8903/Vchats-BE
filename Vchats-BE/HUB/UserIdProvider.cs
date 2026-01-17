using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace Vchats_BE.HUB
{
    public class UserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection)
        {
            // Lấy userId từ ClaimTypes.NameIdentifier
            var userId = connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            Console.WriteLine($"[SignalR] GetUserId: {userId ?? "NULL"}");

            return userId;
        }
    }
}