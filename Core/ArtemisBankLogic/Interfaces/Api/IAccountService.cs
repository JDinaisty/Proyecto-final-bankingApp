using ArtemisBankLogic.DTOs.Api;
using ArtemisBankLogic.DTOs.General;
using System.Threading.Tasks;

namespace Core.Application.Interfaces.Identity
{
    public interface IAccountService
    {
        Task<ResponseDto<object>> AuthenticateAsync(AuthenticationRequest request);
        Task<ResponseDto> ConfirmAccountAsync(string token);
        Task<ResponseDto> ForgotPasswordAsync(string userName, string origin);
        Task<ResponseDto> ResetPasswordAsync(ResetPasswordRequest request);
    }
}