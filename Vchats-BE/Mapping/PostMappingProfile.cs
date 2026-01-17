using AutoMapper;
using Vchats_BE.Models;
using Vchats_BE.ViewModels;

namespace Vchats_BE.Mapping
{
    public class PostMappingProfile : Profile
    {
        public PostMappingProfile()
        {
            CreateMap<Posts, PostViewModel>()
                .ForMember(dest => dest.MediaUrls,
                    opt => opt.MapFrom(src =>
                        !string.IsNullOrEmpty(src.MediaUrl)
                            ? src.MediaUrl.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
                            : new List<string>()))
                .ForMember(dest => dest.CreatedAt,
                    opt => opt.MapFrom(src => DateTimeOffset.FromUnixTimeSeconds(src.CreatedAt).DateTime))
                .ForMember(dest => dest.UserName, opt => opt.Ignore())
                .ForMember(dest => dest.UserAvatar, opt => opt.Ignore());
        }
    }
}