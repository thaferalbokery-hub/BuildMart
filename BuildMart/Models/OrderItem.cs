using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>A single purchased line inside an order.</summary>
    public class OrderItem
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        /// <summary>Foreign key to Order.</summary>
        public int OrderId { get; set; }

        /// <summary>Foreign key to Product.</summary>
        public int ProductId { get; set; }

        [StringLength(160)]
        [Display(Name = "Product")]
        public string ProductName { get; set; }

        [Range(1, 10000, ErrorMessage = "Quantity must be at least 1.")]
        [Display(Name = "Quantity")]
        public int Quantity { get; set; }

        [DataType(DataType.Currency)]
        [Display(Name = "Unit Price")]
        public decimal UnitPrice { get; set; }

        [DataType(DataType.Currency)]
        [Display(Name = "Total Price")]
        public decimal TotalPrice { get; set; }

        /// <summary>Many-to-One side of Order 1:N OrderItems.</summary>
        public Order Order { get; set; }

        /// <summary>Many-to-One side of Product 1:N OrderItems.</summary>
        public Product Product { get; set; }
    }
}