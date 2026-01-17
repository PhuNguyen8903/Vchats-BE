using Amazon.CognitoIdentityProvider.Model;
using System.Security.Claims;
using Vchats_BE.Models;
using Vchats_BE.ViewModels;

namespace Vchats_BE.IService
{
    public interface Iuserservice
    {
        //Task<User?> syncUser(User user);
        Task<SignUpResponse> signUpRequest(User user);
        Task<InitiateAuthResponse> signIn(string username, string password);
        Task<ConfirmSignUpResponse> confirmUser(string username, string code);
        Task<ResendConfirmationCodeResponse> ResendCode(string username);
        Task<ChangePasswordResponse> ChangePasswordAsync(string oldpassword, string newpassword, string accesstoken);
        Task<GlobalSignOutResponse> Signout(string accessToken);
        Task<GetUserDTO> GetcurrentUser(string cognitoSub);
        Task<bool>UppdateAvatar(string cognitoSub,IFormFile file);
        Task<int> Countuser();
        Task<bool> UpdateEmail(string cognitoSub, string newEmail);
        Task SendEmailVerificationCode(string accessToken, string newEmail);
        Task VerifyEmailAttribute(string accessToken, string code);
    }
}
