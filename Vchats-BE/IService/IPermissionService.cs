using Microsoft.AspNetCore.Routing.Constraints;
using Vchats_BE.Models;

namespace Vchats_BE.IService
{
    public interface IPermissionService
    {
        Task<Permissions> CreatePermission(string permissionName );
        Task<List<Permissions>> GetAllPermission();
        Task<bool> UpdatePermission(int permissionId, string newPermissionName);
        Task<bool> DeletePermission(int permissionId);
        Task<int> CountPermission();
    }
}
