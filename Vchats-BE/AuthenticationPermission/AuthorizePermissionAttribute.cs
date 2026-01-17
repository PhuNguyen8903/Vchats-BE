using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Vchats_BE.IService;

namespace Vchats_BE.AuthenticationPermission
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
    public class AuthorizePermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string[] _permissions;

        public AuthorizePermissionAttribute(params string[] permissions)
        {
            _permissions = permissions;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (_permissions == null || _permissions.Length == 0)
            {
                context.Result = new ObjectResult(new { message = "Permission list cannot be empty" })
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
                return;
            }

            var authService = context.HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();

            var userIdClaim = context.HttpContext.User.FindFirst("sub") ??
                              context.HttpContext.User.FindFirst("cognito:username");

            if (userIdClaim == null)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var userId = userIdClaim.Value;

            bool hasPermission = false;

            foreach (var permission in _permissions)
            {
                if (await authService.HasPermissionAsync(userId, permission))
                {
                    hasPermission = true;
                    break;
                }
            }

            if (!hasPermission)
            {
                context.Result = new ObjectResult(new
                {
                    message = $"Bạn thiếu quyền truy cập phù hợp: {string.Join(", ", _permissions)}"
                })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
        }
    }
}
