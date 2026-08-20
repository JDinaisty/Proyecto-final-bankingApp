using ArtemisBankLogic.DTOs.General;
using Core.Application.Interfaces.Identiti;
using MediatR;

namespace Core.Application.Features.Account.Commands.ConfirmAccount
{
    public class ConfirmAccountCommand : IRequest<ResponseDto>
    {
        public string userName { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
    }

    public class ConfirmAccountCommandHandler : IRequestHandler<ConfirmAccountCommand, ResponseDto>
    {
        private readonly IUserStatusService _userStatusService;
        public ConfirmAccountCommandHandler(IUserStatusService userStatusService) => _userStatusService = userStatusService;

        public async Task<ResponseDto> Handle(ConfirmAccountCommand request, CancellationToken cancellationToken)
        {
            // NOTA: ConfrimAccountAsync de tu servicio actual pide UserId y Token.
            // Si en la API solo envías el Token, deberás extraer el UserId aquí o pasarlo como "dummy" temporal
            // Ejemplo asumiendo que tu servicio fue ajustado o lo extraes:
            return await _userStatusService.ConfrimAccountAsync(request.userName, request.Token);
        }
    }
}