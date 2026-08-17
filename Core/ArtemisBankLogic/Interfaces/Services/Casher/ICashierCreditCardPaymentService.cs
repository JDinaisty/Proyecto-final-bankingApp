using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ICashierCreditCardPaymentService
    {
        Task<(bool HasError, string ErrorMessage, CashierCreditCardPaymentConfirmViewModel? Data)> ValidateCreditCardPaymentAsync(CashierCreditCardPaymentViewModel vm);
        Task<ResponseDto> ProcessCreditCardPaymentAsync(CashierCreditCardPaymentConfirmViewModel vm, string cashierId);
    }
}