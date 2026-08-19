using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using MediatR;


namespace Core.Application.Features.Commerces.Queries.GetCommerceById
{
    public class GetCommerceByIdQuery : IRequest<ResponseDto<CommerceDto>>
    {
        public string Id { get; set; }
    }

    public class GetCommerceByIdQueryHandler : IRequestHandler<GetCommerceByIdQuery, ResponseDto<CommerceDto>>
    {
        private readonly ICommerceService _commerceService;
        public GetCommerceByIdQueryHandler(ICommerceService commerceService) => _commerceService = commerceService;

        public async Task<ResponseDto<CommerceDto>> Handle(GetCommerceByIdQuery request, CancellationToken cancellationToken)
        {
            return await _commerceService.GetByIdAsync(request.Id);
        }
    }
}
