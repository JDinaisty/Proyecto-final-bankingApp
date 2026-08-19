using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using MediatR;

namespace Core.Application.Features.CreditCards.Commands.UpdateCreditCardLimit
{
    public class UpdateCreditCardLimitCommand : IRequest<ResponseDto>
    {
        public Guid Id { get; set; }
        public decimal CreditLimit { get; set; }
    }

    public class UpdateCreditCardLimitCommandHandler : IRequestHandler<UpdateCreditCardLimitCommand, ResponseDto>
    {
        private readonly ICreditCardService _creditCardService;
        public UpdateCreditCardLimitCommandHandler(ICreditCardService creditCardService) => _creditCardService = creditCardService;

        public async Task<ResponseDto> Handle(UpdateCreditCardLimitCommand request, CancellationToken cancellationToken)
        {
            var vm = new CreditCardUpdateLimitViewModel { Id = request.Id, CreditLimit = request.CreditLimit };
            return await _creditCardService.UpdateLimitAsync(request.Id, vm);
        }
    }
}