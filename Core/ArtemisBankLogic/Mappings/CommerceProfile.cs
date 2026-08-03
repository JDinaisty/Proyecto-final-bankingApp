using ArtemisBankLogic.DTOs.Commerce;
using AutoMapper;
using Core.Domain.Entities;

namespace Core.Application.Mappings
{
    public class CommerceProfile : Profile
    {
        public CommerceProfile()
        {
            // Entidad -> Read DTO (Los comercios son mayormente manejados por la Web API, así que no suelen usar ViewModels)
            CreateMap<Commerce, CommerceReadDto>()
                .ForMember(dest => dest.HasAssociatedUser, opt => opt.MapFrom(src => !string.IsNullOrEmpty(src.ApplicationUserId.ToString())));

            CreateMap<Commerce, CommerceDetailsReadDto>()
                .ForMember(dest => dest.AssociatedUser, opt => opt.Ignore()); // Se llena en el servicio consultando Identity

            // Write DTOs -> Entidad (Si se mapea directamente en la capa de API/Service)
            // CreateMap<CommerceWriteDto, Commerce>(); 
        }
    }
}