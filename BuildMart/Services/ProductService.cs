using BuildMart.Data;
using BuildMart.Models;
using BuildMart.Repositories;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface IProductService
    {
        Task<ProductCatalogViewModel> SearchAsync(ProductFilterViewModel filter, bool adminMode = false);

        Task<ProductDetailsViewModel> GetDetailsAsync(int id, string userId);

        Task<Product> GetByIdAsync(int id);

        Task<ProductFormViewModel> BuildFormAsync(int? id);

        Task<int> CreateAsync(ProductFormViewModel model);

        Task<bool> UpdateAsync(ProductFormViewModel model);

        Task<bool> DeleteAsync(int id);

        Task<List<ProductListViewModel>> GetFeaturedAsync(int take);

        Task<List<ProductListViewModel>> GetPopularAsync(int take);

        Task<List<ProductListViewModel>> GetBestSellersAsync(int take);

        Task<bool> AddGalleryImageAsync(int productId, Microsoft.AspNetCore.Http.IFormFile file, bool isPrimary);

        Task<bool> DeleteGalleryImageAsync(int imageId);

        Task<bool> SetPrimaryImageAsync(int imageId);

        Task IncrementViewCountAsync(int productId);
    }

    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _context;
        private readonly IProductRepository _products;
        private readonly IFileStorageService _files;

        private const string ProductImageFolder = "products";

        public ProductService(
            ApplicationDbContext context,
            IProductRepository products,
            IFileStorageService files)
        {
            _context = context;
            _products = products;
            _files = files;
        }

        /// <summary>
        /// Complete LINQ search and filter pipeline.
        /// Demonstrates ROW-LEVEL filtering with Where() and
        /// COLUMN-LEVEL projection with Select() into ProductListViewModel.
        /// </summary>
        public async Task<ProductCatalogViewModel> SearchAsync(ProductFilterViewModel filter, bool adminMode = false)
        {
            filter ??= new ProductFilterViewModel();
            if (filter.Page < 1) filter.Page = 1;
            if (filter.PageSize < 1) filter.PageSize = 12;

            IQueryable<Product> query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .AsQueryable();

            // Customers only ever see active products (row-level filtering).
            if (!adminMode)
            {
                query = query.Where(p => p.IsActive);
            }
            else if (filter.IsActive.HasValue)
            {
                query = query.Where(p => p.IsActive == filter.IsActive.Value);
            }

            // Keyword search across name, SKU, description and brand name.
            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim();
                query = query.Where(p =>
                    p.Name.Contains(keyword) ||
                    p.SKU.Contains(keyword) ||
                    p.Description.Contains(keyword) ||
                    p.Brand.Name.Contains(keyword) ||
                    p.Category.Name.Contains(keyword));
            }

            // Category filter: products.Where(p => p.CategoryId == categoryId)
            if (filter.CategoryId.HasValue && filter.CategoryId.Value > 0)
            {
                query = query.Where(p => p.CategoryId == filter.CategoryId.Value);
            }

            // Brand filter
            if (filter.BrandId.HasValue && filter.BrandId.Value > 0)
            {
                query = query.Where(p => p.BrandId == filter.BrandId.Value);
            }

            // Price range: products.Where(p => p.Price >= minPrice && p.Price <= maxPrice)
            if (filter.MinPrice.HasValue)
            {
                query = query.Where(p => p.Price >= filter.MinPrice.Value);
            }

            if (filter.MaxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= filter.MaxPrice.Value);
            }

            // Unit filter
            if (filter.Unit.HasValue)
            {
                query = query.Where(p => p.Unit == filter.Unit.Value);
            }

            // Stock status filter: products.Where(p => p.StockQuantity > 0)
            if (filter.StockStatus.HasValue)
            {
                switch (filter.StockStatus.Value)
                {
                    case StockStatus.InStock:
                        query = query.Where(p => p.StockQuantity > 10);
                        break;
                    case StockStatus.LowStock:
                        query = query.Where(p => p.StockQuantity > 0 && p.StockQuantity <= 10);
                        break;
                    case StockStatus.OutOfStock:
                        query = query.Where(p => p.StockQuantity <= 0);
                        break;
                }
            }

            // Featured filter
            if (filter.IsFeatured.HasValue)
            {
                query = query.Where(p => p.IsFeatured == filter.IsFeatured.Value);
            }

            // Sorting
            query = filter.SortBy switch
            {
                "price_asc" => query.OrderBy(p => p.DiscountPrice ?? p.Price),
                "price_desc" => query.OrderByDescending(p => p.DiscountPrice ?? p.Price),
                "name_asc" => query.OrderBy(p => p.Name),
                "name_desc" => query.OrderByDescending(p => p.Name),
                "stock_desc" => query.OrderByDescending(p => p.StockQuantity),
                "popular" => query.OrderByDescending(p => p.ViewCount),
                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            var totalCount = await query.CountAsync();

            // COLUMN-LEVEL PROJECTION: only the required columns leave the database.
            var items = await query
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(p => new ProductListViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name,
                    BrandName = p.Brand.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit,
                    SKU = p.SKU,
                    IsFeatured = p.IsFeatured,
                    IsActive = p.IsActive,
                    ReviewCount = p.Reviews.Count(r => r.IsApproved),
                    AverageRating = p.Reviews.Where(r => r.IsApproved).Any()
                        ? p.Reviews.Where(r => r.IsApproved).Average(r => r.Rating)
                        : 0
                })
                .ToListAsync();

            return new ProductCatalogViewModel
            {
                Filter = filter,
                Products = items,
                TotalCount = totalCount,
                CurrentPage = filter.Page,
                TotalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize),
                Categories = await GetCategorySelectListAsync(),
                Brands = await GetBrandSelectListAsync()
            };
        }

        /// <summary>Product details page: uses Include / ThenInclude eager loading.</summary>
        public async Task<ProductDetailsViewModel> GetDetailsAsync(int id, string userId)
        {
            var product = await _products.GetProductWithDetailsAsync(id);
            if (product == null)
            {
                return null;
            }

            var approvedReviews = product.Reviews
                .Where(r => r.IsApproved)
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

            var related = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != product.Id)
                .OrderByDescending(p => p.IsFeatured)
                .Take(4)
                .Select(p => new ProductListViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name,
                    BrandName = p.Brand.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit
                })
                .ToListAsync();

            var isInWishlist = false;
            var canReview = false;

            if (!string.IsNullOrEmpty(userId))
            {
                isInWishlist = await _context.Wishlists
                    .AnyAsync(w => w.ApplicationUserId == userId && w.ProductId == id);

                // A customer may review a product they have purchased and not reviewed yet.
                var hasPurchased = await _context.OrderItems
                    .AnyAsync(oi => oi.ProductId == id && oi.Order.ApplicationUserId == userId);

                var hasReviewed = await _context.Reviews
                    .AnyAsync(r => r.ProductId == id && r.ApplicationUserId == userId);

                canReview = hasPurchased && !hasReviewed;
            }

            return new ProductDetailsViewModel
            {
                Product = product,
                ApprovedReviews = approvedReviews,
                RelatedProducts = related,
                ReviewCount = approvedReviews.Count,
                AverageRating = approvedReviews.Any() ? approvedReviews.Average(r => r.Rating) : 0,
                IsInWishlist = isInWishlist,
                CanReview = canReview
            };
        }

        public async Task<Product> GetByIdAsync(int id) => await _products.GetProductWithDetailsAsync(id);

        public async Task<ProductFormViewModel> BuildFormAsync(int? id)
        {
            var model = new ProductFormViewModel
            {
                Categories = await GetCategorySelectListAsync(),
                Brands = await GetBrandSelectListAsync(),
                AvailableTags = await GetTagSelectListAsync()
            };

            if (id.HasValue)
            {
                var product = await _context.Products
                    .Include(p => p.ProductImages)
                    .Include(p => p.ProductTags)
                    .FirstOrDefaultAsync(p => p.Id == id.Value);

                if (product == null)
                {
                    return null;
                }

                model.Id = product.Id;
                model.Name = product.Name;
                model.Description = product.Description;
                model.Price = product.Price;
                model.DiscountPrice = product.DiscountPrice;
                model.StockQuantity = product.StockQuantity;
                model.Unit = product.Unit;
                model.SKU = product.SKU;
                model.Weight = product.Weight;
                model.CategoryId = product.CategoryId;
                model.BrandId = product.BrandId;
                model.IsFeatured = product.IsFeatured;
                model.IsActive = product.IsActive;
                model.ExistingImageUrl = product.ImageUrl;
                model.ExistingGallery = product.ProductImages.OrderByDescending(i => i.IsPrimary).ToList();
                model.SelectedTagIds = product.ProductTags.Select(pt => pt.TagId).ToList();
            }

            return model;
        }

        public async Task<int> CreateAsync(ProductFormViewModel model)
        {
            var product = new Product
            {
                Name = model.Name.Trim(),
                Description = model.Description.Trim(),
                Price = model.Price,
                DiscountPrice = model.DiscountPrice,
                StockQuantity = model.StockQuantity,
                Unit = model.Unit,
                SKU = model.SKU.Trim().ToUpperInvariant(),
                Weight = model.Weight,
                CategoryId = model.CategoryId,
                BrandId = model.BrandId,
                IsFeatured = model.IsFeatured,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            product.ImageUrl = await _files.SaveImageAsync(model.ImageFile, ProductImageFolder);

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            // Many-to-Many: create ProductTag join rows.
            if (model.SelectedTagIds != null && model.SelectedTagIds.Any())
            {
                foreach (var tagId in model.SelectedTagIds.Distinct())
                {
                    _context.ProductTags.Add(new ProductTag { ProductId = product.Id, TagId = tagId });
                }
            }

            // Primary gallery entry mirrors the main image.
            if (!string.IsNullOrEmpty(product.ImageUrl))
            {
                _context.ProductImages.Add(new ProductImage
                {
                    ProductId = product.Id,
                    ImageUrl = product.ImageUrl,
                    IsPrimary = true
                });
            }

            // Additional gallery uploads.
            if (model.GalleryFiles != null)
            {
                foreach (var file in model.GalleryFiles.Where(f => f != null && f.Length > 0))
                {
                    var url = await _files.SaveImageAsync(file, ProductImageFolder);
                    if (!string.IsNullOrEmpty(url))
                    {
                        _context.ProductImages.Add(new ProductImage
                        {
                            ProductId = product.Id,
                            ImageUrl = url,
                            IsPrimary = false
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();
            return product.Id;
        }

        public async Task<bool> UpdateAsync(ProductFormViewModel model)
        {
            var product = await _context.Products
                .Include(p => p.ProductTags)
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.Id == model.Id);

            if (product == null)
            {
                return false;
            }

            product.Name = model.Name.Trim();
            product.Description = model.Description.Trim();
            product.Price = model.Price;
            product.DiscountPrice = model.DiscountPrice;
            product.StockQuantity = model.StockQuantity;
            product.Unit = model.Unit;
            product.SKU = model.SKU.Trim().ToUpperInvariant();
            product.Weight = model.Weight;
            product.CategoryId = model.CategoryId;
            product.BrandId = model.BrandId;
            product.IsFeatured = model.IsFeatured;
            product.IsActive = model.IsActive;
            product.UpdatedAt = DateTime.UtcNow;

            // IMAGE UPDATE: store the new file and delete the obsolete one.
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var oldUrl = product.ImageUrl;
                product.ImageUrl = await _files.ReplaceImageAsync(model.ImageFile, oldUrl, ProductImageFolder);

                var mirrored = product.ProductImages.FirstOrDefault(i => i.ImageUrl == oldUrl);
                if (mirrored != null)
                {
                    mirrored.ImageUrl = product.ImageUrl;
                }
                else if (!string.IsNullOrEmpty(product.ImageUrl))
                {
                    _context.ProductImages.Add(new ProductImage
                    {
                        ProductId = product.Id,
                        ImageUrl = product.ImageUrl,
                        IsPrimary = true
                    });
                }
            }

            // Additional gallery uploads.
            if (model.GalleryFiles != null)
            {
                foreach (var file in model.GalleryFiles.Where(f => f != null && f.Length > 0))
                {
                    var url = await _files.SaveImageAsync(file, ProductImageFolder);
                    if (!string.IsNullOrEmpty(url))
                    {
                        _context.ProductImages.Add(new ProductImage
                        {
                            ProductId = product.Id,
                            ImageUrl = url,
                            IsPrimary = false
                        });
                    }
                }
            }

            // Refresh the Many-to-Many join rows.
            _context.ProductTags.RemoveRange(product.ProductTags);
            if (model.SelectedTagIds != null)
            {
                foreach (var tagId in model.SelectedTagIds.Distinct())
                {
                    _context.ProductTags.Add(new ProductTag { ProductId = product.Id, TagId = tagId });
                }
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductImages)
                .Include(p => p.OrderItems)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return false;
            }

            // Products that were already purchased are deactivated to keep order history valid.
            if (product.OrderItems.Any())
            {
                product.IsActive = false;
                product.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return true;
            }

            // IMAGE DELETE: remove every physical file that belongs to this product.
            foreach (var image in product.ProductImages)
            {
                _files.DeleteImage(image.ImageUrl);
            }
            _files.DeleteImage(product.ImageUrl);

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<ProductListViewModel>> GetFeaturedAsync(int take)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive && p.IsFeatured)
                .OrderByDescending(p => p.CreatedAt)
                .Take(take)
                .Select(p => new ProductListViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name,
                    BrandName = p.Brand.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit,
                    ReviewCount = p.Reviews.Count(r => r.IsApproved),
                    AverageRating = p.Reviews.Where(r => r.IsApproved).Any()
                        ? p.Reviews.Where(r => r.IsApproved).Average(r => r.Rating)
                        : 0
                })
                .ToListAsync();
        }

        public async Task<List<ProductListViewModel>> GetPopularAsync(int take)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive && p.StockQuantity > 0)
                .OrderByDescending(p => p.ViewCount)
                .ThenByDescending(p => p.Reviews.Count)
                .Take(take)
                .Select(p => new ProductListViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name,
                    BrandName = p.Brand.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit,
                    ReviewCount = p.Reviews.Count(r => r.IsApproved),
                    AverageRating = p.Reviews.Where(r => r.IsApproved).Any()
                        ? p.Reviews.Where(r => r.IsApproved).Average(r => r.Rating)
                        : 0
                })
                .ToListAsync();
        }

        public async Task<List<ProductListViewModel>> GetBestSellersAsync(int take)
        {
            var ranking = await _context.OrderItems
                .GroupBy(oi => oi.ProductId)
                .Select(g => new { ProductId = g.Key, Sold = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.Sold)
                .Take(take)
                .ToListAsync();

            var ids = ranking.Select(r => r.ProductId).ToList();

            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => ids.Contains(p.Id) && p.IsActive)
                .Select(p => new ProductListViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name,
                    BrandName = p.Brand.Name,
                    StockQuantity = p.StockQuantity,
                    Unit = p.Unit,
                    ReviewCount = p.Reviews.Count(r => r.IsApproved),
                    AverageRating = p.Reviews.Where(r => r.IsApproved).Any()
                        ? p.Reviews.Where(r => r.IsApproved).Average(r => r.Rating)
                        : 0
                })
                .ToListAsync();

            return products.OrderBy(p => ids.IndexOf(p.Id)).ToList();
        }

        public async Task<bool> AddGalleryImageAsync(int productId, Microsoft.AspNetCore.Http.IFormFile file, bool isPrimary)
        {
            var product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null || file == null || file.Length == 0)
            {
                return false;
            }

            var url = await _files.SaveImageAsync(file, ProductImageFolder);
            if (string.IsNullOrEmpty(url))
            {
                return false;
            }

            if (isPrimary)
            {
                foreach (var existing in product.ProductImages)
                {
                    existing.IsPrimary = false;
                }
                product.ImageUrl = url;
                product.UpdatedAt = DateTime.UtcNow;
            }

            _context.ProductImages.Add(new ProductImage
            {
                ProductId = productId,
                ImageUrl = url,
                IsPrimary = isPrimary
            });

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteGalleryImageAsync(int imageId)
        {
            var image = await _context.ProductImages
                .Include(i => i.Product)
                .FirstOrDefaultAsync(i => i.Id == imageId);

            if (image == null)
            {
                return false;
            }

            var wasMainImage = image.Product != null && image.Product.ImageUrl == image.ImageUrl;

            _files.DeleteImage(image.ImageUrl);
            _context.ProductImages.Remove(image);
            await _context.SaveChangesAsync();

            if (wasMainImage)
            {
                var fallback = await _context.ProductImages
                    .Where(i => i.ProductId == image.ProductId)
                    .OrderByDescending(i => i.IsPrimary)
                    .FirstOrDefaultAsync();

                var product = await _context.Products.FindAsync(image.ProductId);
                if (product != null)
                {
                    product.ImageUrl = fallback?.ImageUrl;
                    product.UpdatedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
            }

            return true;
        }

        public async Task<bool> SetPrimaryImageAsync(int imageId)
        {
            var image = await _context.ProductImages.FindAsync(imageId);
            if (image == null)
            {
                return false;
            }

            var siblings = await _context.ProductImages
                .Where(i => i.ProductId == image.ProductId)
                .ToListAsync();

            foreach (var sibling in siblings)
            {
                sibling.IsPrimary = sibling.Id == imageId;
            }

            var product = await _context.Products.FindAsync(image.ProductId);
            if (product != null)
            {
                product.ImageUrl = image.ImageUrl;
                product.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task IncrementViewCountAsync(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product != null)
            {
                product.ViewCount += 1;
                await _context.SaveChangesAsync();
            }
        }

        private async Task<List<SelectListItem>> GetCategorySelectListAsync()
        {
            return await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
                .ToListAsync();
        }

        private async Task<List<SelectListItem>> GetBrandSelectListAsync()
        {
            return await _context.Brands
                .Where(b => b.IsActive)
                .OrderBy(b => b.Name)
                .Select(b => new SelectListItem { Value = b.Id.ToString(), Text = b.Name })
                .ToListAsync();
        }

        private async Task<List<SelectListItem>> GetTagSelectListAsync()
        {
            return await _context.Tags
                .OrderBy(t => t.Name)
                .Select(t => new SelectListItem { Value = t.Id.ToString(), Text = t.Name })
                .ToListAsync();
        }
    }
}