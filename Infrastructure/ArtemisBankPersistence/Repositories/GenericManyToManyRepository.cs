using Application.Interfaces.Generics;
using Core.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Infrastructure.Repositories
{
    /// <summary>
    /// Implementación para tablas intermedias (Many-to-Many) sin herencia estricta de BaseEntity.
    /// </summary>
    public class GenericManyToManyRepository<T> : IGenericManyToManyRepository<T> where T : class
    {
        protected readonly AppDBContext _dbContext;
        protected readonly DbSet<T> _dbSet;

        public GenericManyToManyRepository(AppDBContext dbContext)
        {
            _dbContext = dbContext;
            _dbSet = dbContext.Set<T>();
        }

        public virtual async Task<IReadOnlyList<T>> GetAllAsync(Expression<Func<T, bool>>? filter = null)
        {
            IQueryable<T> query = _dbSet;

            if (filter != null)
            {
                query = query.Where(filter);
            }

            return await query.AsNoTracking().ToListAsync();
        }

        public virtual async Task CreateAsync(T entity)
        {
            await _dbSet.AddAsync(entity);
            await _dbContext.SaveChangesAsync();
        }

        public virtual async Task DeleteAsync(T entity)
        {
            _dbSet.Remove(entity);
            await _dbContext.SaveChangesAsync();
        }
    }
}