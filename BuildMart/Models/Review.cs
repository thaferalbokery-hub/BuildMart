using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>Customer review and star rating for a product.</summary>
    public class Review
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        /// <summary>Foreign key to Product (Product 1:N Reviews).</summary>
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        /// <summary>Foreign key to ApplicationUser (User 1:N Reviews).</summary>
        [Required]
        public string ApplicationUserId { get; set; }

        [Required(ErrorMessage = "Rating is required.")]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Rating")]
        public int Rating { get; set; }

        [Required(ErrorMessage = "Comment is required.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Comment must be between 5 and 1000 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Comment")]
        public string Comment { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Submitted On")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Approved")]
        public bool IsApproved { get; set; }

        public Product Product { get; set; }

        public ApplicationUser ApplicationUser { get; set; }
    }
}