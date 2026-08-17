using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.LoanVM;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ILoanService
    {
        Task<ResponseDto> AssignLoanAsync(LoanSaveViewModel vm, string adminUserName);
        Task<ResponseDto> UpdateInterestRateAsync(Guid loanId, decimal newRate);
    }
}