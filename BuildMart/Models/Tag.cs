using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>Descriptive label such as Heavy Duty, Waterproof or Premium.</summary>
    public class Tag
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        [Required(ErrorMessage = "Tag name is required.")]
        [StringLength(60, MinimumLength = 2, ErrorMessage = "Tag name must be between 2 and 60 characters.")]
        [Display(Name = "Tag Name")]
        public string Name { get; set; }

        /// <summary>Many-to-Many: Tag M:N Product through ProductTag.</summary>
        public ICollection<ProductTag> ProductTags { get; set; } = new List<ProductTag>();
    }
}