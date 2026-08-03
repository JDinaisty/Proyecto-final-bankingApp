using Core.Domain.Entities;

namespace Application.Interfaces.Generics
{
    /// <summary>
    /// Interfaz genérica de escritura (Command). Permite mutar datos en el sistema.
    /// </summary>
    /// <typeparam name="T">Entidad del dominio que hereda de BaseEntity</typeparam>
    public interface IGenericWriteRepository<T> where T : BaseEntity
    {
        Task CreateAsync(T entity);
        Task UpdateAsync(Guid id, Action<T> updateAction);
        Task DeleteAsync(Guid id);
    }
}
