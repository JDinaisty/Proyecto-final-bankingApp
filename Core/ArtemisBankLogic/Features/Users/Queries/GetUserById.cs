using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using MediatR;

namespace Core.Application.Features.Users.Queries.GetUserById
{
    public class GetUserByIdQuery : IRequest<ResponseDto<UserSaveViewModel>>
    {
        public string Id { get; set; } = string.Empty;
    }

    public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, ResponseDto<UserSaveViewModel>>
    {
        private readonly IUserService _userService;
        public GetUserByIdQueryHandler(IUserService userService) => _userService = userService;

        public async Task<ResponseDto<UserSaveViewModel>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
        {
            return await _userService.GetUserByIdAsync(request.Id);
        }
    }
}