using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Vchats_BE.AuthenticationPermission;
using Vchats_BE.IService;
using Vchats_BE.Models;

namespace Vchats_BE.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PermissionsController : ControllerBase
    {
        private readonly IPermissionService _permissionService;

        public PermissionsController(IPermissionService permissionService)
        {
            _permissionService = permissionService;
        }


        [AuthorizePermission("AdminPermission")]
        [HttpPost("createpermission")]
        public async Task<IActionResult> CreatePermission([FromBody] Permissions permission)
        {
            var created = await _permissionService.CreatePermission(permission.Permissionname);
            return Ok(created);
        }

        [AuthorizePermission("AdminPermission")]
        [HttpGet("getallpermission")]
        public async Task<IActionResult> Gettallpermission()
        {
            var getlistpermis = await _permissionService.GetAllPermission();
            return Ok(getlistpermis);
        }

        [AuthorizePermission("AdminPermission")]
        [HttpDelete("deletepermission")]
        public async Task<IActionResult> DeletePermission(int permissionId)
        {
            var deleted = await _permissionService.DeletePermission(permissionId);
            if (!deleted)
                return NotFound(new { message = "Permission Not Found!" });

            return Ok(new { message = "Deleted successfully" });
        }


        [AuthorizePermission("AdminPermission")]
        [HttpPut("updatepermission")]
        public async Task<IActionResult> UpdatePermission(int permissionId, [FromBody] string newPermissionName)
        {
            var updated = await _permissionService.UpdatePermission(permissionId, newPermissionName);
            if (!updated)
                return NotFound(new { message = "Permission not found" });

            return Ok(new { message = "Updated successfully" });
        }

        [AuthorizePermission("AdminPermission")]
        [HttpGet("Countpermission")]
        public async Task<IActionResult> Countpermission()
        {
            var countPermission = await _permissionService.CountPermission();
            return Ok(countPermission);
        }
    }
}
