using System.ComponentModel.DataAnnotations;
using BuildMart.Models;
using Microsoft.AspNetCore.Http;

namespace BuildMart.ViewModels
{
    /// <summary>Admin dashboard summary cards, all values queried from the database.</summary>
    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }

        public int TotalCustomers { get; set; }

        public int TotalOrders { get; set; }

        public decimal TotalSales { get; set; }

        public int PendingOrders { get; set; }

        public int LowStockProducts { get; set; }

        public int OutOfStockProducts { get; set; }

        public int TotalCategories { get; set; }

        public int TotalBrands { get; set; }

        public int PendingReviews { get; set; }

        public List<OrderListViewModel> RecentOrders { get; set; } = new List<OrderListViewModel>();

        public List<ProductListViewModel> LowStockList { get; set; } = new List<ProductListViewModel>();

        public List<SalesByDatePoint> SalesTrend { get; set; } = new List<SalesByDatePoint>();

        public List<OrderStatusCount> OrdersByStatus { get; set; } = new List<OrderStatusCount>();
    }

    public class SalesByDatePoint
    {
        public DateTime Date { get; set; }

        public decimal Total { get; set; }

        public int OrderCount { get; set; }
    }

    public class OrderStatusCount
    {
        public OrderStatus Status { get; set; }

        public int Count { get; set; }

        public decimal Total { get; set; }
    }

    public class ProductSalesRow
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public string CategoryName { get; set; }

        public int QuantitySold { get; set; }

        public decimal Revenue { get; set; }

        public ProductUnit Unit { get; set; }
    }

    public class CustomerSalesRow
    {
        public string UserId { get; set; }

        public string FullName { get; set; }

        public string Email { get; set; }

        public int OrderCount { get; set; }

        public decimal TotalSpent { get; set; }

        public DateTime? LastOrderDate { get; set; }
    }

    /// <summary>Sales report model.</summary>
    public class SalesReportViewModel
    {
        [DataType(DataType.Date)]
        [Display(Name = "From Date")]
        public DateTime? FromDate { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "To Date")]
        public DateTime? ToDate { get; set; }

        public decimal TotalSales { get; set; }

        public int OrderCount { get; set; }

        public decimal AverageOrderValue { get; set; }

        public int ItemsSold { get; set; }

        public List<SalesByDatePoint> SalesByDate { get; set; } = new List<SalesByDatePoint>();

        public List<ProductSalesRow> SalesByProduct { get; set; } = new List<ProductSalesRow>();
    }

    /// <summary>Product report model.</summary>
    public class ProductReportViewModel
    {
        public List<ProductSalesRow> BestSellers { get; set; } = new List<ProductSalesRow>();

        public List<ProductListViewModel> MostViewed { get; set; } = new List<ProductListViewModel>();

        public List<ProductListViewModel> LowStock { get; set; } = new List<ProductListViewModel>();

        public List<ProductListViewModel> OutOfStock { get; set; } = new List<ProductListViewModel>();

        public int TotalProducts { get; set; }

        public int ActiveProducts { get; set; }

        public decimal InventoryValue { get; set; }
    }

    /// <summary>Customer report model.</summary>
    public class CustomerReportViewModel
    {
        public int TotalCustomers { get; set; }

        public int NewCustomersThisMonth { get; set; }

        public List<CustomerSalesRow> MostActiveCustomers { get; set; } = new List<CustomerSalesRow>();

        public List<CustomerSalesRow> HighestSpendingCustomers { get; set; } = new List<CustomerSalesRow>();
    }

    /// <summary>Order report model grouped by status.</summary>
    public class OrderReportViewModel
    {
        public List<OrderStatusCount> StatusBreakdown { get; set; } = new List<OrderStatusCount>();

        public int TotalOrders { get; set; }

        public decimal TotalValue { get; set; }

        public List<OrderListViewModel> Orders { get; set; } = new List<OrderListViewModel>();
    }

    /// <summary>Inventory management row.</summary>
    public class InventoryRowViewModel
    {
        public int ProductId { get; set; }

        [Display(Name = "Product")]
        public string ProductName { get; set; }

        [Display(Name = "SKU")]
        public string SKU { get; set; }

        [Display(Name = "Category")]
        public string CategoryName { get; set; }

        [Display(Name = "Brand")]
        public string BrandName { get; set; }

        [Display(Name = "Current Stock")]
        public int StockQuantity { get; set; }

        [Display(Name = "Unit")]
        public ProductUnit Unit { get; set; }

        [Display(Name = "Price")]
        public decimal Price { get; set; }

        [Display(Name = "Image")]
        public string ImageUrl { get; set; }

        public StockStatus StockStatus =>
            StockQuantity <= 0 ? Models.StockStatus.OutOfStock
            : StockQuantity <= 10 ? Models.StockStatus.LowStock
            : Models.StockStatus.InStock;

        public decimal StockValue => StockQuantity * Price;
    }

    public class InventoryViewModel
    {
        public List<InventoryRowViewModel> Rows { get; set; } = new List<InventoryRowViewModel>();

        [Display(Name = "Stock Status")]
        public StockStatus? StatusFilter { get; set; }

        [Display(Name = "Search")]
        public string Keyword { get; set; }

        public int InStockCount { get; set; }

        public int LowStockCount { get; set; }

        public int OutOfStockCount { get; set; }

        public decimal TotalInventoryValue { get; set; }
    }

    /// <summary>Stock update form used by the inventory screen.</summary>
    public class StockUpdateViewModel
    {
        public int ProductId { get; set; }

        [Display(Name = "Product")]
        public string ProductName { get; set; }

        [Required(ErrorMessage = "Stock quantity is required.")]
        [Range(0, 1000000, ErrorMessage = "Stock quantity cannot be negative.")]
        [Display(Name = "New Stock Quantity")]
        public int StockQuantity { get; set; }

        [Display(Name = "Unit")]
        public ProductUnit Unit { get; set; }
    }

    /// <summary>Category create / edit form with image upload.</summary>
    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
        [Display(Name = "Category Name")]
        public string Name { get; set; }

        [StringLength(600, ErrorMessage = "Description cannot exceed 600 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [Display(Name = "Category Image")]
        public IFormFile ImageFile { get; set; }

        public string ExistingImageUrl { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public int ProductCount { get; set; }
    }

    /// <summary>Brand create / edit form with logo upload.</summary>
    public class BrandFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Brand name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Brand name must be between 2 and 100 characters.")]
        [Display(Name = "Brand Name")]
        public string Name { get; set; }

        [StringLength(600, ErrorMessage = "Description cannot exceed 600 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [Display(Name = "Brand Logo")]
        public IFormFile LogoFile { get; set; }

        public string ExistingLogoUrl { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public int ProductCount { get; set; }
    }

    /// <summary>Admin review moderation row.</summary>
    public class ReviewRowViewModel
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        [Display(Name = "Product")]
        public string ProductName { get; set; }

        [Display(Name = "Customer")]
        public string CustomerName { get; set; }

        [Display(Name = "Email")]
        public string CustomerEmail { get; set; }

        [Display(Name = "Rating")]
        public int Rating { get; set; }

        [Display(Name = "Comment")]
        public string Comment { get; set; }

        [Display(Name = "Submitted On")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Approved")]
        public bool IsApproved { get; set; }
    }
}