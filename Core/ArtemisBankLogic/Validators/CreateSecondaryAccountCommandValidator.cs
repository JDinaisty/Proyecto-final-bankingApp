using FluentValidation;
using ArtemisBankLogic.Features.SavingsAccounts.Commands;

namespace ArtemisBankLogic.Validators
{
    public class CreateSecondaryAccountCommandValidator : AbstractValidator<CreateSecondaryAccountCommand>
    {
        public CreateSecondaryAccountCommandValidator()
        {
            RuleFor(x => x.InitialBalance)
                .GreaterThanOrEqualTo(0)
                .WithMessage("El balance inicial no puede ser negativo.");

            RuleFor(x => x.ClientId)
                .NotEmpty()
                .WithMessage("El identificador del cliente es requerido.");
        }
    }
}