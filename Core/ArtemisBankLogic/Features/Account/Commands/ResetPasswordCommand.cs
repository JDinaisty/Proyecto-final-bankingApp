using Application.DTOs.User;
using ArtemisBankLogic.DTOs.General;
using Core.Application.Interfaces.Identiti;
using MediatR;

namespace Core.Application.Features.Account.Commands.ResetPassword
{
    public class ResetPasswordCommand : IRequest<ResponseDto>
    {
        public string UserName { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, ResponseDto>
    {
        private readonly ICredentialRecoveryService _credentialRecoveryService;
        public ResetPasswordCommandHandler(ICredentialRecoveryService credentialRecoveryService) => _credentialRecoveryService = credentialRecoveryService;

        public async Task<ResponseDto> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
        {
            if (request.Password != request.ConfirmPassword)
                return new ResponseDto { HasError = true, Error = "Las contraseñas no coinciden." };

            var dto = new ResetPasswordRequestDto
            {
                UserId = request.UserName,
                token = request.Token,
                NewPassword = request.Password
            };
            return await _credentialRecoveryService.ResetPasswordAsync(dto);
        }
    }
}