using Application.Interfaces.Generics;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Users.Commands.CreateCommerceUser
{
    public class CreateCommerceUserCommand : IRequest<ResponseDto<UserViewModel>>
    {
        public string CommerceId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Identification { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public decimal? InitialAmount { get; set; }
    }

    public class CreateCommerceUserCommandHandler : IRequestHandler<CreateCommerceUserCommand, ResponseDto<UserViewModel>>
    {
        private readonly IUserService _userService;
        private readonly IGenericReadRepository<Commerce> _commerceReadRepo;
        private readonly IGenericWriteRepository<Commerce> _commerceWriteRepo;

        public CreateCommerceUserCommandHandler(
            IUserService userService,
            IGenericReadRepository<Commerce> commerceReadRepo,
            IGenericWriteRepository<Commerce> commerceWriteRepo)
        {
            _userService = userService;
            _commerceReadRepo = commerceReadRepo;
            _commerceWriteRepo = commerceWriteRepo;
        }

        public async Task<ResponseDto<UserViewModel>> Handle(CreateCommerceUserCommand request, CancellationToken cancellationToken)
        {
            // 1. Validar que el comercio existe antes de crear el usuario
            if (!Guid.TryParse(request.CommerceId, out Guid commerceGuid))
            {
                return new ResponseDto<UserViewModel> { HasError = true, Error = "El ID de comercio no tiene un formato válido." };
            }

            var allCommerces = await _commerceReadRepo.GetAllAsync();
            var targetCommerce = allCommerces.FirstOrDefault(c => c.Id == commerceGuid);

            if (targetCommerce == null)
            {
                return new ResponseDto<UserViewModel> { HasError = true, Error = "El comercio indicado no existe." };
            }

            // Opcional: Validar si el comercio ya tiene un usuario asignado para evitar sobreescritura accidental
            if (!string.IsNullOrEmpty(targetCommerce.ApplicationUserId.ToString()) && targetCommerce.ApplicationUserId.ToString() != "00000000-0000-0000-0000-000000000000")
            {
                return new ResponseDto<UserViewModel> { HasError = true, Error = "Este comercio ya tiene un usuario asignado." };
            }

            // 2. Crear el Usuario de Identity con el UserService
            var vm = new UserSaveViewModel
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Identification = request.Identification,
                Email = request.Email,
                UserName = request.UserName,
                Password = request.Password,
                ConfirmPassword = request.ConfirmPassword,
                Role = "Comercio", // Rol forzado para asegurar la seguridad
                InitialAmount = request.InitialAmount
            };

            var userResponse = await _userService.CreateUserAsync(vm, "api");

            // Si falla la creación en Identity, regresamos el error
            if (userResponse.HasError || userResponse.Data == null)
            {
                return userResponse;
            }

            // 3. Vincular el Usuario al Comercio
            try
            {
                await _commerceWriteRepo.UpdateAsync(targetCommerce.Id, c =>
                {
                    c.ApplicationUserId = userResponse.Data.Id;
                });
            }
            catch (Exception)
            {
                // Si falla la actualización del comercio, idealmente habría que hacer rollback del usuario,
                // pero por ahora regresamos un error para informar.
                return new ResponseDto<UserViewModel> { HasError = true, Error = "Usuario creado, pero no se pudo vincular al comercio." };
            }

            return userResponse;
        }
    }
}