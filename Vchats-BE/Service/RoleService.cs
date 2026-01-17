using Microsoft.EntityFrameworkCore;
using Vchats_BE.IService;
using Vchats_BE.Models;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Service
{
    public class RoleService : IRoleService
    {
        private readonly WebDbContext _context;
        public RoleService(WebDbContext context)
        {
            _context = context;
        }


        // them permission cho role
        public async Task<bool> AddRolePermission(int roleId, int permissionId)
        {
            var exists = await _context.Rolepermissions
                .AnyAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId);
            if (exists) return false;

            var rolepermis = new Rolepermission
            {
                RoleId = roleId,
                PermissionId = permissionId
            };
            _context.Rolepermissions.Add(rolepermis);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> CountRole()
        {
            return await _context.Roles.CountAsync();
        }

        //tao role
        public async Task<RoleViewModel.RoleDto> CreateRole(RoleViewModel.CreateDto dto)
        {
            var role = new Roles
            {
                Rolename = dto.Rolename
            };

            _context.Roles.Add(role);
            await _context.SaveChangesAsync();

            return new RoleViewModel.RoleDto
            {
                RoleId = role.RoleId,
                Rolename = role.Rolename
            };
        }


        // xoa role
        public async Task<bool> DeleteRole(int roleId)
        {
            var role = await _context.Roles.FindAsync(roleId);
            if (role == null) return false;
            _context.Roles.Remove(role);
            await _context.SaveChangesAsync();
            return true;
        }

        // lay toan bo role
        public async Task<List<RoleViewModel.RoleDto>> GetAllRoles()
        {
            return await _context.Roles
                .Select(r => new RoleViewModel.RoleDto
                {
                    RoleId = r.RoleId,
                    Rolename = r.Rolename
                })
                .ToListAsync();
        }


        public async Task<List<Permissions>> GetPermissionsByRole(int roleId)
        {
            return await _context.Rolepermissions
                .Where(rp => rp.RoleId == roleId)
                .Include(rp => rp.Permission)
                .Select(rp => rp.Permission)
                .ToListAsync();
        }

        // xoa permission cua role theo id
        public async Task<bool> RemoveRolePermission(int roleId, int permissionId)
        {
            var rp = await _context.Rolepermissions
                .FirstOrDefaultAsync(rp => rp.RoleId == roleId && rp.PermissionId == permissionId);
            if (rp == null) return false;

            _context.Rolepermissions.Remove(rp);
            await _context.SaveChangesAsync();
            return true;
        }

        // cap nhat role in4
        public async Task<bool> UpdateRole(int roleId, RoleViewModel.UpdateDto dto)
        {
            var role = await _context.Roles.FindAsync(roleId);
            if (role == null) return false;

            role.Rolename = dto.Rolename;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
