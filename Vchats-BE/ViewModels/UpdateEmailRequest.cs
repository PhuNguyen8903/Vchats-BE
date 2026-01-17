using System.ComponentModel.DataAnnotations;

namespace Vchats_BE.ViewModels
{
    public class UpdateEmailRequest
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string NewEmail { get; set; }
    }

    public class VerifyAttributeRequest
    {
        public string Code { get; set; }
    }
}
