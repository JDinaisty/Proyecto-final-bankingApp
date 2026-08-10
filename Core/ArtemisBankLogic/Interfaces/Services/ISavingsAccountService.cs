using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using System;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ISavingsAccountService
    {
        Task<ResponseDto> AssignSecondaryAccountAsync(SavingsAccountSaveViewModel vm, string adminUserName);
        Task<ResponseDto> CancelAccountAsync(Guid accountId);
    }
}