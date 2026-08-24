using System.Linq.Expressions;

namespace BuildMart.Repositories
{
    /// <summary>
    /// Generic repository abstraction registered in the DI container as
    /// <c>IRepository&lt;T&gt;</c> -&gt; <c>Repository&lt;T&gt;</c>.
    /// </summary>
    public interface IRepository<T> where T : class
    {
        IQueryable<T> Query();

        Task<List<T>> GetAllAsync();

        Task<T> GetByIdAsync(object id);

        Task<T> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);

        Task<List<T>> WhereAsync(Expression<Func<T, bool>> predicate);

        Task<int> CountAsync(Expression<Func<T, bool>> predicate = null);

        Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);

        Task AddAsync(T entity);

        Task AddRangeAsync(IEnumerable<T> entities);

        void Update(T entity);

        void Remove(T entity);

        void RemoveRange(IEnumerable<T> entities);

        Task<int> SaveChangesAsync();
    }
}