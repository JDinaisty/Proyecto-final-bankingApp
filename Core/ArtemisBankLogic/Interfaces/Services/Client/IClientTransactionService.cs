using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;
using System;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Interfaces.Services.Client
{
    public interface IClientTransactionService
    {
        Task<ResponseDto> ExpressTransferAsync(TransactionExpressViewModel vm, Guid clientId);
        Task<ResponseDto> PayCreditCardAsync(CreditCardPaymentViewModel vm, Guid clientId);
        Task<ResponseDto> PayLoanAsync(LoanPaymentViewModel vm, Guid clientId);
        Task<ResponseDto> BeneficiaryTransferAsync(BeneficiaryTransactionViewModel vm, Guid clientId);

        // Metodos para validaciones previas a la confirmación
        Task<ResponseDto> ValidateExpressTransferAsync(TransactionExpressViewModel vm, Guid clientId);
        Task<ResponseDto> ValidateBeneficiaryTransferAsync(BeneficiaryTransactionViewModel vm, Guid clientId);

        Task<ResponseDto> ValidateOwnTransferAsync(TransferViewModel vm, Guid clientId);
        Task<ResponseDto> OwnTransferAsync(TransferViewModel vm, Guid clientId);
    }
}