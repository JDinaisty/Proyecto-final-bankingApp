using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.SavingsAccountVM;
using System;
using System.Threading.Tasks;

namespace ArtemisBankLogic.Interfaces.Services.Admin
{
    public interface ISavingsAccountService
    {
        Task<ResponseDto<IReadOnlyList<SavingsAccountViewModel>>> GetAllAsync(string? statusFilter = null, string? typeFilter = null, string? identificationFilter = null);
        Task<ResponseDto> AssignSecondaryAccountAsync(SavingsAccountSaveViewModel vm, string adminUserName);
        Task<ResponseDto> CancelAccountAsync(Guid accountId);
    }
}