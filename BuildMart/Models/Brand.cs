using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>Manufacturer or brand that supplies building materials.</summary>
    public class Brand
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        [Required(ErrorMessage = "Brand name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Brand name must be between 2 and 100 characters.")]
        [Display(Name = "Brand Name")]
        public string Name { get; set; }

        [StringLength(600, ErrorMessage = "Description cannot exceed 600 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [StringLength(300)]
        [Display(Name = "Brand Logo")]
        public string LogoUrl { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created On")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>One-to-Many: Brand 1:N Products.</summary>
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}