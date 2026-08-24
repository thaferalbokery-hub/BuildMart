using System.ComponentModel.DataAnnotations;
using BuildMart.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BuildMart.ViewModels
{
    /// <summary>
    /// COLUMN-LEVEL PROJECTION view model.
    /// Only the columns required by product cards and admin lists are selected from
    /// the database with LINQ .Select(); heavy columns such as Description are not loaded.
    /// </summary>
    public class ProductListViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Product Name")]
        public string Name { get; set; }

        [Display(Name = "Price")]
        [DataType(DataType.Currency)]
        public decimal Price { get; set; }

        [Display(Name = "Discount Price")]
        [DataType(DataType.Currency)]
        public decimal? DiscountPrice { get; set; }

        [Display(Name = "Image")]
        public string ImageUrl { get; set; }

        [Display(Name = "Category")]
        public string CategoryName { get; set; }

        [Display(Name = "Brand")]
        public string BrandName { get; set; }

        [Display(Name = "Stock Quantity")]
        public int StockQuantity { get; set; }

        [Display(Name = "Unit")]
        public ProductUnit Unit { get; set; }

        [Display(Name = "SKU")]
        public string SKU { get; set; }

        [Display(Name = "Featured")]
        public bool IsFeatured { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        [Display(Name = "Average Rating")]
        public double AverageRating { get; set; }

        [Display(Name = "Reviews")]
        public int ReviewCount { get; set; }

        public decimal EffectivePrice =>
            DiscountPrice.HasValue && DiscountPrice.Value > 0 && DiscountPrice.Value < Price
                ? DiscountPrice.Value
                : Price;

        public bool HasDiscount =>
            DiscountPrice.HasValue && DiscountPrice.Value > 0 && DiscountPrice.Value < Price;

        public int DiscountPercentage =>
            HasDiscount ? (int)Math.Round((Price - DiscountPrice.Value) / Price * 100m) : 0;

        public StockStatus StockStatus =>
            StockQuantity <= 0 ? Models.StockStatus.OutOfStock
            : StockQuantity <= 10 ? Models.StockStatus.LowStock
            : Models.StockStatus.InStock;
    }

    /// <summary>Search, filter and paging criteria for the product catalog.</summary>
    public class ProductFilterViewModel
    {
        [Display(Name = "Search")]
        public string Keyword { get; set; }

        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Display(Name = "Brand")]
        public int? BrandId { get; set; }

        [Display(Name = "Minimum Price")]
        [Range(0, 1000000, ErrorMessage = "Minimum price cannot be negative.")]
        public decimal? MinPrice { get; set; }

        [Display(Name = "Maximum Price")]
        [Range(0, 1000000, ErrorMessage = "Maximum price cannot be negative.")]
        public decimal? MaxPrice { get; set; }

        [Display(Name = "Unit")]
        public ProductUnit? Unit { get; set; }

        [Display(Name = "Stock Status")]
        public StockStatus? StockStatus { get; set; }

        [Display(Name = "Featured Only")]
        public bool? IsFeatured { get; set; }

        [Display(Name = "Active Only")]
        public bool? IsActive { get; set; }

        [Display(Name = "Sort By")]
        public string SortBy { get; set; } = "newest";

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 12;
    }

    /// <summary>Result of a catalog query: projected items plus filter option lists.</summary>
    public class ProductCatalogViewModel
    {
        public ProductFilterViewModel Filter { get; set; } = new ProductFilterViewModel();

        public List<ProductListViewModel> Products { get; set; } = new List<ProductListViewModel>();

        public List<SelectListItem> Categories { get; set; } = new List<SelectListItem>();

        public List<SelectListItem> Brands { get; set; } = new List<SelectListItem>();

        public int TotalCount { get; set; }

        public int TotalPages { get; set; }

        public int CurrentPage { get; set; } = 1;
    }

    /// <summary>Full details of a single product together with its reviews.</summary>
    public class ProductDetailsViewModel
    {
        public Product Product { get; set; }

        public List<Review> ApprovedReviews { get; set; } = new List<Review>();

        public List<ProductListViewModel> RelatedProducts { get; set; } = new List<ProductListViewModel>();

        public double AverageRating { get; set; }

        public int ReviewCount { get; set; }

        public bool IsInWishlist { get; set; }

        public bool CanReview { get; set; }

        [Range(1, 10000, ErrorMessage = "Quantity must be at least 1.")]
        [Display(Name = "Quantity")]
        public int Quantity { get; set; } = 1;

        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5 stars.")]
        [Display(Name = "Your Rating")]
        public int NewRating { get; set; } = 5;

        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Comment must be between 5 and 1000 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Your Review")]
        public string NewComment { get; set; }
    }

    /// <summary>Create / edit form for administrators, including the image upload field.</summary>
    public class ProductFormViewModel
    {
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

        [Required(ErrorMessage = "Category is required.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Brand is required.")]
        [Display(Name = "Brand")]
        public int BrandId { get; set; }

        [Display(Name = "Featured Product")]
        public bool IsFeatured { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Main Image")]
        public IFormFile ImageFile { get; set; }

        [Display(Name = "Gallery Images")]
        public List<IFormFile> GalleryFiles { get; set; } = new List<IFormFile>();

        public string ExistingImageUrl { get; set; }

        [Display(Name = "Tags")]
        public List<int> SelectedTagIds { get; set; } = new List<int>();

        public List<SelectListItem> Categories { get; set; } = new List<SelectListItem>();

        public List<SelectListItem> Brands { get; set; } = new List<SelectListItem>();

        public List<SelectListItem> AvailableTags { get; set; } = new List<SelectListItem>();

        public List<ProductImage> ExistingGallery { get; set; } = new List<ProductImage>();
    }
}