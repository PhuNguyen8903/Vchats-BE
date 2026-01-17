using System.ComponentModel.DataAnnotations;

namespace Vchats_BE.ViewModels
{
    public class CreatePostViewModel
    {
        [MaxLength(5000, ErrorMessage = "Nội dung không được quá 5000 ký tự")]
        public string? Content { get; set; }

        [MaxLength(10, ErrorMessage = "Chỉ được upload tối đa 10 hình")]
        public List<IFormFile>? Images { get; set; }
    }
}