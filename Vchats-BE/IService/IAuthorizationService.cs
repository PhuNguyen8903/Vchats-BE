
namespace Vchats_BE.IService
{
    public interface IAuthorizationService
    {
        Task<bool> HasPermissionAsync(string userId, string permission);
    }
}
