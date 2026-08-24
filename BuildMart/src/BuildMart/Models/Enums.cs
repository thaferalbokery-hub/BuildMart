using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models;

/// <summary>
/// Selling unit of a building material product.
/// </summary>
public enum ProductUnit
{
    [Display(Name = "Piece")] Piece = 1,
    [Display(Name = "Bag")] Bag = 2,
    [Display(Name = "Box")] Box = 3,
    [Display(Name = "Meter")] Meter = 4,
    [Display(Name = "Square Meter")] SquareMeter = 5,
    [Display(Name = "Ton")] Ton = 6,
    [Display(Name = "Kilogram")] Kilogram = 7,
    [Display(Name = "Liter")] Liter = 8
}

/// <summary>
/// Lifecycle of a customer order.
/// </summary>
public enum OrderStatus
{
    [Display(Name = "Pending")] Pending = 1,
    [Display(Name = "Confirmed")] Confirmed = 2,
    [Display(Name = "Processing")] Processing = 3,
    [Display(Name = "Shipped")] Shipped = 4,
    [Display(Name = "Delivered")] Delivered = 5,
    [Display(Name = "Cancelled")] Cancelled = 6
}

/// <summary>
/// Payment methods supported by the store.
/// </summary>
public enum PaymentMethod
{
    [Display(Name = "Cash on Delivery")] CashOnDelivery = 1,
    [Display(Name = "Bank Transfer")] BankTransfer = 2
}

/// <summary>
/// Settlement state of an order payment.
/// </summary>
public enum PaymentStatus
{
    [Display(Name = "Unpaid")] Unpaid = 1,
    [Display(Name = "Paid")] Paid = 2,
    [Display(Name = "Refunded")] Refunded = 3
}

/// <summary>
/// Strongly typed store configuration bound from appsettings.json.
/// </summary>
public class StoreSettings
{
    public string StoreName { get; set; } = "BuildMart Building Materials Store";
    public string ContactEmail { get; set; } = "support@buildmart.com";
    public string ContactPhone { get; set; } = "+1 555 0100 220";
    public string StoreAddress { get; set; } = string.Empty;
    public decimal ShippingFee { get; set; } = 25.00m;
    public int LowStockThreshold { get; set; } = 10;
    public int MaxImageSizeMb { get; set; } = 5;
}

/// <summary>
/// Application role names used with [Authorize(Roles = ...)].
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}