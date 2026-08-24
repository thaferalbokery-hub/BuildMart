using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>Building material category, for example Cement, Steel or Tiles.</summary>
    public class Category
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
        [Display(Name = "Category Name")]
        public string Name { get; set; }

        [StringLength(600, ErrorMessage = "Description cannot exceed 600 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [StringLength(300)]
        [Display(Name = "Category Image")]
        public string ImageUrl { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created On")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>One-to-Many: Category 1:N Products.</summary>
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}