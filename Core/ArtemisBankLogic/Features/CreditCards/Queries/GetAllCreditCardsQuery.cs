
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using MediatR;

namespace Core.Application.Features.CreditCards.Queries.GetAllCreditCards
{
    public class GetAllCreditCardsQuery : IRequest<ResponseDto<IReadOnlyList<CreditCardViewModel>>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Status { get; set; }
        public string? Identification { get; set; }
    }

    public class GetAllCreditCardsQueryHandler : IRequestHandler<GetAllCreditCardsQuery, ResponseDto<IReadOnlyList<CreditCardViewModel>>>
    {
        private readonly ICreditCardService _creditCardService;
        public GetAllCreditCardsQueryHandler(ICreditCardService creditCardService) => _creditCardService = creditCardService;

        public async Task<ResponseDto<IReadOnlyList<CreditCardViewModel>>> Handle(GetAllCreditCardsQuery request, CancellationToken cancellationToken)
        {
            return await _creditCardService.GetAllAsync(request.Status, request.Identification);
        }
    }
}
