using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BuildMart.Models
{
    /// <summary>A single building material product sold by BuildMart.</summary>
    public class Product
    {
        /// <summary>Primary key.</summary>
        public int Id { get; set; }

        [Required(ErrorMessage = "Product name is required.")]
        [StringLength(160, MinimumLength = 3, ErrorMessage = "Product name must be between 3 and 160 characters.")]
        [Display(Name = "Product Name")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 2000 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Description")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Price is required.")]
        [Range(0.01, 1000000, ErrorMessage = "Price must be greater than 0.")]
        [DataType(DataType.Currency)]
        [Display(Name = "Price")]
        public decimal Price { get; set; }

        [Range(0, 1000000, ErrorMessage = "Discount price cannot be negative.")]
        [DataType(DataType.Currency)]
        [Display(Name = "Discount Price")]
        public decimal? DiscountPrice { get; set; }

        [Required(ErrorMessage = "Stock quantity is required.")]
        [Range(0, 1000000, ErrorMessage = "Stock quantity cannot be negative.")]
        [Display(Name = "Stock Quantity")]
        public int StockQuantity { get; set; }

        [Required(ErrorMessage = "Unit is required.")]
        [Display(Name = "Unit")]
        public ProductUnit Unit { get; set; } = ProductUnit.Piece;

        [Required(ErrorMessage = "SKU is required.")]
        [StringLength(40, MinimumLength = 3, ErrorMessage = "SKU must be between 3 and 40 characters.")]
        [Display(Name = "SKU")]
        public string SKU { get; set; }

        [Range(0, 100000, ErrorMessage = "Weight cannot be negative.")]
        [Display(Name = "Weight (kg)")]
        public decimal? Weight { get; set; }

        [StringLength(300)]
        [Display(Name = "Main Image")]
        public string ImageUrl { get; set; }

        [Display(Name = "Featured Product")]
        public bool IsFeatured { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Views")]
        public int ViewCount { get; set; }

        // ---------------- Foreign keys ----------------

        [Required(ErrorMessage = "Category is required.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Brand is required.")]
        [Display(Name = "Brand")]
        public int BrandId { get; set; }

        [Display(Name = "Created On")]
        [DataType(DataType.DateTime)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Last Updated")]
        [DataType(DataType.DateTime)]
        public DateTime? UpdatedAt { get; set; }

        // ---------------- Navigation properties ----------------

        /// <summary>Many-to-One: Product N:1 Category.</summary>
        public Category Category { get; set; }

        /// <summary>Many-to-One: Product N:1 Brand.</summary>
        public Brand Brand { get; set; }

        /// <summary>One-to-Many: Product 1:N ProductImages.</summary>
        public ICollection<ProductImage> ProductImages { get; set; } = new List<ProductImage>();

        /// <summary>Many-to-Many: Product M:N Tag through the ProductTag join entity.</summary>
        public ICollection<ProductTag> ProductTags { get; set; } = new List<ProductTag>();

        /// <summary>One-to-Many: Product 1:N CartItems.</summary>
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

        /// <summary>One-to-Many: Product 1:N OrderItems.</summary>
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        /// <summary>One-to-Many: Product 1:N Reviews.</summary>
        public ICollection<Review> Reviews { get; set; } = new List<Review>();

        /// <summary>One-to-Many: Product 1:N Wishlist entries.</summary>
        public ICollection<Wishlist> WishlistItems { get; set; } = new List<Wishlist>();

        // ---------------- Computed helpers (not mapped to the database) ----------------

        /// <summary>Price actually charged to the customer.</summary>
        [NotMapped]
        public decimal EffectivePrice =>
            DiscountPrice.HasValue && DiscountPrice.Value > 0 && DiscountPrice.Value < Price
                ? DiscountPrice.Value
                : Price;

        /// <summary>Convenience display helper, never persisted to the database.</summary>
        [NotMapped]
        [Display(Name = "Category")]
        public string CategoryName { get; set; }

        /// <summary>Convenience display helper, never persisted to the database.</summary>
        [NotMapped]
        [Display(Name = "Brand")]
        public string BrandName { get; set; }

        [NotMapped]
        public bool HasDiscount =>
            DiscountPrice.HasValue && DiscountPrice.Value > 0 && DiscountPrice.Value < Price;

        [NotMapped]
        public int DiscountPercentage =>
            HasDiscount ? (int)Math.Round((Price - DiscountPrice.Value) / Price * 100m) : 0;
    }
}