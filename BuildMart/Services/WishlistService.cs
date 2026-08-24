using BuildMart.Data;
using BuildMart.Models;
using BuildMart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface IWishlistService
    {
        Task<List<WishlistItemViewModel>> GetWishlistAsync(string userId);

        Task<(bool Success, string Message)> AddAsync(string userId, int productId);

        Task<(bool Success, string Message)> RemoveAsync(string userId, int wishlistId);

        Task<(bool Success, string Message)> RemoveByProductAsync(string userId, int productId);

        Task<int> GetCountAsync(string userId);
    }

    public class WishlistService : IWishlistService
    {
        private readonly ApplicationDbContext _context;

        public WishlistService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Eager loading + projection: Wishlist -> Product -> Category / Brand.</summary>
        public async Task<List<WishlistItemViewModel>> GetWishlistAsync(string userId)
        {
            return await _context.Wishlists
                .Include(w => w.Product)
                    .ThenInclude(p => p.Category)
                .Include(w => w.Product)
                    .ThenInclude(p => p.Brand)
                .Where(w => w.ApplicationUserId == userId)
                .OrderByDescending(w => w.CreatedAt)
                .Select(w => new WishlistItemViewModel
                {
                    WishlistId = w.Id,
                    ProductId = w.ProductId,
                    ProductName = w.Product.Name,
                    ImageUrl = w.Product.ImageUrl,
                    Price = w.Product.Price,
                    DiscountPrice = w.Product.DiscountPrice,
                    CategoryName = w.Product.Category.Name,
                    BrandName = w.Product.Brand.Name,
                    StockQuantity = w.Product.StockQuantity,
                    Unit = w.Product.Unit,
                    CreatedAt = w.CreatedAt
                })
                .ToListAsync();
        }

        /// <summary>Adds a product to the wishlist and prevents duplicate entries.</summary>
        public async Task<(bool Success, string Message)> AddAsync(string userId, int productId)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);

            if (product == null)
            {
                return (false, "This product is no longer available.");
            }

            var alreadyExists = await _context.Wishlists
                .AnyAsync(w => w.ApplicationUserId == userId && w.ProductId == productId);

            if (alreadyExists)
            {
                return (false, $"\"{product.Name}\" is already in your wishlist.");
            }

            _context.Wishlists.Add(new Wishlist
            {
                ApplicationUserId = userId,
                ProductId = productId,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return (true, $"\"{product.Name}\" was added to your wishlist.");
        }

        public async Task<(bool Success, string Message)> RemoveAsync(string userId, int wishlistId)
        {
            var entry = await _context.Wishlists
                .FirstOrDefaultAsync(w => w.Id == wishlistId && w.ApplicationUserId == userId);

            if (entry == null)
            {
                return (false, "Wishlist item not found.");
            }

            _context.Wishlists.Remove(entry);
            await _context.SaveChangesAsync();
            return (true, "The product was removed from your wishlist.");
        }

        public async Task<(bool Success, string Message)> RemoveByProductAsync(string userId, int productId)
        {
            var entry = await _context.Wishlists
                .FirstOrDefaultAsync(w => w.ProductId == productId && w.ApplicationUserId == userId);

            if (entry == null)
            {
                return (false, "This product is not in your wishlist.");
            }

            _context.Wishlists.Remove(entry);
            await _context.SaveChangesAsync();
            return (true, "The product was removed from your wishlist.");
        }

        public async Task<int> GetCountAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return 0;
            }

            return await _context.Wishlists.CountAsync(w => w.ApplicationUserId == userId);
        }
    }
}