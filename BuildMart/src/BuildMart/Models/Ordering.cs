using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BuildMart.Models;

/// <summary>
/// A customer order. ApplicationUser 1:N Order, Order 1:N OrderItem.
/// </summary>
public class Order
{
    public int Id { get; set; }

    [StringLength(30)]
    [Display(Name = "Order Number")]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Customer")]
    public string ApplicationUserId { get; set; } = string.Empty;

    [Display(Name = "Order Date")]
    [DataType(DataType.DateTime)]
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "Total Amount")]
    [DataType(DataType.Currency)]
    [Range(0, double.MaxValue)]
    public decimal TotalAmount { get; set; }

    [Display(Name = "Order Status")]
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Customer name must be between 3 and 100 characters.")]
    [Display(Name = "Customer Name")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Shipping address is required.")]
    [StringLength(250, MinimumLength = 10, ErrorMessage = "Shipping address must be between 10 and 250 characters.")]
    [Display(Name = "Shipping Address")]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(30)]
    [Display(Name = "Phone Number")]
    [DataType(DataType.PhoneNumber)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Payment method is required.")]
    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

    [Display(Name = "Payment Status")]
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    [Display(Name = "Order Notes")]
    [DataType(DataType.MultilineText)]
    public string? Notes { get; set; }

    // Navigation
    public ApplicationUser? User { get; set; }
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    [NotMapped]
    public int TotalItems => OrderItems.Sum(i => i.Quantity);

    /// <summary>Only Pending or Confirmed orders may be cancelled by the customer.</summary>
    [NotMapped]
    public bool CanBeCancelled => Status == OrderStatus.Pending || Status == OrderStatus.Confirmed;
}

/// <summary>
/// A single ordered product line. Order 1:N OrderItem, Product 1:N OrderItem.
/// UnitPrice and TotalPrice are persisted so historical invoices never change
/// when the product price is later updated.
/// </summary>
public class OrderItem
{
    public int Id { get; set; }

    [Required]
    public int OrderId { get; set; }

    [Required]
    [Display(Name = "Product")]
    public int ProductId { get; set; }

    [Required]
    [Range(1, 10000, ErrorMessage = "Quantity must be between 1 and 10,000.")]
    [Display(Name = "Quantity")]
    public int Quantity { get; set; }

    [Required]
    [Display(Name = "Unit Price")]
    [DataType(DataType.Currency)]
    public decimal UnitPrice { get; set; }

    [Required]
    [Display(Name = "Total Price")]
    [DataType(DataType.Currency)]
    public decimal TotalPrice { get; set; }

    // Navigation
    public Order? Order { get; set; }
    public Product? Product { get; set; }
}