using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ICashierWithdrawalService
    {
        Task<(bool HasError, string ErrorMessage, WithdrawalConfirmViewModel? Data)> ValidateWithdrawalAsync(WithdrawalViewModel vm);
        Task<ResponseDto> ProcessWithdrawalAsync(WithdrawalConfirmViewModel vm, string cashierId);
    }
}