using ArtemisBankLogic.DTOs.Transaction;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using ArtemisBankLogic.ViewModels.LoanVM;
using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using AutoMapper;
using Core.Domain.Entities;

namespace Core.Application.Mappings
{
    public class TransactionProfile : Profile
    {
        public TransactionProfile()
        {
            // Entidad -> Read DTO
            CreateMap<Transaction, TransactionReadDto>()
                .ForMember(dest => dest.Date, opt => opt.MapFrom(src => src.TransactionDate));

            // ViewModels (Input - Clientes) -> Write DTOs
            CreateMap<TransactionExpressViewModel, TransferWriteDto>();
            CreateMap<BeneficiaryTransactionViewModel, TransferWriteDto>();
            CreateMap<TransferViewModel, TransferWriteDto>();
            CreateMap<CreditCardPaymentViewModel, CreditCardPaymentWriteDto>();
            CreateMap<LoanPaymentViewModel, LoanPaymentWriteDto>();
            CreateMap<CashAdvanceViewModel, CashAdvanceWriteDto>();

            // ViewModels (Input - Cajeros) -> Write DTOs
            CreateMap<DepositViewModel, DepositWriteDto>();
            CreateMap<WithdrawalViewModel, WithdrawalWriteDto>();
            CreateMap<CashierCreditCardPaymentViewModel, CreditCardPaymentWriteDto>();
            CreateMap<CashierLoanPaymentViewModel, LoanPaymentWriteDto>();
            CreateMap<CashierThirdPartyTransferViewModel, TransferWriteDto>();

            // Read DTOs -> ViewModels (Para la UI de historial)
            CreateMap<TransactionReadDto, TransactionHistoryViewModel>();
        }
    }
}