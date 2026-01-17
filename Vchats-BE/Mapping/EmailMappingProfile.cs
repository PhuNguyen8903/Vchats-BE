// Vchats_BE/Mapping/EmailMappingProfile.cs
using AutoMapper;
using System.Net.Mail;
using Vchats_BE.Models;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Mapping
{
    public class EmailMappingProfile : Profile
    {
        public EmailMappingProfile()
        {
            CreateMap<UpdateEmailRequest, User>()
                .ForMember(dest => dest.Email,
                    opt => opt.MapFrom(src => ValidateAndNormalizeEmail(src.NewEmail)))
                .ForMember(dest => dest.EmailVerified, opt => opt.MapFrom(src => true));
        }

        private string ValidateAndNormalizeEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException("Email cannot be empty");
            }

            // Trim và lowercase
            email = email.Trim().ToLower();

            // Validate format
            try
            {
                var mailAddress = new MailAddress(email);
                if (mailAddress.Address != email)
                {
                    throw new ArgumentException("Invalid email format");
                }
                return email;
            }
            catch (FormatException)
            {
                throw new ArgumentException($"Invalid email format: {email}");
            }
        }
    }
}