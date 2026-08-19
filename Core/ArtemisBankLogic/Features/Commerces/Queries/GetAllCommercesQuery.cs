using ArtemisBankLogic.DTOs.Commerce;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services;
using MediatR;

namespace Core.Application.Features.Commerces.Queries.GetAllCommerces
{
    public class GetAllCommercesQuery : IRequest<ResponseDto<IReadOnlyList<CommerceDto>>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Status { get; set; }
    }

    public class GetAllCommercesQueryHandler : IRequestHandler<GetAllCommercesQuery, ResponseDto<IReadOnlyList<CommerceDto>>>
    {
        private readonly ICommerceService _commerceService;
        public GetAllCommercesQueryHandler(ICommerceService commerceService) => _commerceService = commerceService;

        public async Task<ResponseDto<IReadOnlyList<CommerceDto>>> Handle(GetAllCommercesQuery request, CancellationToken cancellationToken)
        {
            return await _commerceService.GetAllAsync(request.Status);
        }
    }
}