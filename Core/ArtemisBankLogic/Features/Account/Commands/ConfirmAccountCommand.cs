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
            return await _userStatusService.ConfrimAccountAsync(request.userName, request.Token);
        }
    }
}