using ArtemisBankLogic.DTOs.CreditCard;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using MediatR;

namespace Core.Application.Features.CreditCards.Queries.GetCreditCardDetails
{
    public class GetCreditCardDetailsQuery : IRequest<ResponseDto<CreditCardDetailsReadDto>>
    {
        public Guid Id { get; set; }
    }

    public class GetCreditCardDetailsQueryHandler : IRequestHandler<GetCreditCardDetailsQuery, ResponseDto<CreditCardDetailsReadDto>>
    {
        private readonly ICreditCardService _creditCardService;
        public GetCreditCardDetailsQueryHandler(ICreditCardService creditCardService) => _creditCardService = creditCardService;

        public async Task<ResponseDto<CreditCardDetailsReadDto>> Handle(GetCreditCardDetailsQuery request, CancellationToken cancellationToken)
        {
            return await _creditCardService.GetDetailsByIdAsync(request.Id);
        }
    }
}
