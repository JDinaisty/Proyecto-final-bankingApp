using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.CreditCardVM;
using MediatR;

namespace Core.Application.Features.CreditCards.Commands.CreateCreditCard
{
    public class CreateCreditCardCommand : IRequest<ResponseDto<CreditCardSaveViewModel>>
    {
        public string ClientId { get; set; } = string.Empty;
        public decimal CreditLimit { get; set; }
    }

    public class CreateCreditCardCommandHandler : IRequestHandler<CreateCreditCardCommand, ResponseDto<CreditCardSaveViewModel>>
    {
        private readonly ICreditCardService _creditCardService;
        public CreateCreditCardCommandHandler(ICreditCardService creditCardService) => _creditCardService = creditCardService;

        public async Task<ResponseDto<CreditCardSaveViewModel>> Handle(CreateCreditCardCommand request, CancellationToken cancellationToken)
        {
            var vm = new CreditCardSaveViewModel
            {
                ClientId = Guid.Parse(request.ClientId),
                CreditLimit = request.CreditLimit
            };
            return await _creditCardService.CreateAsync(vm, "API-Admin"); // "API-Admin" sería el adminId
        }
    }
}