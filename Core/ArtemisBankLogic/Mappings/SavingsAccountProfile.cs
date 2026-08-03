using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using AutoMapper;
using Core.Application.DTOs.SavingsAccounts;
using Core.Domain.Entities;

namespace Core.Application.Mappings
{
    public class SavingsAccountProfile : Profile
    {
        public SavingsAccountProfile()
        {
            // Entidad -> Read DTO
            CreateMap<SavingsAccount, SavingsAccountReadDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore()) // Se llena en el servicio
                .ForMember(dest => dest.Identification, opt => opt.Ignore()); // Se llena en el servicio

            // ViewModels (Input) -> Write DTOs
            CreateMap<SavingsAccountSaveViewModel, SavingsAccountWriteDto>();

            // Read DTOs -> ViewModels (Para la UI)
            CreateMap<SavingsAccountReadDto, SavingsAccountViewModel>();
        }
    }
}