using BuildMart.Data;
using BuildMart.Models;
using BuildMart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface ICartService
    {
        /// <summary>Returns the user's cart, creating it on first use (One-to-One with the user).</summary>
        Task<Cart> GetOrCreateCartAsync(string userId);

        /// <summary>Eager loaded cart projected into a view model with subtotal and total.</summary>
        Task<CartViewModel> GetCartViewModelAsync(string userId);

        Task<(bool Success, string Message)> AddToCartAsync(string userId, int productId, int quantity);

        Task<(bool Success, string Message)> UpdateQuantityAsync(string userId, int cartItemId, int quantity);

        Task<(bool Success, string Message)> RemoveItemAsync(string userId, int cartItemId);

        Task<bool> ClearCartAsync(string userId);

        Task<int> GetItemCountAsync(string userId);
    }

    public class CartService : ICartService
    {
        private readonly ApplicationDbContext _context;

        public CartService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Cart> GetOrCreateCartAsync(string userId)
        {
            var cart = await _context.Carts
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null)
            {
                cart = new Cart
                {
                    ApplicationUserId = userId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            return cart;
        }

        /// <summary>
        /// Eager loading demonstration: Cart -> CartItems -> Product -> Category.
        /// </summary>
        public async Task<CartViewModel> GetCartViewModelAsync(string userId)
        {
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                        .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null)
            {
                return new CartViewModel();
            }

            return new CartViewModel
            {
                CartId = cart.Id,
                Items = cart.CartItems
                    .OrderBy(ci => ci.Id)
                    .Select(ci => new CartLineViewModel
                    {
                        CartItemId = ci.Id,
                        ProductId = ci.ProductId,
                        ProductName = ci.Product.Name,
                        ImageUrl = ci.Product.ImageUrl,
                        CategoryName = ci.Product.Category != null ? ci.Product.Category.Name : string.Empty,
                        Unit = ci.Product.Unit,
                        Quantity = ci.Quantity,
                        UnitPrice = ci.UnitPrice,
                        StockQuantity = ci.Product.StockQuantity
                    })
                    .ToList()
            };
        }

        /// <summary>Adds a product to the cart after validating the available stock.</summary>
        public async Task<(bool Success, string Message)> AddToCartAsync(string userId, int productId, int quantity)
        {
            if (quantity < 1)
            {
                return (false, "Quantity must be at least 1.");
            }

            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
            if (product == null)
            {
                return (false, "This product is no longer available.");
            }

            if (product.StockQuantity <= 0)
            {
                return (false, $"\"{product.Name}\" is currently out of stock.");
            }

            var cart = await GetOrCreateCartAsync(userId);

            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == productId);

            var requestedTotal = quantity + (existingItem?.Quantity ?? 0);

            // INVENTORY VALIDATION: never allow more than the available stock.
            if (requestedTotal > product.StockQuantity)
            {
                return (false, $"Only {product.StockQuantity} {product.Unit} of \"{product.Name}\" are available in stock.");
            }

            if (existingItem != null)
            {
                existingItem.Quantity = requestedTotal;
                existingItem.UnitPrice = product.EffectivePrice;
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    CartId = cart.Id,
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = product.EffectivePrice,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            return (true, $"\"{product.Name}\" was added to your cart.");
        }

        public async Task<(bool Success, string Message)> UpdateQuantityAsync(string userId, int cartItemId, int quantity)
        {
            var item = await _context.CartItems
                .Include(ci => ci.Cart)
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci => ci.Id == cartItemId);

            if (item == null || item.Cart.ApplicationUserId != userId)
            {
                return (false, "Cart item not found.");
            }

            if (quantity < 1)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
                return (true, "Item removed from your cart.");
            }

            if (quantity > item.Product.StockQuantity)
            {
                return (false, $"Only {item.Product.StockQuantity} {item.Product.Unit} of \"{item.Product.Name}\" are available in stock.");
            }

            item.Quantity = quantity;
            item.UnitPrice = item.Product.EffectivePrice;
            await _context.SaveChangesAsync();
            return (true, "Cart updated successfully.");
        }

        public async Task<(bool Success, string Message)> RemoveItemAsync(string userId, int cartItemId)
        {
            var item = await _context.CartItems
                .Include(ci => ci.Cart)
                .FirstOrDefaultAsync(ci => ci.Id == cartItemId);

            if (item == null || item.Cart.ApplicationUserId != userId)
            {
                return (false, "Cart item not found.");
            }

            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();
            return (true, "Item removed from your cart.");
        }

        public async Task<bool> ClearCartAsync(string userId)
        {
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                return false;
            }

            _context.CartItems.RemoveRange(cart.CartItems);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> GetItemCountAsync(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return 0;
            }

            return await _context.CartItems
                .Where(ci => ci.Cart.ApplicationUserId == userId)
                .SumAsync(ci => (int?)ci.Quantity) ?? 0;
        }
    }
}