using BuildMart.Data;
using BuildMart.Models;
using BuildMart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface IInventoryService
    {
        Task<InventoryViewModel> GetInventoryAsync(StockStatus? status, string keyword);

        Task<StockUpdateViewModel> GetStockFormAsync(int productId);

        Task<(bool Success, string Message)> UpdateStockAsync(int productId, int newQuantity);

        Task<int> GetLowStockCountAsync();

        Task<int> GetOutOfStockCountAsync();
    }

    public class InventoryService : IInventoryService
    {
        public const int LowStockThreshold = 10;

        private readonly ApplicationDbContext _context;

        public InventoryService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Inventory list with row-level filtering by stock status and
        /// column-level projection into InventoryRowViewModel.
        /// </summary>
        public async Task<InventoryViewModel> GetInventoryAsync(StockStatus? status, string keyword)
        {
            IQueryable<Product> query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim();
                query = query.Where(p =>
                    p.Name.Contains(term) ||
                    p.SKU.Contains(term) ||
                    p.Category.Name.Contains(term) ||
                    p.Brand.Name.Contains(term));
            }

            if (status.HasValue)
            {
                switch (status.Value)
                {
                    case StockStatus.InStock:
                        query = query.Where(p => p.StockQuantity > LowStockThreshold);
                        break;
                    case StockStatus.LowStock:
                        query = query.Where(p => p.StockQuantity > 0 && p.StockQuantity <= LowStockThreshold);
                        break;
                    case StockStatus.OutOfStock:
                        query = query.Where(p => p.StockQuantity <= 0);
                        break;
                }
            }

            var rows = await query
                .OrderBy(p => p.StockQuantity)
                .Select(p => new InventoryRowViewModel
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    SKU = p.SKU,
                    CategoryName = p.Category.Name,
                    BrandName = p.Brand.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit,
                    Price = p.Price,
                    ImageUrl = p.ImageUrl
                })
                .ToListAsync();

            return new InventoryViewModel
            {
                Rows = rows,
                StatusFilter = status,
                Keyword = keyword,
                InStockCount = await _context.Products.CountAsync(p => p.StockQuantity > LowStockThreshold),
                LowStockCount = await _context.Products.CountAsync(p => p.StockQuantity > 0 && p.StockQuantity <= LowStockThreshold),
                OutOfStockCount = await _context.Products.CountAsync(p => p.StockQuantity <= 0),
                TotalInventoryValue = await _context.Products.SumAsync(p => (decimal?)(p.StockQuantity * p.Price)) ?? 0m
            };
        }

        public async Task<StockUpdateViewModel> GetStockFormAsync(int productId)
        {
            return await _context.Products
                .Where(p => p.Id == productId)
                .Select(p => new StockUpdateViewModel
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit
                })
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string Message)> UpdateStockAsync(int productId, int newQuantity)
        {
            if (newQuantity < 0)
            {
                return (false, "Stock quantity cannot be negative.");
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return (false, "Product not found.");
            }

            product.StockQuantity = newQuantity;
            product.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return (true, $"Stock for \"{product.Name}\" was updated to {newQuantity} {product.Unit}.");
        }

        public async Task<int> GetLowStockCountAsync() =>
            await _context.Products.CountAsync(p => p.StockQuantity > 0 && p.StockQuantity <= LowStockThreshold);

        public async Task<int> GetOutOfStockCountAsync() =>
            await _context.Products.CountAsync(p => p.StockQuantity <= 0);
    }
}