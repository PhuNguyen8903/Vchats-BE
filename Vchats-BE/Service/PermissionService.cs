using Microsoft.EntityFrameworkCore;
using Vchats_BE.IService;
using Vchats_BE.Models;

namespace Vchats_BE.Service
{
    public class PermissionService : IPermissionService
    {
        private readonly WebDbContext _context;
        public PermissionService(WebDbContext context)
        {
            _context = context;
        }

        public async Task<int> CountPermission()
        {
            return await _context.Permissions.CountAsync();
        }

        public async Task<Permissions> CreatePermission(string permissionName )
        {
            if (await _context.Permissions.AnyAsync(p => p.Permissionname == permissionName))
                return null;

            var permission = new Permissions
            {
                Permissionname = permissionName,
            };
            _context.Permissions.Add(permission);
            await _context.SaveChangesAsync();
            return permission;
        }

        public async Task<bool> DeletePermission(int permissionId)
        {
            var permission = await _context.Permissions.FirstOrDefaultAsync(p => p.Id == permissionId);
            if (permission == null) return false;

            _context.Permissions.Remove(permission);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<Permissions>> GetAllPermission()
        {
            return await _context.Permissions.ToListAsync();
        }

        public async Task<bool> UpdatePermission(int permissionId, string newPermissionName)
        {
            var permission = await _context.Permissions.FirstOrDefaultAsync(p => p.Id == permissionId);
            if (permission == null) return false;

            permission.Permissionname = newPermissionName;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
