using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;

namespace ArtemisBankLogic.Interfaces.Services.Client
{
    public interface ICashAdvanceService
    {
        Task<ResponseDto> ProcessCashAdvanceAsync(CashAdvanceViewModel vm, string clientId);
    }
}