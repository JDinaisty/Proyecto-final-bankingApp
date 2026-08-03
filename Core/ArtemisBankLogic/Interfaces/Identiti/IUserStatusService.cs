using ArtemisBankLogic.DTOs.General;

namespace Core.Application.Interfaces.Identiti
{
    // Responsable del estado activo/inactivo de la cuenta
    public interface IUserStatusService
    {
        Task<ResponseDto> ConfrimAccountAsync(string userId, string token);
        Task<ResponseDto> DesactivateAsync(Guid id);
        Task<ResponseDto> ActivateAsync(Guid id);
        Task ResendActivationEmailAsync(string userName, string origin);
    }
}
