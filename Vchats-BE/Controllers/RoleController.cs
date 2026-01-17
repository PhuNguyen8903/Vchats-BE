using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vchats_BE.AuthenticationPermission;
using Vchats_BE.IService;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoleController : ControllerBase
    {
        private readonly IRoleService _roleService;

        public RoleController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        // CREATE ROLE
        [AuthorizePermission("AdminPermission")]
        [HttpPost("createrole")]
        public async Task<IActionResult> CreateRole([FromBody] RoleViewModel.CreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var created = await _roleService.CreateRole(dto);
            return Ok(created);
        }

        // GET ALL ROLE
        [AuthorizePermission("AdminPermission")]
        [HttpGet("getallrole")]
        public async Task<IActionResult> GetAllRoles()
        {
            var roles = await _roleService.GetAllRoles();
            return Ok(roles);
        }

        // UPDATE ROLE
        [AuthorizePermission("AdminPermission")]
        [HttpPut("updaterole/{roleId}")]
        public async Task<IActionResult> UpdateRole(
            int roleId,
            [FromBody] RoleViewModel.UpdateDto dto)
        {
            var updated = await _roleService.UpdateRole(roleId, dto);

            if (!updated)
                return NotFound(new { message = "Role not found" });

            return Ok(new { message = "Updated successfully" });
        }

        // DELETE ROLE
        [AuthorizePermission("AdminPermission")]
        [HttpDelete("deleterole/{roleId}")]
        public async Task<IActionResult> DeleteRole(int roleId)
        {
            var deleted = await _roleService.DeleteRole(roleId);

            if (!deleted)
                return NotFound(new { message = "Role not found" });

            return Ok(new { message = "Deleted successfully" });
        }

        // ADD PERMISSION TO ROLE
        [AuthorizePermission("AdminPermission")]
        [HttpPost("addpermission")]
        public async Task<IActionResult> AddPermissionToRole(int roleId, int permissionId)
        {
            var ok = await _roleService.AddRolePermission(roleId, permissionId);

            if (!ok)
                return Conflict(new { message = "Permission already assigned to this role" });

            return Ok(new { message = "Permission added to role successfully" });
        }

        // REMOVE PERMISSION FROM ROLE
        [AuthorizePermission("AdminPermission")]
        [HttpDelete("removepermission")]
        public async Task<IActionResult> RemovePermissionFromRole(int roleId, int permissionId)
        {
            var ok = await _roleService.RemoveRolePermission(roleId, permissionId);

            if (!ok)
                return NotFound(new { message = "Permission not found in this role" });

            return Ok(new { message = "Permission removed successfully" });
        }

        [AuthorizePermission("AdminPermission")]
        [HttpGet("permissions/{roleId}")]
        public async Task<IActionResult> GetPermissionsByRole(int roleId)
        {
            var permissions = await _roleService.GetPermissionsByRole(roleId);
            return Ok(permissions);
        }

        // COUNT ROLE
        [AuthorizePermission("AdminPermission")]
        [HttpGet("Countrole")]
        public async Task<IActionResult> CountRole()
        {
            var countrole = await _roleService.CountRole();
            return Ok(countrole);
        }
    }
}
