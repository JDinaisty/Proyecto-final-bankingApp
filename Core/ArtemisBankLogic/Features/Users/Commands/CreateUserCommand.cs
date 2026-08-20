using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using MediatR;

namespace Core.Application.Features.Users.Commands.CreateUser
{
    public class CreateUserCommand : IRequest<ResponseDto<UserViewModel>>
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Identification { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public decimal? InitialAmount { get; set; }
    }

    public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, ResponseDto<UserViewModel>>
    {
        private readonly IUserService _userService;
        public CreateUserCommandHandler(IUserService userService) => _userService = userService;

        public async Task<ResponseDto<UserViewModel>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
        {
            var vm = new UserSaveViewModel
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Identification = request.Identification,
                Email = request.Email,
                UserName = request.UserName,
                Password = request.Password,
                ConfirmPassword = request.ConfirmPassword,
                Role = request.Role,
                InitialAmount = request.InitialAmount
            };
            return await _userService.CreateUserAsync(vm, "api");
        }
    }
}
