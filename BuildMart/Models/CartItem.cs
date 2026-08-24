using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BuildMart.Models
{
    /// <summary>A single line inside a shopping cart.</summary>
    public class CartItem
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        /// <summary>Foreign key to Cart.</summary>
        public int CartId { get; set; }

        /// <summary>Foreign key to Product.</summary>
        public int ProductId { get; set; }

        [Required]
        [Range(1, 10000, ErrorMessage = "Quantity must be at least 1.")]
        [Display(Name = "Quantity")]
        public int Quantity { get; set; }

        [DataType(DataType.Currency)]
        [Display(Name = "Unit Price")]
        public decimal UnitPrice { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Many-to-One side of Cart 1:N CartItems.</summary>
        public Cart Cart { get; set; }

        /// <summary>Many-to-One side of Product 1:N CartItems.</summary>
        public Product Product { get; set; }

        /// <summary>Line total, calculated in memory.</summary>
        [NotMapped]
        [Display(Name = "Line Total")]
        public decimal LineTotal => Quantity * UnitPrice;
    }
}