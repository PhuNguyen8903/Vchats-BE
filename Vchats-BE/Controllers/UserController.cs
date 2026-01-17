using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vchats_BE.AuthenticationPermission;
using Vchats_BE.IService;
using Vchats_BE.Models;
using Vchats_BE.Service;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly Iuserservice _userService;
        public UserController(Iuserservice userService)
        {
            _userService = userService;
        }



        //dang ky
        [HttpPost("signup")]
        public async Task<IActionResult> SignUp([FromBody] User user)
        {
            try
            {
                var result = await _userService.signUpRequest(user);
                return Ok(new { message = "ok" });
            }
            catch (UsernameExistsException)
            {
                return Conflict(new { message = "ten dang nhap da ton tai" });
            }
            catch (AliasExistsException)
            {
                return Conflict(new { message = "email hoac sdt da ton tai" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // gui ma xac nhan
        [HttpPost("confirm")]
        public async Task<IActionResult> Confirm([FromBody] ConfirmSignUpRequest model)
        {
            try
            {
                var result = await _userService.confirmUser(model.Username, model.ConfirmationCode);
                return Ok(new { message = "ok" });
            }
            catch (CodeMismatchException)
            {
                return BadRequest(new { message = "Ma không đúng" });
            }   
            catch (ExpiredCodeException)
            {
                return BadRequest(new { message = "Ma đã hết hạn" });
            }
        }


        // gui lai ma
        [HttpPost("resendcode")]
        public async Task<IActionResult> ResendCode([FromBody] dynamic body)
        {
            try
            {
                var jsonElement = (System.Text.Json.JsonElement)body;
                if (!jsonElement.TryGetProperty("username", out var usernameElement))
                    return BadRequest(new { message = "thiếu username" });

                string username = usernameElement.GetString();

                if (string.IsNullOrEmpty(username))
                    return BadRequest(new { message = "thiếu username" });

                var result = await _userService.ResendCode(username);
                return Ok(new { message = "Mã xác nhận đã được gửi lại" });
            }
            catch (UserNotFoundException)
            {
                return NotFound(new { message = "Không tìm thấy tài khoản" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }


        //dang nhap
        [HttpPost("signin")]
        public async Task<IActionResult> signIn([FromBody] User user)
        {
            try
            {
                var result = await _userService.signIn(user.UserName, user.Password);
                return Ok(new
                {
                    accessToken = result.AuthenticationResult.AccessToken,
                    idToken = result.AuthenticationResult.IdToken,
                    refreshToken = result.AuthenticationResult.RefreshToken
                });
            }
            catch (UserNotConfirmedException)
            {
                return StatusCode(403, new { message = "chua xac thuc" });
            }
            catch (NotAuthorizedException)
            {
                return Unauthorized(new { message = "sai mat khau hoac tai khoan ko hop le" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }

        }


        // doi mat khau
        [Authorize]
        [HttpPost("changepassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordrq model)
        {
            try
            {
                var accessToken = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");

                await _userService.ChangePasswordAsync(model.OldPassword, model.NewPassword, accessToken);
                await _userService.Signout(accessToken); 

                return Ok(new { message = "ok" });
            }
            catch (NotAuthorizedException)
            {
                return Unauthorized(new { message = "mat khau cu ko chinh xac hoac token het han" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // kiem tra tai khoan dang dang nhap
        [Authorize]
        [HttpGet("GetCurrentUser")]
        public async Task<IActionResult> GetCurrentUser()
        {
            // Lấy Cognito sub từ token
            var sub = User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(sub))
                return Unauthorized("Invalid token: sub is missing.");


            var userDto = await _userService.GetcurrentUser(sub);

            if (userDto == null)
                return NotFound("User not found in database");

            return Ok(userDto);
        }


        //update avatar
        [Authorize]
        [HttpPost("upload-avatar")]
        public async Task<IActionResult> UpdateAvatar(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Vui lòng chọn file ảnh hợp lệ" });

            // Validate file type
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/jpg", "image/gif" };
            if (!allowedTypes.Contains(file.ContentType.ToLower()))
                return BadRequest(new { message = "Chỉ chấp nhận file ảnh (JPEG, PNG, GIF)" });

            // Validate file size (5MB)
            if (file.Length > 5 * 1024 * 1024)
                return BadRequest(new { message = "Kích thước file không được vượt quá 5MB" });

            var cognitoSub = User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(cognitoSub))
                return Unauthorized(new { message = "Không tìm thấy thông tin người dùng" });

            var updated = await _userService.UppdateAvatar(cognitoSub, file);

            if (!updated)
                return BadRequest(new { message = "Cập nhật avatar không thành công" });

            return Ok(new { message = "Cập nhật avatar thành công" });
        }

        [AuthorizePermission("AdminPermission")]
        [HttpGet("Countuser")]
        public async Task<IActionResult> CountUser()
        {
            var CountUser = await _userService.Countuser();
            return Ok(CountUser);
        }

        [HttpPut("UpdateEmail")]
        [Authorize]
        public async Task<IActionResult> UpdateEmail([FromBody] UpdateEmailRequest request)
        {
            try
            {
                var cognitoSub = User.FindFirst("sub")?.Value;
                if (string.IsNullOrEmpty(cognitoSub))
                {
                    return Unauthorized(new { message = "Invalid token" });
                }

                await _userService.UpdateEmail(cognitoSub, request.NewEmail);

                return Ok(new
                {
                    message = "Email updated successfully",
                    newEmail = request.NewEmail
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.ToString());
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("send-email-code")]
        [Authorize]
        public async Task<IActionResult> SendEmailCode([FromBody] UpdateEmailRequest request)
        {
            try
            {
                var accessToken = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");

                await _userService.SendEmailVerificationCode(accessToken, request.NewEmail);

                return Ok(new { message = "Mã xác thực đã được gửi" });
            }
            catch (AliasExistsException)
            {
                return Conflict(new { message = "Email đã được sử dụng" });
            }
            catch (LimitExceededException)
            {
                return BadRequest(new { message = "Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau" });
            }
            catch (NotAuthorizedException)
            {
                return Unauthorized(new { message = "Phiên đăng nhập hết hạn" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("verify-email-attribute")]
        [Authorize]
        public async Task<IActionResult> VerifyEmailAttribute([FromBody] VerifyAttributeRequest request)
        {
            try
            {
                var accessToken = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");

                await _userService.VerifyEmailAttribute(accessToken, request.Code);

                return Ok(new { message = "Xác thực thành công" });
            }
            catch (CodeMismatchException)
            {
                return BadRequest(new { message = "Mã xác thực không đúng" });
            }
            catch (ExpiredCodeException)
            {
                return BadRequest(new { message = "Mã xác thực đã hết hạn" });
            }
            catch (NotAuthorizedException)
            {
                return Unauthorized(new { message = "Phiên đăng nhập hết hạn" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
