using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.CashierTransactionVM;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ICashierThirdPartyTransferService
    {
        Task<(bool HasError, string ErrorMessage, CashierThirdPartyTransferConfirmViewModel? Data)> ValidateThirdPartyTransferAsync(CashierThirdPartyTransferViewModel vm);
        Task<ResponseDto> ProcessThirdPartyTransferAsync(CashierThirdPartyTransferConfirmViewModel vm, string cashierId);
    }
}