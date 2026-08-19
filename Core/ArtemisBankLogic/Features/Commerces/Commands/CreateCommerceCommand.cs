using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using MediatR;

namespace Core.Application.Features.Commerces.Commands.CreateCommerce
{
    public class CreateCommerceCommand : IRequest<ResponseDto<CommerceDto>>
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Rnc { get; set; } = string.Empty;
    }

    public class CreateCommerceCommandHandler : IRequestHandler<CreateCommerceCommand, ResponseDto<CommerceDto>>
    {
        private readonly ICommerceService _commerceService;
        public CreateCommerceCommandHandler(ICommerceService commerceService) => _commerceService = commerceService;

        public async Task<ResponseDto<CommerceDto>> Handle(CreateCommerceCommand request, CancellationToken cancellationToken)
        {
            var dto = new CommerceWriteDto
            {
                Name = request.Name,
                Description = request.Description,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                RNC = request.Rnc
            };
            return await _commerceService.CreateAsync(dto);
        }
    }
}