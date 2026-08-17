using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;

namespace ArtemisBankLogic.Interfaces.Services.Casher
{
    public interface ICashierDepositService
    {
        Task<(bool HasError, string ErrorMessage, DepositConfirmViewModel? Data)> ValidateDepositAsync(DepositViewModel vm);
        Task<ResponseDto> ProcessDepositAsync(DepositConfirmViewModel vm, string cashierId);
    }
}