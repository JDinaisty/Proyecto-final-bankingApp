using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using MediatR;

namespace Core.Application.Features.Commerces.Commands.UpdateCommerce
{
    public class UpdateCommerceCommand : IRequest<ResponseDto>
    {
        public string Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Rnc { get; set; } = string.Empty;
    }

    public class UpdateCommerceCommandHandler : IRequestHandler<UpdateCommerceCommand, ResponseDto>
    {
        private readonly ICommerceService _commerceService;
        public UpdateCommerceCommandHandler(ICommerceService commerceService) => _commerceService = commerceService;

        public async Task<ResponseDto> Handle(UpdateCommerceCommand request, CancellationToken cancellationToken)
        {
            var dto = new CommerceWriteDto
            {
                Name = request.Name,
                Description = request.Description,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                RNC = request.Rnc
            };
            return await _commerceService.UpdateAsync(request.Id, dto);
        }
    }
}