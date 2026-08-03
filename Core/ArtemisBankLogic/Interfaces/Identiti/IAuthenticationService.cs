using Application.DTOs.User;
using ArtemisBankLogic.DTOs.General;

namespace Core.Application.Interfaces.Identiti
{
    // Responsable del ciclo de vida de la sesión
    public interface IAuthenticationService
    {
        Task<ResponseDto> AutenticateAsync(LoginDto loginDto);
        Task SingOutAsync();
    }
}
