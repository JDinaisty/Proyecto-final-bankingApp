using Application.DTOs.User;
using ArtemisBankLogic.DTOs.General;
using Core.Application.Interfaces.Identiti;
using MediatR;

namespace Core.Application.Features.Account.Commands.ForgotPassword
{
    public class ForgotPasswordCommand : IRequest<ResponseDto>
    {
        public string UserName { get; set; } = string.Empty;
        public string Origin { get; set; } = string.Empty;
    }

    public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, ResponseDto>
    {
        private readonly ICredentialRecoveryService _credentialRecoveryService;
        public ForgotPasswordCommandHandler(ICredentialRecoveryService credentialRecoveryService) => _credentialRecoveryService = credentialRecoveryService;

        public async Task<ResponseDto> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
        {
            var dto = new ForgotPasswordRequestDto { UserName = request.UserName, origin = request.Origin };
            return await _credentialRecoveryService.ForgotPasswordAsync(dto);
        }
    }
}