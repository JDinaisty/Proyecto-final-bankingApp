using ArtemisBankLogic.DTOs.Loan;
using ArtemisBankLogic.ViewModels.LoanVM;
using AutoMapper;
using Core.Application.DTOs.Loans;
using Core.Domain.Entities;

namespace Core.Application.Mappings
{
    public class LoanProfile : Profile
    {
        public LoanProfile()
        {
            // Entidad -> Read DTO
            CreateMap<Loan, LoanReadDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore())
                .ForMember(dest => dest.MonthlyInstallment, opt => opt.Ignore()) // Calculado en servicio
                .ForMember(dest => dest.TotalInstallments, opt => opt.MapFrom(src => src.AmortizationQuotas.Count))
                .ForMember(dest => dest.PaidInstallments, opt => opt.MapFrom(src => src.AmortizationQuotas.Count(q => q.PaymentStatus == "Pagada")))
                .ForMember(dest => dest.ClientPaymentStatus, opt => opt.Ignore()); // Lógica: "Al día" o "En mora"

            CreateMap<Loan, LoanDetailsReadDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore())
                .ForMember(dest => dest.MonthlyInstallment, opt => opt.Ignore())
                .ForMember(dest => dest.ClientPaymentStatus, opt => opt.Ignore())
                .ForMember(dest => dest.Amortization, opt => opt.MapFrom(src => src.AmortizationQuotas));

            CreateMap<AmortizationQuota, AmortizationQuotaReadDto>();

            // ViewModels (Input) -> Write DTOs
            CreateMap<LoanSaveViewModel, LoanWriteDto>();
            CreateMap<LoanUpdateRateViewModel, LoanUpdateRateWriteDto>();

            // Read DTOs -> ViewModels (Para la UI)
            CreateMap<LoanReadDto, LoanViewModel>();
            CreateMap<AmortizationQuotaReadDto, AmortizationQuotaViewModel>();
        }
    }
}