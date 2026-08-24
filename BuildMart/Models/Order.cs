using System.ComponentModel.DataAnnotations;

namespace BuildMart.Models
{
    /// <summary>A confirmed customer order.</summary>
    public class Order
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        [StringLength(30)]
        [Display(Name = "Order Number")]
        public string OrderNumber { get; set; }

        /// <summary>Foreign key to ApplicationUser (User 1:N Orders).</summary>
        [Required]
        public string ApplicationUserId { get; set; }

        [Required(ErrorMessage = "Customer name is required.")]
        [StringLength(120)]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Order Date")]
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        [DataType(DataType.Currency)]
        [Display(Name = "Total Amount")]
        public decimal TotalAmount { get; set; }

        [Display(Name = "Order Status")]
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        [Required(ErrorMessage = "Shipping address is required.")]
        [StringLength(300, MinimumLength = 10, ErrorMessage = "Shipping address must be between 10 and 300 characters.")]
        [Display(Name = "Shipping Address")]
        [DataType(DataType.MultilineText)]
        public string ShippingAddress { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [StringLength(30)]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        [Display(Name = "Payment Method")]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

        [Display(Name = "Payment Status")]
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

        [StringLength(500)]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Order Notes")]
        public string Notes { get; set; }

        // ---------------- Navigation properties ----------------

        /// <summary>Many-to-One side of ApplicationUser 1:N Orders.</summary>
        public ApplicationUser ApplicationUser { get; set; }

        /// <summary>One-to-Many: Order 1:N OrderItems.</summary>
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}