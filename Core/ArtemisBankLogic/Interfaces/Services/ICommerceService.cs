using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.Interfaces.Services
{
    public interface ICommerceService
    {
        Task<ResponseDto<IReadOnlyList<CommerceDto>>> GetAllAsync(string? status);
        Task<ResponseDto<CommerceDto>> GetByIdAsync(string id);
        Task<ResponseDto<CommerceDto>> CreateAsync(CommerceWriteDto dto);
        Task<ResponseDto> UpdateAsync(string id, CommerceWriteDto dto);
        Task<ResponseDto> ToggleStatusAsync(string id, bool status);
    }
}
