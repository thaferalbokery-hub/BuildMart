using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BuildMart.Models
{
    /// <summary>
    /// Application user. Extends the ASP.NET Core Identity user with store specific data.
    /// Primary key (Id), UserName, Email, PasswordHash and PhoneNumber are inherited from IdentityUser.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(120, MinimumLength = 3, ErrorMessage = "Full name must be between 3 and 120 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [StringLength(250, ErrorMessage = "Address cannot exceed 250 characters.")]
        [Display(Name = "Address")]
        public string Address { get; set; }

        [Display(Name = "Registered On")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Active Account")]
        public bool IsActive { get; set; } = true;

        // ---------------- Navigation properties ----------------

        /// <summary>One-to-One: every user owns exactly one shopping cart.</summary>
        public Cart Cart { get; set; }

        /// <summary>One-to-Many: a user places many orders.</summary>
        public ICollection<Order> Orders { get; set; } = new List<Order>();

        /// <summary>One-to-Many: a user writes many product reviews.</summary>
        public ICollection<Review> Reviews { get; set; } = new List<Review>();

        /// <summary>One-to-Many: a user saves many wishlist entries.</summary>
        public ICollection<Wishlist> WishlistItems { get; set; } = new List<Wishlist>();
    }
}