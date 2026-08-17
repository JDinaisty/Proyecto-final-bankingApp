using ArtemisBankLogic.DTOs.CreditCard;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using AutoMapper;
using Core.Domain.Entities;

namespace Core.Application.Mappings
{
    public class CreditCardProfile : Profile
    {
        public CreditCardProfile()
        {
            // Entidad -> Read DTO
            CreateMap<CreditCard, CreditCardReadDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore())
                .ForMember(dest => dest.MaskedCardNumber, opt => opt.MapFrom(src => $"************{src.CardNumber.Substring(src.CardNumber.Length - 4)}"))
                .ForMember(dest => dest.LastFourDigits, opt => opt.MapFrom(src => src.CardNumber.Substring(src.CardNumber.Length - 4)))
                .ForMember(dest => dest.AvailableCredit, opt => opt.MapFrom(src => src.CreditLimit - src.CurrentDebt));

            CreateMap<CreditCard, CreditCardDetailsReadDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore())
                .ForMember(dest => dest.MaskedCardNumber, opt => opt.MapFrom(src => $"************{src.CardNumber.Substring(src.CardNumber.Length - 4)}"))
                .ForMember(dest => dest.LastFourDigits, opt => opt.MapFrom(src => src.CardNumber.Substring(src.CardNumber.Length - 4)))
                .ForMember(dest => dest.AvailableCredit, opt => opt.MapFrom(src => src.CreditLimit - src.CurrentDebt));

            CreateMap<Consumption, ConsumptionReadDto>();

            // ViewModels (Input) -> Write DTOs
            CreateMap<CreditCardSaveViewModel, CreditCardWriteDto>();
            CreateMap<CreditCardUpdateLimitViewModel, CreditCardUpdateLimitWriteDto>();

            // Read DTOs -> ViewModels (Para la UI)
            CreateMap<CreditCardReadDto, CreditCardViewModel>();
            CreateMap<ConsumptionReadDto, ConsumptionViewModel>();
        }
    }
}
