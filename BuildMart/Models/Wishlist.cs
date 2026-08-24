using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>
    /// Saved product for a customer. A unique index on (ApplicationUserId, ProductId)
    /// prevents duplicate wishlist entries.
    /// </summary>
    public class Wishlist
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        /// <summary>Foreign key to ApplicationUser.</summary>
        [Required]
        public string ApplicationUserId { get; set; }

        /// <summary>Foreign key to Product.</summary>
        public int ProductId { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Added On")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ApplicationUser ApplicationUser { get; set; }

        public Product Product { get; set; }
    }
}