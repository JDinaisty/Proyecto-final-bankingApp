using Core.Domain.Entities;
using System.Linq.Expressions;

namespace Application.Interfaces.Generics
{
    /// <summary>
    /// Interfaz genérica de lectura (Query). Permite extraer datos de forma segura.
    /// </summary>
    /// <typeparam name="T">Entidad del dominio que hereda de BaseEntity</typeparam>
    public interface IGenericReadRepository<T> where T : BaseEntity
    {
        Task<IReadOnlyList<T>> GetAllAsync(Expression<Func<T, bool>>? filter = null, params string[] includeProperties);
        Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> filter, params string[] includeProperties);
    }
}