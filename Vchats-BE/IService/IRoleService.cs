using Vchats_BE.Models;
using Vchats_BE.ViewModels;

namespace Vchats_BE.IService
{
    public interface IRoleService
    {
        Task<RoleViewModel.RoleDto> CreateRole(RoleViewModel.CreateDto dto);
        Task<bool> UpdateRole(int roleId, RoleViewModel.UpdateDto dto);
        Task<List<RoleViewModel.RoleDto>> GetAllRoles();
        Task<bool> DeleteRole(int roleId);
        Task<bool> AddRolePermission (int roleId , int permissionId);
        Task<bool> RemoveRolePermission(int roleId , int permissionId);
        Task<List<Permissions>> GetPermissionsByRole(int roleId);
        Task<int> CountRole();
    }
}
