using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.ClientTransactionVM;

namespace Core.Application.Interfaces.Services
{
    public interface ICashAdvanceService
    {
        Task<ResponseDto> ProcessCashAdvanceAsync(CashAdvanceViewModel vm, string clientId);
    }
}