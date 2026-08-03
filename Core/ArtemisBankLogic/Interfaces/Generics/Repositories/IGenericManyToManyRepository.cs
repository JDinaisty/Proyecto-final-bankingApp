using System.Linq.Expressions;

namespace Application.Interfaces.Generics
{
    /// <summary>
    /// Interfaz genérica para manejar tablas puente/intermedias de relaciones M:N 
    /// que no heredan necesariamente de BaseEntity y tienen llaves compuestas.
    /// </summary>
    /// <typeparam name="T">Cualquier clase (entidad puente)</typeparam>
    public interface IGenericManyToManyRepository<T> where T : class
    {
        Task<IReadOnlyList<T>> GetAllAsync(Expression<Func<T, bool>>? filter = null);
        Task CreateAsync(T entity);
        Task DeleteAsync(T entity); // Eliminar por entidad es común en llaves compuestas
    }
}
