using ArtemisBankLogic.DTOs.General;

namespace Core.Application.Interfaces.Generics
{
    /// <summary>
    /// Define el contrato de lectura para los servicios, retornando DTOs.
    /// </summary>
    /// <typeparam name="TResult">DTO de Lectura</typeparam>
    public interface IGenericReadService<TResult> where TResult : ReadDto
    {
        Task<IReadOnlyList<TResult>> GetAllAsync();
        Task<TResult?> GetByIdAsync(Guid id);
    }
}