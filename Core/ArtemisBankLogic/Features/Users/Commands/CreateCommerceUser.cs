using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using MediatR;

namespace Core.Application.Features.Users.Commands.CreateCommerceUser
{
    public class CreateCommerceUserCommand : IRequest<ResponseDto<UserViewModel>>
    {
        public int CommerceId { get; set; }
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
        public CreateCommerceUserCommandHandler(IUserService userService) => _userService = userService;

        public async Task<ResponseDto<UserViewModel>> Handle(CreateCommerceUserCommand request, CancellationToken cancellationToken)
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
                Role = "Comercio",
                InitialAmount = request.InitialAmount
            };
            return await _userService.CreateUserAsync(vm);
        }
    }
}
