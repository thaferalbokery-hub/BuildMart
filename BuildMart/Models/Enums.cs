using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>
    /// Measurement units used for building materials.
    /// Stored in SQL Server as text (see ApplicationDbContext Fluent API conversion).
    /// </summary>
    public enum ProductUnit
    {
        [Display(Name = "Piece")]
        Piece = 1,

        [Display(Name = "Bag")]
        Bag = 2,

        [Display(Name = "Box")]
        Box = 3,

        [Display(Name = "Meter")]
        Meter = 4,

        [Display(Name = "Square Meter")]
        SquareMeter = 5,

        [Display(Name = "Ton")]
        Ton = 6,

        [Display(Name = "Kilogram")]
        Kilogram = 7,

        [Display(Name = "Liter")]
        Liter = 8,

        [Display(Name = "Roll")]
        Roll = 9,

        [Display(Name = "Bundle")]
        Bundle = 10
    }

    /// <summary>Life cycle of a customer order.</summary>
    public enum OrderStatus
    {
        [Display(Name = "Pending")]
        Pending = 1,

        [Display(Name = "Confirmed")]
        Confirmed = 2,

        [Display(Name = "Processing")]
        Processing = 3,

        [Display(Name = "Shipped")]
        Shipped = 4,

        [Display(Name = "Delivered")]
        Delivered = 5,

        [Display(Name = "Cancelled")]
        Cancelled = 6
    }

    /// <summary>Supported payment methods at checkout.</summary>
    public enum PaymentMethod
    {
        [Display(Name = "Cash on Delivery")]
        CashOnDelivery = 1,

        [Display(Name = "Bank Transfer")]
        BankTransfer = 2
    }

    /// <summary>Payment state of an order.</summary>
    public enum PaymentStatus
    {
        [Display(Name = "Unpaid")]
        Unpaid = 1,

        [Display(Name = "Paid")]
        Paid = 2,

        [Display(Name = "Refunded")]
        Refunded = 3
    }

    /// <summary>Derived stock state, used by inventory screens and filters.</summary>
    public enum StockStatus
    {
        [Display(Name = "In Stock")]
        InStock = 1,

        [Display(Name = "Low Stock")]
        LowStock = 2,

        [Display(Name = "Out of Stock")]
        OutOfStock = 3
    }
}