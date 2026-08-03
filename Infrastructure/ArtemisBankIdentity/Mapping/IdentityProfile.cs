using Application.DTOs.User;
using ArtemisBankLogic.DTOs.User;
using AutoMapper;
using Core.Application.DTOs.User;
using Identity.Entities;

namespace Infrastructure.Identity.Mappings
{
    public class IdentityProfile : Profile
    {
        public IdentityProfile()
        {
            // 1. Entidad de Identity -> DTO Puro de Lectura (Usando el constructor del record)
            CreateMap<ApplicationUser, UserReadDto>()
                .ConstructUsing((src, ctx) => new UserReadDto(
                    Guid.Parse(src.Id),
                    src.UserName,
                    src.FirstName,
                    src.LastName,
                    src.Identification,
                    src.Email,
                    ctx.Items.ContainsKey("Role") ? ctx.Items["Role"].ToString() : "Sin Rol",
                    src.IsActiveAccount, // Mapea directamente IsActiveAccount al parámetro 'isActive'
                    src.CreatedAt
                ))
                // Esta línea asegura que la propiedad 'IsActive' se entienda correctamente si realizas proyecciones LinQ (.ProjectTo)
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => src.IsActiveAccount));

            // 2. Write DTOs -> Entidad de Identity (Permanece igual)
            CreateMap<UserWriteDto, ApplicationUser>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.IsActiveAccount, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());

            CreateMap<UserUpdateWriteDto, ApplicationUser>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Role, opt => opt.Ignore())
                .ForMember(dest => dest.IsActiveAccount, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null && !string.IsNullOrEmpty(srcMember.ToString())));

            CreateMap<UserCommerceWriteDto, ApplicationUser>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Role, opt => opt.MapFrom(src => "Comercio"))
                .ForMember(dest => dest.IsActiveAccount, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());
        }
    }
}
