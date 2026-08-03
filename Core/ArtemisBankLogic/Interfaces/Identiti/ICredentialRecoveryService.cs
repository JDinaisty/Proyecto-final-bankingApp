using Application.DTOs.User;
using ArtemisBankLogic.DTOs.General;

namespace Core.Application.Interfaces.Identiti
{
    // Responsable de la seguridad y credenciales
    public interface ICredentialRecoveryService
    {
        Task<ResponseDto> ChangePasswordAsync(ChangePasswordDto dto);
        Task<ResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto requestDto);
        Task<ResponseDto> ResetPasswordAsync(ResetPasswordRequestDto requestDto);
    }
}
