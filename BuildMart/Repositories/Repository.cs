using System.Linq.Expressions;
using BuildMart.Data;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Repositories
{
    /// <summary>Entity Framework Core implementation of the generic repository.</summary>
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly ApplicationDbContext _context;
        protected readonly DbSet<T> _set;

        public Repository(ApplicationDbContext context)
        {
            _context = context;
            _set = context.Set<T>();
        }

        public IQueryable<T> Query() => _set.AsQueryable();

        public async Task<List<T>> GetAllAsync() => await _set.ToListAsync();

        public async Task<T> GetByIdAsync(object id) => await _set.FindAsync(id);

        public async Task<T> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate) =>
            await _set.FirstOrDefaultAsync(predicate);

        public async Task<List<T>> WhereAsync(Expression<Func<T, bool>> predicate) =>
            await _set.Where(predicate).ToListAsync();

        public async Task<int> CountAsync(Expression<Func<T, bool>> predicate = null) =>
            predicate == null ? await _set.CountAsync() : await _set.CountAsync(predicate);

        public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate) =>
            await _set.AnyAsync(predicate);

        public async Task AddAsync(T entity) => await _set.AddAsync(entity);

        public async Task AddRangeAsync(IEnumerable<T> entities) => await _set.AddRangeAsync(entities);

        public void Update(T entity) => _set.Update(entity);

        public void Remove(T entity) => _set.Remove(entity);

        public void RemoveRange(IEnumerable<T> entities) => _set.RemoveRange(entities);

        public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();
    }
}