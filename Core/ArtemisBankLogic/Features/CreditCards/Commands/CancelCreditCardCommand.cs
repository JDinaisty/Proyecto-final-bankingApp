using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using MediatR;

namespace Core.Application.Features.CreditCards.Commands.CancelCreditCard
{
    public class CancelCreditCardCommand : IRequest<ResponseDto>
    {
        public Guid Id { get; set; }
    }

    public class CancelCreditCardCommandHandler : IRequestHandler<CancelCreditCardCommand, ResponseDto>
    {
        private readonly ICreditCardService _creditCardService;
        public CancelCreditCardCommandHandler(ICreditCardService creditCardService) => _creditCardService = creditCardService;

        public async Task<ResponseDto> Handle(CancelCreditCardCommand request, CancellationToken cancellationToken)
        {
            return await _creditCardService.CancelAsync(request.Id);
        }
    }
}