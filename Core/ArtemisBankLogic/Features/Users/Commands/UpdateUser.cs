using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using MediatR;

namespace Core.Application.Features.Users.Commands.UpdateUser
{
    public class UpdateUserCommand : IRequest<ResponseDto<UserViewModel>>
    {
        public string Id { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Identification { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public decimal? AdditionalAmount { get; set; }
    }

    public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, ResponseDto<UserViewModel>>
    {
        private readonly IUserService _userService;
        public UpdateUserCommandHandler(IUserService userService) => _userService = userService;

        public async Task<ResponseDto<UserViewModel>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            // Obtener el rol actual para no perderlo
            var currentUser = await _userService.GetUserByIdAsync(request.Id);
            if (currentUser.HasError) return new ResponseDto<UserViewModel> { HasError = true, Error = currentUser.Error };

            var vm = new UserSaveViewModel
            {
                Id = Guid.Parse(request.Id),
                FirstName = request.FirstName,
                LastName = request.LastName,
                Identification = request.Identification,
                Email = request.Email,
                UserName = request.UserName,
                Password = request.Password,
                ConfirmPassword = request.ConfirmPassword,
                Role = currentUser.Data.Role,
                AdditionalAmount = request.AdditionalAmount
            };
            return await _userService.UpdateUserAsync(request.Id, vm);
        }
    }
}