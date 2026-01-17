using Microsoft.AspNetCore.Hosting;

namespace Vchats_BE.Mapping
{
    public class DefaultAvatar
    {
        private readonly string _defaultAvatarPath;

        public DefaultAvatar(IWebHostEnvironment env)
        {
            _defaultAvatarPath = Path.Combine(env.WebRootPath, "default-avatar.jpg");
        }

        public string GetDefaultAvatarBase64()
        {
            var bytes = File.ReadAllBytes(_defaultAvatarPath);
            var base64 = Convert.ToBase64String(bytes);
            return $"data:image/jpeg;base64,{base64}";
        }

        // Trả về dạng byte[]
        public byte[] GetDefaultAvatarBytes()
        {
            return File.ReadAllBytes(_defaultAvatarPath);
        }

        public string ConvertBytesToDataUrl(byte[]? imgBytes)
        {
            if (imgBytes == null || imgBytes.Length == 0)
                return GetDefaultAvatarBase64();

            var base64 = Convert.ToBase64String(imgBytes);
            return $"data:image/jpeg;base64,{base64}";
        }
    }
}
