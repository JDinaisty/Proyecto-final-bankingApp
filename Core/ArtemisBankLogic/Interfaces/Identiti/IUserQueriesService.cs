using Core.Application.DTOs.User;

namespace Core.Application.Interfaces.Identity
{
    // Responsable exclusivamente de consultas (Lectura / CQRS)
    public interface IUserQueriesService
    {
        Task<List<UserReadDto>> GetAllAsync(bool? isActiveAccount = true);
        Task<List<UserReadDto>> GetUsersByRoleAsync(string roleName, bool? isActiveAccount);
        Task<UserReadDto> GetByIdAsync(Guid id);
    }
}
