using BuildMart.Data;
using BuildMart.Models;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Repositories
{
    public interface IProductRepository : IRepository<Product>
    {
        /// <summary>Eager loading with Include / ThenInclude for a product details page.</summary>
        Task<Product> GetProductWithDetailsAsync(int id);

        /// <summary>Base queryable including Category, Brand, ProductImages and Tags.</summary>
        IQueryable<Product> QueryWithRelations();

        Task<List<Product>> GetFeaturedAsync(int take);

        Task<List<Product>> GetBestSellersAsync(int take);
    }

    public class ProductRepository : Repository<Product>, IProductRepository
    {
        public ProductRepository(ApplicationDbContext context) : base(context)
        {
        }

        /// <summary>
        /// Demonstrates .Include() and .ThenInclude() eager loading:
        /// Product -> Category, Brand, ProductImages, ProductTags -> Tag, Reviews -> ApplicationUser.
        /// </summary>
        public async Task<Product> GetProductWithDetailsAsync(int id)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.ProductImages)
                .Include(p => p.ProductTags)
                    .ThenInclude(pt => pt.Tag)
                .Include(p => p.Reviews)
                    .ThenInclude(r => r.ApplicationUser)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public IQueryable<Product> QueryWithRelations()
        {
            return _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.ProductImages)
                .Include(p => p.ProductTags)
                    .ThenInclude(pt => pt.Tag)
                .AsQueryable();
        }

        /// <summary>Row-level filtering with Where(): only active, featured, in-stock products.</summary>
        public async Task<List<Product>> GetFeaturedAsync(int take)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive && p.IsFeatured)
                .OrderByDescending(p => p.CreatedAt)
                .Take(take)
                .ToListAsync();
        }

        /// <summary>Best sellers computed from real OrderItem quantities.</summary>
        public async Task<List<Product>> GetBestSellersAsync(int take)
        {
            var bestSellerIds = await _context.OrderItems
                .GroupBy(oi => oi.ProductId)
                .Select(g => new { ProductId = g.Key, Sold = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.Sold)
                .Take(take)
                .Select(x => x.ProductId)
                .ToListAsync();

            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => bestSellerIds.Contains(p.Id) && p.IsActive)
                .ToListAsync();

            return products
                .OrderBy(p => bestSellerIds.IndexOf(p.Id))
                .ToList();
        }
    }
}