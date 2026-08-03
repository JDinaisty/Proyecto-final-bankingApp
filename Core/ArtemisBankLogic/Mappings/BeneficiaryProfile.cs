using ArtemisBankLogic.DTOs.Beneficiary;
using ArtemisBankLogic.ViewModels.BeneficiaryVM;
using AutoMapper;
using Core.Application.DTOs.Beneficiaries;
using Core.Domain.Entities;

namespace Core.Application.Mappings
{
    public class BeneficiaryProfile : Profile
    {
        public BeneficiaryProfile()
        {
            // Entidad -> Read DTO
            CreateMap<Beneficiary, BeneficiaryReadDto>();

            // ViewModels (Input) -> Write DTOs
            CreateMap<BeneficiarySaveViewModel, BeneficiaryWriteDto>();

            // Read DTOs -> ViewModels (Para la UI)
            CreateMap<BeneficiaryReadDto, BeneficiaryViewModel>();
        }
    }
}