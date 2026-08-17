using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.LoanVM;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ICashierLoanPaymentService
    {
        Task<(bool HasError, string ErrorMessage, CashierLoanPaymentConfirmViewModel? Data)> ValidateLoanPaymentAsync(CashierLoanPaymentViewModel vm);
        Task<ResponseDto> ProcessLoanPaymentAsync(CashierLoanPaymentConfirmViewModel vm, string cashierId);
    }
}