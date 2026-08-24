using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>
    /// Shopping cart. One-to-One with ApplicationUser: each customer owns exactly one cart.
    /// </summary>
    public class Cart
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        /// <summary>Foreign key to ApplicationUser, unique index enforces the 1:1 relationship.</summary>
        [Required]
        public string ApplicationUserId { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Created On")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Principal side of the One-to-One relationship.</summary>
        public ApplicationUser ApplicationUser { get; set; }

        /// <summary>One-to-Many: Cart 1:N CartItems.</summary>
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    }
}