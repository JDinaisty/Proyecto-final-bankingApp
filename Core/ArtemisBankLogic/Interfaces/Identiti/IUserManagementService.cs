using Application.DTOs.User;
using ArtemisBankLogic.DTOs.General;

namespace Core.Application.Interfaces.Identiti
{
    // Responsable de la creación y modificación de cuentas
    public interface IUserManagementService
    {
        Task<ResponseDto> RegisterUserAsync(UserWriteDto saveDto, string origin);
        Task<ResponseDto> UpdateUserAsync(UserUpdateWriteDto saveDto, string origin);
        Task<ResponseDto> DeleteAsync(Guid id);
    }
}
