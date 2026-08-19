using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using MediatR;

namespace Core.Application.Features.Commerces.Commands.ToggleCommerceStatus
{
    public class ToggleCommerceStatusCommand : IRequest<ResponseDto>
    {
        public string Id { get; set; }
        public bool Status { get; set; }
    }

    public class ToggleCommerceStatusCommandHandler : IRequestHandler<ToggleCommerceStatusCommand, ResponseDto>
    {
        private readonly ICommerceService _commerceService;
        public ToggleCommerceStatusCommandHandler(ICommerceService commerceService) => _commerceService = commerceService;

        public async Task<ResponseDto> Handle(ToggleCommerceStatusCommand request, CancellationToken cancellationToken)
        {
            return await _commerceService.ToggleStatusAsync(request.Id, request.Status);
        }
    }
}