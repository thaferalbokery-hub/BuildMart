using System.ComponentModel.DataAnnotations;
using BuildMart.Models;

namespace BuildMart.ViewModels
{
    /// <summary>Shopping cart page model with calculated subtotal and total.</summary>
    public class CartViewModel
    {
        public int CartId { get; set; }

        public List<CartLineViewModel> Items { get; set; } = new List<CartLineViewModel>();

        public decimal Subtotal => Items.Sum(i => i.LineTotal);

        public decimal ShippingFee => Items.Any() ? (Subtotal >= 1000m ? 0m : 25m) : 0m;

        public decimal Total => Subtotal + ShippingFee;

        public int ItemCount => Items.Sum(i => i.Quantity);

        public bool HasStockIssue => Items.Any(i => i.Quantity > i.StockQuantity);
    }

    public class CartLineViewModel
    {
        public int CartItemId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public string ImageUrl { get; set; }

        public string CategoryName { get; set; }

        public ProductUnit Unit { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public int StockQuantity { get; set; }

        public decimal LineTotal => Quantity * UnitPrice;
    }

    /// <summary>Checkout form. Collects shipping details and payment method.</summary>
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Customer name is required.")]
        [StringLength(120, MinimumLength = 3, ErrorMessage = "Customer name must be between 3 and 120 characters.")]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        [Required(ErrorMessage = "Shipping address is required.")]
        [StringLength(300, MinimumLength = 10, ErrorMessage = "Shipping address must be between 10 and 300 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Shipping Address")]
        public string ShippingAddress { get; set; }

        [Required(ErrorMessage = "Payment method is required.")]
        [Display(Name = "Payment Method")]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Order Notes (optional)")]
        public string Notes { get; set; }

        public CartViewModel Cart { get; set; } = new CartViewModel();
    }

    /// <summary>Projection for the customer order list.</summary>
    public class OrderListViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Order Number")]
        public string OrderNumber { get; set; }

        [Display(Name = "Order Date")]
        public DateTime OrderDate { get; set; }

        [Display(Name = "Total")]
        public decimal TotalAmount { get; set; }

        [Display(Name = "Status")]
        public OrderStatus Status { get; set; }

        [Display(Name = "Payment Status")]
        public PaymentStatus PaymentStatus { get; set; }

        [Display(Name = "Payment Method")]
        public PaymentMethod PaymentMethod { get; set; }

        [Display(Name = "Items")]
        public int ItemCount { get; set; }

        [Display(Name = "Customer")]
        public string CustomerName { get; set; }

        [Display(Name = "Email")]
        public string CustomerEmail { get; set; }
    }

    public class WishlistItemViewModel
    {
        public int WishlistId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public string ImageUrl { get; set; }

        public decimal Price { get; set; }

        public decimal? DiscountPrice { get; set; }

        public string CategoryName { get; set; }

        public string BrandName { get; set; }

        public int StockQuantity { get; set; }

        public ProductUnit Unit { get; set; }

        public DateTime CreatedAt { get; set; }

        public decimal EffectivePrice =>
            DiscountPrice.HasValue && DiscountPrice.Value > 0 && DiscountPrice.Value < Price
                ? DiscountPrice.Value
                : Price;
    }

    public class MyReviewViewModel
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public string ProductImageUrl { get; set; }

        public int Rating { get; set; }

        public string Comment { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool IsApproved { get; set; }
    }
}