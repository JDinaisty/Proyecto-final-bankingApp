using ArtemisBankLogic.DTOs.Api;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Identiti;
using MediatR;

namespace Core.Application.Features.Account.Commands.Authenticate
{
    public class AuthenticateCommand : IRequest<ResponseDto<object>>
    {
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class AuthenticateCommandHandler : IRequestHandler<AuthenticateCommand, ResponseDto<object>>
    {
        private readonly IApiAuthenticationService _apiAuthService;
        public AuthenticateCommandHandler(IApiAuthenticationService apiAuthService) => _apiAuthService = apiAuthService;

        public async Task<ResponseDto<object>> Handle(AuthenticateCommand request, CancellationToken cancellationToken)
        {
            var authReq = new AuthenticationRequest { UserName = request.UserName, Password = request.Password };
            return await _apiAuthService.AuthenticateApiAsync(authReq);
        }
    }
}