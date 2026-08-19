using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using MediatR;


namespace Core.Application.Features.Users.Queries.GetAllUsers
{
    public class GetAllUsersQuery : IRequest<ResponseDto<IReadOnlyList<UserViewModel>>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Role { get; set; }
    }

    public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, ResponseDto<IReadOnlyList<UserViewModel>>>
    {
        private readonly IUserService _userService;
        public GetAllUsersQueryHandler(IUserService userService) => _userService = userService;

        public async Task<ResponseDto<IReadOnlyList<UserViewModel>>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
        {
            return await _userService.GetAllUsersAsync(request.Role);
        }
    }
}
