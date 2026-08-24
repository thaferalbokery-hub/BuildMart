using BuildMart.Data;
using BuildMart.Models;
using BuildMart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface IReportService
    {
        Task<DashboardViewModel> GetDashboardAsync();

        Task<SalesReportViewModel> GetSalesReportAsync(DateTime? fromDate, DateTime? toDate);

        Task<ProductReportViewModel> GetProductReportAsync();

        Task<CustomerReportViewModel> GetCustomerReportAsync();

        Task<OrderReportViewModel> GetOrderReportAsync(OrderStatus? status);
    }

    /// <summary>
    /// All report values are calculated from the database with LINQ aggregate queries.
    /// Nothing here is hard-coded or simulated.
    /// </summary>
    public class ReportService : IReportService
    {
        private const int LowStockThreshold = InventoryService.LowStockThreshold;
        private static readonly OrderStatus[] RevenueStatuses =
        {
            OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Processing,
            OrderStatus.Shipped, OrderStatus.Delivered
        };

        private readonly ApplicationDbContext _context;

        public ReportService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardViewModel> GetDashboardAsync()
        {
            var customerRole = await _context.Roles
                .Where(r => r.Name == RoleConstants.Customer)
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            var customerIds = await _context.UserRoles
                .Where(ur => ur.RoleId == customerRole)
                .Select(ur => ur.UserId)
                .ToListAsync();

            var since = DateTime.UtcNow.Date.AddDays(-13);

            var salesTrend = await _context.Orders
                .Where(o => o.OrderDate >= since && o.Status != OrderStatus.Cancelled)
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new SalesByDatePoint
                {
                    Date = g.Key,
                    Total = g.Sum(o => o.TotalAmount),
                    OrderCount = g.Count()
                })
                .OrderBy(x => x.Date)
                .ToListAsync();

            var ordersByStatus = await _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new OrderStatusCount
                {
                    Status = g.Key,
                    Count = g.Count(),
                    Total = g.Sum(o => o.TotalAmount)
                })
                .ToListAsync();

            var recentOrders = await _context.Orders
                .Include(o => o.ApplicationUser)
                .OrderByDescending(o => o.OrderDate)
                .Take(8)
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

            var lowStockList = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.StockQuantity <= LowStockThreshold)
                .OrderBy(p => p.StockQuantity)
                .Take(8)
                .Select(p => new ProductListViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name,
                    BrandName = p.Brand.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit,
                    SKU = p.SKU
                })
                .ToListAsync();

            return new DashboardViewModel
            {
                TotalProducts = await _context.Products.CountAsync(),
                TotalCustomers = customerIds.Count,
                TotalOrders = await _context.Orders.CountAsync(),
                TotalSales = await _context.Orders
                    .Where(o => RevenueStatuses.Contains(o.Status))
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m,
                PendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
                LowStockProducts = await _context.Products.CountAsync(p => p.StockQuantity > 0 && p.StockQuantity <= LowStockThreshold),
                OutOfStockProducts = await _context.Products.CountAsync(p => p.StockQuantity <= 0),
                TotalCategories = await _context.Categories.CountAsync(),
                TotalBrands = await _context.Brands.CountAsync(),
                PendingReviews = await _context.Reviews.CountAsync(r => !r.IsApproved),
                RecentOrders = recentOrders,
                LowStockList = lowStockList,
                SalesTrend = salesTrend,
                OrdersByStatus = ordersByStatus
            };
        }

        public async Task<SalesReportViewModel> GetSalesReportAsync(DateTime? fromDate, DateTime? toDate)
        {
            var from = fromDate?.Date ?? DateTime.UtcNow.Date.AddDays(-30);
            var to = (toDate?.Date ?? DateTime.UtcNow.Date).AddDays(1).AddSeconds(-1);

            var ordersQuery = _context.Orders
                .Where(o => o.OrderDate >= from && o.OrderDate <= to && o.Status != OrderStatus.Cancelled);

            var totalSales = await ordersQuery.SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;
            var orderCount = await ordersQuery.CountAsync();

            var salesByDate = await ordersQuery
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new SalesByDatePoint
                {
                    Date = g.Key,
                    Total = g.Sum(o => o.TotalAmount),
                    OrderCount = g.Count()
                })
                .OrderBy(x => x.Date)
                .ToListAsync();

            var salesByProduct = await _context.OrderItems
                .Include(oi => oi.Product)
                    .ThenInclude(p => p.Category)
                .Where(oi => oi.Order.OrderDate >= from
                          && oi.Order.OrderDate <= to
                          && oi.Order.Status != OrderStatus.Cancelled)
                .GroupBy(oi => new { oi.ProductId, oi.Product.Name, CategoryName = oi.Product.Category.Name, oi.Product.Unit })
                .Select(g => new ProductSalesRow
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.Name,
                    CategoryName = g.Key.CategoryName,
                    Unit = g.Key.Unit,
                    QuantitySold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.TotalPrice)
                })
                .OrderByDescending(x => x.Revenue)
                .ToListAsync();

            var itemsSold = await _context.OrderItems
                .Where(oi => oi.Order.OrderDate >= from
                          && oi.Order.OrderDate <= to
                          && oi.Order.Status != OrderStatus.Cancelled)
                .SumAsync(oi => (int?)oi.Quantity) ?? 0;

            return new SalesReportViewModel
            {
                FromDate = from,
                ToDate = toDate?.Date ?? DateTime.UtcNow.Date,
                TotalSales = totalSales,
                OrderCount = orderCount,
                AverageOrderValue = orderCount > 0 ? Math.Round(totalSales / orderCount, 2) : 0m,
                ItemsSold = itemsSold,
                SalesByDate = salesByDate,
                SalesByProduct = salesByProduct
            };
        }

        public async Task<ProductReportViewModel> GetProductReportAsync()
        {
            var bestSellers = await _context.OrderItems
                .Include(oi => oi.Product)
                    .ThenInclude(p => p.Category)
                .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
                .GroupBy(oi => new { oi.ProductId, oi.Product.Name, CategoryName = oi.Product.Category.Name, oi.Product.Unit })
                .Select(g => new ProductSalesRow
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.Name,
                    CategoryName = g.Key.CategoryName,
                    Unit = g.Key.Unit,
                    QuantitySold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.TotalPrice)
                })
                .OrderByDescending(x => x.QuantitySold)
                .Take(10)
                .ToListAsync();

            var mostViewed = await ProjectProducts(
                _context.Products.Where(p => p.ViewCount > 0).OrderByDescending(p => p.ViewCount).Take(10));

            var lowStock = await ProjectProducts(
                _context.Products.Where(p => p.StockQuantity > 0 && p.StockQuantity <= LowStockThreshold)
                                 .OrderBy(p => p.StockQuantity));

            var outOfStock = await ProjectProducts(
                _context.Products.Where(p => p.StockQuantity <= 0).OrderBy(p => p.Name));

            return new ProductReportViewModel
            {
                BestSellers = bestSellers,
                MostViewed = mostViewed,
                LowStock = lowStock,
                OutOfStock = outOfStock,
                TotalProducts = await _context.Products.CountAsync(),
                ActiveProducts = await _context.Products.CountAsync(p => p.IsActive),
                InventoryValue = await _context.Products.SumAsync(p => (decimal?)(p.StockQuantity * p.Price)) ?? 0m
            };
        }

        public async Task<CustomerReportViewModel> GetCustomerReportAsync()
        {
            var customerRoleId = await _context.Roles
                .Where(r => r.Name == RoleConstants.Customer)
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            var customerIds = await _context.UserRoles
                .Where(ur => ur.RoleId == customerRoleId)
                .Select(ur => ur.UserId)
                .ToListAsync();

            var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

            var stats = await _context.Orders
                .Include(o => o.ApplicationUser)
                .Where(o => o.Status != OrderStatus.Cancelled)
                .GroupBy(o => new { o.ApplicationUserId, o.ApplicationUser.FullName, o.ApplicationUser.Email })
                .Select(g => new CustomerSalesRow
                {
                    UserId = g.Key.ApplicationUserId,
                    FullName = g.Key.FullName,
                    Email = g.Key.Email,
                    OrderCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount),
                    LastOrderDate = g.Max(o => o.OrderDate)
                })
                .ToListAsync();

            return new CustomerReportViewModel
            {
                TotalCustomers = customerIds.Count,
                NewCustomersThisMonth = await _context.Users
                    .CountAsync(u => customerIds.Contains(u.Id) && u.CreatedAt >= monthStart),
                MostActiveCustomers = stats
                    .OrderByDescending(s => s.OrderCount)
                    .ThenByDescending(s => s.TotalSpent)
                    .Take(10)
                    .ToList(),
                HighestSpendingCustomers = stats
                    .OrderByDescending(s => s.TotalSpent)
                    .Take(10)
                    .ToList()
            };
        }

        public async Task<OrderReportViewModel> GetOrderReportAsync(OrderStatus? status)
        {
            var breakdown = await _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new OrderStatusCount
                {
                    Status = g.Key,
                    Count = g.Count(),
                    Total = g.Sum(o => o.TotalAmount)
                })
                .ToListAsync();

            // Guarantee every status appears in the report, even with zero orders.
            foreach (OrderStatus value in Enum.GetValues(typeof(OrderStatus)))
            {
                if (breakdown.All(b => b.Status != value))
                {
                    breakdown.Add(new OrderStatusCount { Status = value, Count = 0, Total = 0m });
                }
            }

            IQueryable<Order> ordersQuery = _context.Orders.Include(o => o.ApplicationUser);
            if (status.HasValue)
            {
                ordersQuery = ordersQuery.Where(o => o.Status == status.Value);
            }

            var orders = await ordersQuery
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

            return new OrderReportViewModel
            {
                StatusBreakdown = breakdown.OrderBy(b => b.Status).ToList(),
                TotalOrders = await _context.Orders.CountAsync(),
                TotalValue = await _context.Orders
                    .Where(o => o.Status != OrderStatus.Cancelled)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m,
                Orders = orders
            };
        }

        private static async Task<List<ProductListViewModel>> ProjectProducts(IQueryable<Product> query)
        {
            return await query
                .Select(p => new ProductListViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name,
                    BrandName = p.Brand.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit,
                    SKU = p.SKU,
                    IsActive = p.IsActive,
                    IsFeatured = p.IsFeatured
                })
                .ToListAsync();
        }
    }
}