using Application.DTOs.User;
using ArtemisBankLogic.ViewModels.UserVM;
using AutoMapper;
using Core.Application.DTOs.User;

namespace Core.Application.Mappings
{
    public class UserProfile : Profile
    {
        public UserProfile()
        {
            // ViewModels (Input) -> Write DTOs
            CreateMap<UserSaveViewModel, UserWriteDto>();
            CreateMap<UserSaveViewModel, UserUpdateWriteDto>();

            // Read DTOs -> ViewModels (Para la UI)
            CreateMap<UserReadDto, UserViewModel>();

            // Mapeo inverso para cargar datos en el formulario de edición
            CreateMap<UserReadDto, UserSaveViewModel>()
                .ForMember(dest => dest.Password, opt => opt.Ignore())
                .ForMember(dest => dest.ConfirmPassword, opt => opt.Ignore())
                .ForMember(dest => dest.InitialAmount, opt => opt.Ignore())
                .ForMember(dest => dest.AdditionalAmount, opt => opt.Ignore());
        }
    }
}