using ArtemisBankLogic.DTOs.General;
using Core.Application.DTOs.User;

namespace Core.Application.Interfaces.Identity
{
    /// <summary>
    /// Contrato para el servicio de consultas de usuarios. 
    /// Protege a las capas superiores para que no usen Identity directamente.
    /// </summary>
    public interface IUserQueriesService
    {
        Task<ResponseDto<List<UserReadDto>>> GetAllAsync(bool? isActiveAccount = true);
        Task<ResponseDto<List<UserReadDto>>> GetUsersByRoleAsync(string roleName, bool? isActiveAccount);
        Task<ResponseDto<UserReadDto>> GetByIdAsync(Guid id);
    }
}