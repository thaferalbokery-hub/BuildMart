using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BuildMart.Models;

/// <summary>
/// Building material category, for example Cement, Steel, Bricks, Tiles.
/// Category 1:N Product.
/// </summary>
public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
    [Display(Name = "Category Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    [Display(Name = "Description")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [StringLength(255)]
    [Display(Name = "Category Image")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Created On")]
    [DataType(DataType.DateTime)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation: One-to-Many
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

/// <summary>
/// Manufacturer or brand of a building material product.
/// Brand 1:N Product.
/// </summary>
public class Brand
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Brand name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Brand name must be between 2 and 100 characters.")]
    [Display(Name = "Brand Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    [Display(Name = "Description")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [StringLength(255)]
    [Display(Name = "Brand Logo")]
    public string? LogoUrl { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    // Navigation: One-to-Many
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

/// <summary>
/// A building material product sold by BuildMart.
/// Product N:1 Category, N:1 Brand, 1:N ProductImages, M:N Tags,
/// 1:N CartItems, 1:N OrderItems, 1:N Reviews, 1:N Wishlists.
/// </summary>
public class Product
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Product name must be between 3 and 150 characters.")]
    [Display(Name = "Product Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 2000 characters.")]
    [Display(Name = "Description")]
    [DataType(DataType.MultilineText)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Price is required.")]
    [Range(0.01, 1000000, ErrorMessage = "Price must be between 0.01 and 1,000,000.")]
    [Display(Name = "Price")]
    [DataType(DataType.Currency)]
    public decimal Price { get; set; }

    [Range(0.00, 1000000, ErrorMessage = "Discount price must be between 0 and 1,000,000.")]
    [Display(Name = "Discount Price")]
    [DataType(DataType.Currency)]
    public decimal? DiscountPrice { get; set; }

    [Required(ErrorMessage = "Stock quantity is required.")]
    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
    [Display(Name = "Stock Quantity")]
    public int StockQuantity { get; set; }

    [Required(ErrorMessage = "Unit is required.")]
    [Display(Name = "Unit")]
    public ProductUnit Unit { get; set; } = ProductUnit.Piece;

    [Required(ErrorMessage = "SKU is required.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "SKU must be between 3 and 50 characters.")]
    [Display(Name = "SKU")]
    public string SKU { get; set; } = string.Empty;

    [Range(0.001, 100000, ErrorMessage = "Weight must be greater than zero.")]
    [Display(Name = "Weight (kg)")]
    public decimal Weight { get; set; }

    [StringLength(255)]
    [Display(Name = "Main Image")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Featured Product")]
    public bool IsFeatured { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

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

    // ----- Navigation properties -----
    public Category? Category { get; set; }
    public Brand? Brand { get; set; }
    public ICollection<ProductImage> ProductImages { get; set; } = new List<ProductImage>();
    public ICollection<ProductTag> ProductTags { get; set; } = new List<ProductTag>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Wishlist> WishlistItems { get; set; } = new List<Wishlist>();

    // ----- Computed helpers (not mapped to the database) -----

    [NotMapped]
    public bool HasDiscount => DiscountPrice.HasValue && DiscountPrice.Value > 0 && DiscountPrice.Value < Price;

    [NotMapped]
    [Display(Name = "Effective Price")]
    public decimal EffectivePrice => HasDiscount ? DiscountPrice!.Value : Price;

    [NotMapped]
    [Display(Name = "Discount")]
    public int DiscountPercentage => HasDiscount
        ? (int)Math.Round((Price - DiscountPrice!.Value) / Price * 100m)
        : 0;

    [NotMapped]
    public bool IsOutOfStock => StockQuantity <= 0;
}

/// <summary>
/// Additional gallery image of a product. Product 1:N ProductImage.
/// </summary>
public class ProductImage
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Image URL is required.")]
    [StringLength(255)]
    [Display(Name = "Image")]
    public string ImageUrl { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Product")]
    public int ProductId { get; set; }

    [Display(Name = "Primary Image")]
    public bool IsPrimary { get; set; }

    [Display(Name = "Uploaded On")]
    [DataType(DataType.DateTime)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Product? Product { get; set; }
}

/// <summary>
/// Descriptive tag such as Heavy Duty, Waterproof or Premium.
/// Tag M:N Product through ProductTag.
/// </summary>
public class Tag
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Tag name is required.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tag name must be between 2 and 50 characters.")]
    [Display(Name = "Tag Name")]
    public string Name { get; set; } = string.Empty;

    // Navigation: many-to-many join
    public ICollection<ProductTag> ProductTags { get; set; } = new List<ProductTag>();
}

/// <summary>
/// Explicit join entity implementing the Many-to-Many relationship Product ↔ Tag.
/// Composite primary key (ProductId, TagId).
/// </summary>
public class ProductTag
{
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int TagId { get; set; }
    public Tag? Tag { get; set; }
}