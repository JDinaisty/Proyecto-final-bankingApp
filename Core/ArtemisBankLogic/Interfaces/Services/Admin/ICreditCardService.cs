using ArtemisBankLogic.DTOs.CreditCard;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.CreditCardVM;

namespace ArtemisBankLogic.Interfaces.Services.Admin
{
    public interface ICreditCardService
    {
        Task<ResponseDto> CancelAsync(Guid id);
        Task<ResponseDto<CreditCardSaveViewModel>> CreateAsync(CreditCardSaveViewModel vm, string adminUserId);
        Task<ResponseDto<IReadOnlyList<CreditCardViewModel>>> GetAllAsync(string? statusFilter = null, string? identificationFilter = null);
        Task<ResponseDto<CreditCardDetailsReadDto>> GetDetailsByIdAsync(Guid id);
        Task<ResponseDto> UpdateLimitAsync(Guid id, CreditCardUpdateLimitViewModel vm);
    }
}