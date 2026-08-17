using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.BeneficiaryVM;

namespace ArtemisBankLogic.Interfaces.Services.Client
{
    public interface IBeneficiaryService
    {
        Task<ResponseDto<BeneficiaryViewModel>> CreateAsync(BeneficiarySaveViewModel vm, string clientId);
        Task<ResponseDto> DeleteAsync(Guid id, string clientId);
        Task<ResponseDto<IReadOnlyList<BeneficiaryViewModel>>> GetAllByClientIdAsync(string clientId);
    }
}