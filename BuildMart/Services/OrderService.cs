using BuildMart.Data;
using BuildMart.Models;
using BuildMart.Repositories;
using BuildMart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface IOrderService
    {
        Task<(bool Success, string Message, int OrderId)> PlaceOrderAsync(string userId, CheckoutViewModel model);

        Task<List<OrderListViewModel>> GetMyOrdersAsync(string userId);

        Task<Order> GetOrderForUserAsync(int orderId, string userId);

        Task<Order> GetOrderAsync(int orderId);

        Task<List<OrderListViewModel>> GetAllOrdersAsync(OrderStatus? status, string keyword);

        Task<(bool Success, string Message)> UpdateStatusAsync(int orderId, OrderStatus status);

        Task<(bool Success, string Message)> UpdatePaymentStatusAsync(int orderId, PaymentStatus status);

        Task<(bool Success, string Message)> CancelOrderAsync(int orderId, string userId);
    }

    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _context;
        private readonly IOrderRepository _orders;

        public OrderService(ApplicationDbContext context, IOrderRepository orders)
        {
            _context = context;
            _orders = orders;
        }

        /// <summary>
        /// Converts the shopping cart into a real order:
        /// validates stock, creates Order + OrderItems, decreases inventory and clears the cart.
        /// </summary>
        public async Task<(bool Success, string Message, int OrderId)> PlaceOrderAsync(string userId, CheckoutViewModel model)
        {
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                return (false, "Your shopping cart is empty.", 0);
            }

            // Final inventory validation before the order is created.
            foreach (var item in cart.CartItems)
            {
                if (item.Product == null || !item.Product.IsActive)
                {
                    return (false, "One of the products in your cart is no longer available.", 0);
                }

                if (item.Quantity > item.Product.StockQuantity)
                {
                    return (false,
                        $"Only {item.Product.StockQuantity} {item.Product.Unit} of \"{item.Product.Name}\" are available in stock. Please update your cart.",
                        0);
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var subtotal = cart.CartItems.Sum(ci => ci.Quantity * ci.UnitPrice);
                var shippingFee = subtotal >= 1000m ? 0m : 25m;

                var order = new Order
                {
                    ApplicationUserId = userId,
                    OrderNumber = await GenerateOrderNumberAsync(),
                    CustomerName = model.CustomerName.Trim(),
                    PhoneNumber = model.PhoneNumber.Trim(),
                    ShippingAddress = model.ShippingAddress.Trim(),
                    PaymentMethod = model.PaymentMethod,
                    PaymentStatus = PaymentStatus.Unpaid,
                    Status = OrderStatus.Pending,
                    Notes = model.Notes?.Trim(),
                    OrderDate = DateTime.UtcNow,
                    TotalAmount = subtotal + shippingFee
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                foreach (var item in cart.CartItems)
                {
                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        ProductName = item.Product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        TotalPrice = item.Quantity * item.UnitPrice
                    });

                    // Decrease inventory.
                    item.Product.StockQuantity -= item.Quantity;
                    item.Product.UpdatedAt = DateTime.UtcNow;
                }

                _context.CartItems.RemoveRange(cart.CartItems);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, $"Your order {order.OrderNumber} was placed successfully.", order.Id);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return (false, "We could not process your order. Please try again.", 0);
            }
        }

        /// <summary>Column-level projection for the customer order list.</summary>
        public async Task<List<OrderListViewModel>> GetMyOrdersAsync(string userId)
        {
            return await _context.Orders
                .Where(o => o.ApplicationUserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new OrderListViewModel
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    PaymentStatus = o.PaymentStatus,
                    PaymentMethod = o.PaymentMethod,
                    ItemCount = o.OrderItems.Count,
                    CustomerName = o.CustomerName
                })
                .ToListAsync();
        }

        public async Task<Order> GetOrderForUserAsync(int orderId, string userId)
        {
            var order = await _orders.GetOrderWithDetailsAsync(orderId);
            if (order == null || order.ApplicationUserId != userId)
            {
                return null;
            }
            return order;
        }

        public async Task<Order> GetOrderAsync(int orderId) => await _orders.GetOrderWithDetailsAsync(orderId);

        public async Task<List<OrderListViewModel>> GetAllOrdersAsync(OrderStatus? status, string keyword)
        {
            IQueryable<Order> query = _context.Orders.Include(o => o.ApplicationUser);

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim();
                query = query.Where(o =>
                    o.OrderNumber.Contains(term) ||
                    o.CustomerName.Contains(term) ||
                    o.PhoneNumber.Contains(term) ||
                    o.ApplicationUser.Email.Contains(term));
            }

            return await query
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new OrderListViewModel
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    PaymentStatus = o.PaymentStatus,
                    PaymentMethod = o.PaymentMethod,
                    ItemCount = o.OrderItems.Count,
                    CustomerName = o.CustomerName,
                    CustomerEmail = o.ApplicationUser.Email
                })
                .ToListAsync();
        }

        public async Task<(bool Success, string Message)> UpdateStatusAsync(int orderId, OrderStatus status)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return (false, "Order not found.");
            }

            if (order.Status == status)
            {
                return (true, "The order status is already up to date.");
            }

            // Cancelling an order returns the reserved quantities to inventory.
            if (status == OrderStatus.Cancelled && order.Status != OrderStatus.Cancelled)
            {
                foreach (var item in order.OrderItems)
                {
                    if (item.Product != null)
                    {
                        item.Product.StockQuantity += item.Quantity;
                        item.Product.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }

            // Reopening a cancelled order takes the stock again.
            if (order.Status == OrderStatus.Cancelled && status != OrderStatus.Cancelled)
            {
                foreach (var item in order.OrderItems)
                {
                    if (item.Product == null)
                    {
                        continue;
                    }

                    if (item.Product.StockQuantity < item.Quantity)
                    {
                        return (false, $"Not enough stock to restore \"{item.ProductName}\". Available: {item.Product.StockQuantity}.");
                    }

                    item.Product.StockQuantity -= item.Quantity;
                    item.Product.UpdatedAt = DateTime.UtcNow;
                }
            }

            order.Status = status;

            if (status == OrderStatus.Delivered && order.PaymentMethod == PaymentMethod.CashOnDelivery)
            {
                order.PaymentStatus = PaymentStatus.Paid;
            }

            await _context.SaveChangesAsync();
            return (true, $"Order {order.OrderNumber} was updated to {status}.");
        }

        public async Task<(bool Success, string Message)> UpdatePaymentStatusAsync(int orderId, PaymentStatus status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
            {
                return (false, "Order not found.");
            }

            order.PaymentStatus = status;
            await _context.SaveChangesAsync();
            return (true, $"Payment status for order {order.OrderNumber} was set to {status}.");
        }

        public async Task<(bool Success, string Message)> CancelOrderAsync(int orderId, string userId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.ApplicationUserId == userId);

            if (order == null)
            {
                return (false, "Order not found.");
            }

            if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Confirmed)
            {
                return (false, "Only pending or confirmed orders can be cancelled. Please contact support.");
            }

            foreach (var item in order.OrderItems)
            {
                if (item.Product != null)
                {
                    item.Product.StockQuantity += item.Quantity;
                    item.Product.UpdatedAt = DateTime.UtcNow;
                }
            }

            order.Status = OrderStatus.Cancelled;
            await _context.SaveChangesAsync();
            return (true, $"Order {order.OrderNumber} was cancelled.");
        }

        private async Task<string> GenerateOrderNumberAsync()
        {
            var today = DateTime.UtcNow;
            var prefix = $"BM-{today:yyyyMMdd}";
            var todayCount = await _context.Orders
                .CountAsync(o => o.OrderNumber.StartsWith(prefix));

            return $"{prefix}-{(todayCount + 1):D4}";
        }
    }
}