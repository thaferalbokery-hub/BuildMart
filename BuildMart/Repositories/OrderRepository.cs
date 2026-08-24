using BuildMart.Data;
using BuildMart.Models;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Repositories
{
    public interface IOrderRepository : IRepository<Order>
    {
        /// <summary>Eager loads Customer, OrderItems and each item's Product.</summary>
        Task<Order> GetOrderWithDetailsAsync(int id);

        Task<List<Order>> GetOrdersForUserAsync(string userId);

        IQueryable<Order> QueryWithRelations();
    }

    public class OrderRepository : Repository<Order>, IOrderRepository
    {
        public OrderRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Order> GetOrderWithDetailsAsync(int id)
        {
            return await _context.Orders
                .Include(o => o.ApplicationUser)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                        .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<List<Order>> GetOrdersForUserAsync(string userId)
        {
            return await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .Where(o => o.ApplicationUserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
        }

        public IQueryable<Order> QueryWithRelations()
        {
            return _context.Orders
                .Include(o => o.ApplicationUser)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .AsQueryable();
        }
    }
}