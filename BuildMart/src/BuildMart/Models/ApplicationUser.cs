using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BuildMart.Models;

/// <summary>
/// Application user extending ASP.NET Core Identity.
/// Id, Email, PhoneNumber, PasswordHash and security stamps are inherited from IdentityUser.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Full name must be between 3 and 100 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(250, ErrorMessage = "Address cannot exceed 250 characters.")]
    [Display(Name = "Address")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Registered On")]
    [DataType(DataType.DateTime)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ----- Navigation properties -----

    /// <summary>One-to-One: every customer owns exactly one shopping cart.</summary>
    public Cart? Cart { get; set; }

    /// <summary>One-to-Many: a customer places many orders.</summary>
    public ICollection<Order> Orders { get; set; } = new List<Order>();

    /// <summary>One-to-Many: a customer writes many product reviews.</summary>
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    /// <summary>One-to-Many: a customer saves many wishlist entries.</summary>
    public ICollection<Wishlist> WishlistItems { get; set; } = new List<Wishlist>();
}