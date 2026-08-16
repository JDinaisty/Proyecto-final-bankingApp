using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ICashierTransactionService
    {
        Task<(bool HasError, string ErrorMessage, DepositConfirmViewModel? Data)> ValidateDepositAsync(DepositViewModel vm);
        Task<ResponseDto> ProcessDepositAsync(DepositConfirmViewModel vm, string cashierId);
    }
}