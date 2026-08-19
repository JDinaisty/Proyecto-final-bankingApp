using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using MediatR;

namespace Core.Application.Features.Users.Commands.ToggleUserStatus
{
    public class ToggleUserStatusCommand : IRequest<ResponseDto>
    {
        public string Id { get; set; } = string.Empty;
        public bool Status { get; set; } // Opcional, dependiendo de si obligas a enviar true/false
    }

    public class ToggleUserStatusCommandHandler : IRequestHandler<ToggleUserStatusCommand, ResponseDto>
    {
        private readonly IUserService _userService;
        public ToggleUserStatusCommandHandler(IUserService userService) => _userService = userService;

        public async Task<ResponseDto> Handle(ToggleUserStatusCommand request, CancellationToken cancellationToken)
        {
            return await _userService.ToggleUserStatusAsync(request.Id);
        }
    }
}
