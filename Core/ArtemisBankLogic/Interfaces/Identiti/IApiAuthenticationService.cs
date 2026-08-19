using ArtemisBankLogic.DTOs.Api;
using ArtemisBankLogic.DTOs.General;

namespace ArtemisBankLogic.Interfaces.Identiti
{
    public interface IApiAuthenticationService
    {
        Task<ResponseDto<object>> AuthenticateApiAsync(AuthenticationRequest request);
    }
}
