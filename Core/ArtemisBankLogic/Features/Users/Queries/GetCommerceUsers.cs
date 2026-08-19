using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using MediatR;

namespace Core.Application.Features.Users.Queries.GetCommerceUsers
{
    public class GetCommerceUsersQuery : IRequest<ResponseDto<IReadOnlyList<UserViewModel>>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class GetCommerceUsersQueryHandler : IRequestHandler<GetCommerceUsersQuery, ResponseDto<IReadOnlyList<UserViewModel>>>
    {
        private readonly IUserService _userService;
        public GetCommerceUsersQueryHandler(IUserService userService) => _userService = userService;

        public async Task<ResponseDto<IReadOnlyList<UserViewModel>>> Handle(GetCommerceUsersQuery request, CancellationToken cancellationToken)
        {
            return await _userService.GetAllUsersAsync("Comercio"); // Forzamos el filtro de comercio
        }
    }
}
