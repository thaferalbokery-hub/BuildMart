using BuildMart.Data;
using BuildMart.Models;
using BuildMart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface IBrandService
    {
        Task<List<Brand>> GetActiveBrandsAsync();

        Task<List<Brand>> GetAllAsync();

        Task<Brand> GetByIdAsync(int id);

        Task<Brand> GetWithProductsAsync(int id);

        Task<BrandFormViewModel> BuildFormAsync(int? id);

        Task<int> CreateAsync(BrandFormViewModel model);

        Task<bool> UpdateAsync(BrandFormViewModel model);

        Task<(bool Success, string Message)> DeleteAsync(int id);

        Task<bool> NameExistsAsync(string name, int? excludeId = null);
    }

    public class BrandService : IBrandService
    {
        private const string Folder = "brands";

        private readonly ApplicationDbContext _context;
        private readonly IFileStorageService _files;

        public BrandService(ApplicationDbContext context, IFileStorageService files)
        {
            _context = context;
            _files = files;
        }

        public async Task<List<Brand>> GetActiveBrandsAsync()
        {
            return await _context.Brands
                .Where(b => b.IsActive)
                .OrderBy(b => b.Name)
                .ToListAsync();
        }

        public async Task<List<Brand>> GetAllAsync()
        {
            return await _context.Brands
                .Include(b => b.Products)
                .OrderBy(b => b.Name)
                .ToListAsync();
        }

        public async Task<Brand> GetByIdAsync(int id) => await _context.Brands.FindAsync(id);

        /// <summary>Eager loading: Brand -> Products -> Category.</summary>
        public async Task<Brand> GetWithProductsAsync(int id)
        {
            return await _context.Brands
                .Include(b => b.Products)
                    .ThenInclude(p => p.Category)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<BrandFormViewModel> BuildFormAsync(int? id)
        {
            if (!id.HasValue)
            {
                return new BrandFormViewModel();
            }

            var brand = await _context.Brands
                .Include(b => b.Products)
                .FirstOrDefaultAsync(b => b.Id == id.Value);

            if (brand == null)
            {
                return null;
            }

            return new BrandFormViewModel
            {
                Id = brand.Id,
                Name = brand.Name,
                Description = brand.Description,
                IsActive = brand.IsActive,
                ExistingLogoUrl = brand.LogoUrl,
                ProductCount = brand.Products.Count
            };
        }

        public async Task<int> CreateAsync(BrandFormViewModel model)
        {
            var brand = new Brand
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow,
                LogoUrl = await _files.SaveImageAsync(model.LogoFile, Folder)
            };

            _context.Brands.Add(brand);
            await _context.SaveChangesAsync();
            return brand.Id;
        }

        public async Task<bool> UpdateAsync(BrandFormViewModel model)
        {
            var brand = await _context.Brands.FindAsync(model.Id);
            if (brand == null)
            {
                return false;
            }

            brand.Name = model.Name.Trim();
            brand.Description = model.Description?.Trim();
            brand.IsActive = model.IsActive;

            if (model.LogoFile != null && model.LogoFile.Length > 0)
            {
                brand.LogoUrl = await _files.ReplaceImageAsync(model.LogoFile, brand.LogoUrl, Folder);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var brand = await _context.Brands
                .Include(b => b.Products)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (brand == null)
            {
                return (false, "Brand not found.");
            }

            if (brand.Products.Any())
            {
                return (false, $"This brand cannot be deleted because {brand.Products.Count} product(s) are assigned to it. Move or delete those products first.");
            }

            _files.DeleteImage(brand.LogoUrl);
            _context.Brands.Remove(brand);
            await _context.SaveChangesAsync();
            return (true, "Brand deleted successfully.");
        }

        public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            var trimmed = name.Trim();
            return await _context.Brands
                .AnyAsync(b => b.Name == trimmed && (!excludeId.HasValue || b.Id != excludeId.Value));
        }
    }
}