using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using Vchats_BE.IService;
using Vchats_BE.Models;

namespace Vchats_BE.Service
{
    public class AuthorizationService : IAuthorizationService
    {
        private readonly WebDbContext _context;

        public AuthorizationService (WebDbContext context)
        {
            _context = context;
        }

        public async Task<bool> HasPermissionAsync(string cognitoSub, string permission)
        {
            return await _context.Users
                .Where(u => u.CognitoSub == cognitoSub)
                .SelectMany(u => u.Role.RolePermissions) 
                .AnyAsync(rp => rp.Permission.Permissionname == permission);
        }

    }
}
