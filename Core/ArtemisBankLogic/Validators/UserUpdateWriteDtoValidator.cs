using Application.DTOs.User;
using FluentValidation;

namespace Core.Application.Validations
{
    public class UserUpdateWriteDtoValidator : AbstractValidator<UserUpdateWriteDto>
    {
        public UserUpdateWriteDtoValidator()
        {
            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("El nombre es requerido.")
                .MaximumLength(100).WithMessage("El nombre no puede exceder los 100 caracteres.");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("El apellido es requerido.")
                .MaximumLength(100).WithMessage("El apellido no puede exceder los 100 caracteres.");

            RuleFor(x => x.Email)
                .EmailAddress().WithMessage("Debe ingresar un correo electrónico válido.")
                .When(x => !string.IsNullOrEmpty(x.Email));
        }
    }
}