using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BuildMart.Models;

/// <summary>
/// Shopping cart. One-to-One with ApplicationUser (unique index on ApplicationUserId).
/// Cart 1:N CartItem.
/// </summary>
public class Cart
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Customer")]
    public string ApplicationUserId { get; set; } = string.Empty;

    [Display(Name = "Created On")]
    [DataType(DataType.DateTime)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ApplicationUser? User { get; set; }
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    [NotMapped]
    public decimal Subtotal => CartItems.Sum(i => i.UnitPrice * i.Quantity);

    [NotMapped]
    public int TotalItems => CartItems.Sum(i => i.Quantity);
}

/// <summary>
/// A single line of a shopping cart. Cart 1:N CartItem, Product 1:N CartItem.
/// </summary>
public class CartItem
{
    public int Id { get; set; }

    [Required]
    public int CartId { get; set; }

    [Required]
    [Display(Name = "Product")]
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Quantity is required.")]
    [Range(1, 10000, ErrorMessage = "Quantity must be between 1 and 10,000.")]
    [Display(Name = "Quantity")]
    public int Quantity { get; set; } = 1;

    [Required]
    [Range(0.01, 1000000, ErrorMessage = "Unit price must be greater than zero.")]
    [Display(Name = "Unit Price")]
    [DataType(DataType.Currency)]
    public decimal UnitPrice { get; set; }

    // Navigation
    public Cart? Cart { get; set; }
    public Product? Product { get; set; }

    [NotMapped]
    [Display(Name = "Line Total")]
    public decimal LineTotal => UnitPrice * Quantity;
}

/// <summary>
/// Saved product for later purchase.
/// Unique index (ApplicationUserId, ProductId) prevents duplicate wishlist entries.
/// </summary>
public class Wishlist
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Customer")]
    public string ApplicationUserId { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Product")]
    public int ProductId { get; set; }

    [Display(Name = "Added On")]
    [DataType(DataType.DateTime)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ApplicationUser? User { get; set; }
    public Product? Product { get; set; }
}

/// <summary>
/// Customer review of a product, moderated by an administrator.
/// Unique index (ProductId, ApplicationUserId): one review per customer per product.
/// </summary>
public class Review
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Product")]
    public int ProductId { get; set; }

    [Required]
    [Display(Name = "Customer")]
    public string ApplicationUserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Rating is required.")]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
    [Display(Name = "Rating")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Comment is required.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Comment must be between 5 and 1000 characters.")]
    [Display(Name = "Comment")]
    [DataType(DataType.MultilineText)]
    public string Comment { get; set; } = string.Empty;

    [Display(Name = "Submitted On")]
    [DataType(DataType.DateTime)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Approved")]
    public bool IsApproved { get; set; }

    // Navigation
    public Product? Product { get; set; }
    public ApplicationUser? User { get; set; }
}