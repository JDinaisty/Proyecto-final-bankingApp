using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.UserVM;

namespace ArtemisBankLogic.Interfaces.Services.Admin
{
    public interface IUserService
    {
        Task<ResponseDto<UserViewModel>> CreateUserAsync(UserSaveViewModel vm, string origin);
        Task<ResponseDto<IReadOnlyList<UserViewModel>>> GetAllUsersAsync(string? roleFilter = null);
        Task<ResponseDto<UserSaveViewModel>> GetUserByIdAsync(string id);
        Task<ResponseDto> ToggleUserStatusAsync(string id);
        Task<ResponseDto<UserViewModel>> UpdateUserAsync(string id, UserSaveViewModel vm);
    }
}