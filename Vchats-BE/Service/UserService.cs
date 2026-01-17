using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;
using Amazon.Runtime.Internal;
using AutoMapper;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Vchats_BE.IService;
using Vchats_BE.Mapping;
using Vchats_BE.Models;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Service
{
    public class UserService: Iuserservice
    {
        private readonly WebDbContext _context;
        private readonly IAmazonCognitoIdentityProvider _cognito;
        private readonly string _clientId;
        private readonly DefaultAvatar _defaultAvatar;
        private readonly IMapper _mapper;

        public UserService(WebDbContext context, IAmazonCognitoIdentityProvider cognito, IConfiguration config, DefaultAvatar defaultAvatar, IMapper mapper)
        {
            _context = context;
            _cognito = cognito;
            _clientId = config["Cognito:ClientId"];
            _defaultAvatar = defaultAvatar;
            _mapper = mapper;
        }


        //dangky
        public async Task<SignUpResponse> signUpRequest(User user)
        {
            if (await _context.Users.AnyAsync(u => u.Email == user.Email || u.UserName == user.UserName))
                throw new Exception("Username or Email already exists");
            var signUpRequest = new SignUpRequest
            {
                ClientId = _clientId,
                Username = user.UserName,
                Password = user.Password,
                UserAttributes = new List<AttributeType>
                {
                    new AttributeType { Name = "email", Value = user.Email },
                    new AttributeType { Name = "phone_number", Value = user.Phonenumber }
                }
            };

            return await _cognito.SignUpAsync(signUpRequest);
        }

        //xac thuc nguoi dung
        public async Task<ConfirmSignUpResponse> confirmUser(string username, string code)
        {
            var request = new ConfirmSignUpRequest
            {
                ClientId = _clientId,
                Username = username,
                ConfirmationCode = code
            };

            return await _cognito.ConfirmSignUpAsync(request);
        }
        // resend code
        public async Task<ResendConfirmationCodeResponse> ResendCode(string username)
        {
            var request = new ResendConfirmationCodeRequest
            {
                ClientId = _clientId,
                Username = username,
            };
            return await _cognito.ResendConfirmationCodeAsync(request);
        }
        //dang nhap
        public async Task<InitiateAuthResponse> signIn(string username, string password)
        {
            var request = new InitiateAuthRequest
            {
                AuthFlow = AuthFlowType.USER_PASSWORD_AUTH,
                ClientId = _clientId,
                AuthParameters = new Dictionary<string, string>
                {
                    { "USERNAME", username },
                    { "PASSWORD", password }
                }
            };

            return await _cognito.InitiateAuthAsync(request);
        }

        //dang xuat
        public async Task<GlobalSignOutResponse> Signout(string accessToken)
        {
            var signoutrequest = new GlobalSignOutRequest
            {
                AccessToken = accessToken
            };
            var response = await _cognito.GlobalSignOutAsync(signoutrequest);
            return response;
        }

        //doi mat khau
        public async Task<ChangePasswordResponse> ChangePasswordAsync(string oldpassword, string newpassword, string accesstoken)
        {
            var request = new ChangePasswordRequest
            {
                AccessToken = accesstoken,
                PreviousPassword = oldpassword,
                ProposedPassword = newpassword
            };

            return await _cognito.ChangePasswordAsync(request);
        }

        public async Task<GetUserDTO?> GetcurrentUser(string cognitoSub)
        {
            var userDto = await _context.Users
                .Where(u => u.CognitoSub == cognitoSub)
                .Select(u => new GetUserDTO
                {
                    Id = u.Id.ToString(),
                    Email = u.Email,
                    Username = u.UserName,
                    Avatar = _defaultAvatar.ConvertBytesToDataUrl(u.Avatar),
                    Roles = u.Role != null
                        ? new List<string> { u.Role.Rolename }
                        : new List<string>(),
                    Permissions = u.Role != null
                        ? u.Role.RolePermissions
                            .Select(rp => rp.Permission.Permissionname)
                            .Distinct()
                            .ToList()
                        : new List<string>()
                })
                .FirstOrDefaultAsync();

            return userDto;
        }

        //cap nhat avatar
        public async Task<bool> UppdateAvatar(string cognitoSub, IFormFile file)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.CognitoSub == cognitoSub);
            if (user == null) return false;

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            user.Avatar = ms.ToArray();

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return true;
        }

        //tinh tong nguoi dung
        public async Task<int> Countuser()
        {
            var Countuser = await _context.Users.CountAsync();
            return Countuser;
        }

        //doi email
        public async Task<bool> UpdateEmail(string cognitoSub, string newEmail)
        {
            // Validate và normalize email sử dụng AutoMapper
            var validatedEmail = _mapper.Map<string>(newEmail);

            // Check if email already exists
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == validatedEmail && u.CognitoSub != cognitoSub);

            if (existingUser != null)
            {
                throw new Exception("Email already in use");
            }

            // Get current user
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.CognitoSub == cognitoSub);

            if (user == null)
            {
                throw new Exception("User not found");
            }

            // Update only Email and EmailVerified fields
            user.Email = validatedEmail;
            user.EmailVerified = true;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task SendEmailVerificationCode(string accessToken, string newEmail)
        {
            // Validate email sử dụng AutoMapper
            var validatedEmail = _mapper.Map<string>(newEmail);

            // Check if email already exists
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == validatedEmail);

            if (existingUser != null)
            {
                throw new AliasExistsException("Email already exists");
            }

            // Gửi yêu cầu update email attribute tới Cognito
            var request = new UpdateUserAttributesRequest
            {
                AccessToken = accessToken,
                UserAttributes = new List<AttributeType>
        {
            new AttributeType
            {
                Name = "email",
                Value = validatedEmail
            }
        }
            };

            await _cognito.UpdateUserAttributesAsync(request);
        }

        // 2. Verify email attribute code
        public async Task VerifyEmailAttribute(string accessToken, string code)
        {
            var request = new VerifyUserAttributeRequest
            {
                AccessToken = accessToken,
                AttributeName = "email",
                Code = code
            };

            await _cognito.VerifyUserAttributeAsync(request);
        }
    }
}
