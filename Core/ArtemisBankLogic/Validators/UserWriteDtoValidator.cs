using Application.DTOs.User;
using FluentValidation;

namespace Core.Application.Validations
{
    public class UserWriteDtoValidator : AbstractValidator<UserWriteDto>
    {
        public UserWriteDtoValidator()
        {
            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("El nombre es requerido.")
                .MaximumLength(100).WithMessage("El nombre no puede exceder los 100 caracteres.");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("El apellido es requerido.")
                .MaximumLength(100).WithMessage("El apellido no puede exceder los 100 caracteres.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("El correo electrónico es requerido.")
                .EmailAddress().WithMessage("Debe ingresar un correo electrónico válido.");

            RuleFor(x => x.UserName)
                .NotEmpty().WithMessage("El nombre de usuario es requerido.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("La contraseña es requerida.");

            // Role assignment usually handled by logic, but ensuring it's not empty if passed
            RuleFor(x => x.Role)
               .NotEmpty().WithMessage("El tipo de usuario es requerido.");
        }
    }
}