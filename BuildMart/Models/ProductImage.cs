using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>Additional gallery image belonging to a product.</summary>
    public class ProductImage
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        [Required(ErrorMessage = "Image path is required.")]
        [StringLength(300)]
        [Display(Name = "Image")]
        public string ImageUrl { get; set; }

        /// <summary>Foreign key to Product.</summary>
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        [Display(Name = "Primary Image")]
        public bool IsPrimary { get; set; }

        [Display(Name = "Uploaded On")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Many-to-One side of Product 1:N ProductImages.</summary>
        public Product Product { get; set; }
    }
}