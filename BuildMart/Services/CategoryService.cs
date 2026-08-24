using BuildMart.Data;
using BuildMart.Models;
using BuildMart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface ICategoryService
    {
        Task<List<Category>> GetActiveCategoriesAsync();

        Task<List<Category>> GetAllAsync();

        Task<Category> GetByIdAsync(int id);

        Task<Category> GetWithProductsAsync(int id);

        Task<CategoryFormViewModel> BuildFormAsync(int? id);

        Task<int> CreateAsync(CategoryFormViewModel model);

        Task<bool> UpdateAsync(CategoryFormViewModel model);

        Task<(bool Success, string Message)> DeleteAsync(int id);

        Task<Dictionary<int, int>> GetProductCountsAsync();

        Task<bool> NameExistsAsync(string name, int? excludeId = null);
    }

    public class CategoryService : ICategoryService
    {
        private const string Folder = "categories";

        private readonly ApplicationDbContext _context;
        private readonly IFileStorageService _files;

        public CategoryService(ApplicationDbContext context, IFileStorageService files)
        {
            _context = context;
            _files = files;
        }

        public async Task<List<Category>> GetActiveCategoriesAsync()
        {
            return await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<List<Category>> GetAllAsync()
        {
            return await _context.Categories
                .Include(c => c.Products)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<Category> GetByIdAsync(int id) => await _context.Categories.FindAsync(id);

        /// <summary>Eager loading: Category -> Products -> Brand.</summary>
        public async Task<Category> GetWithProductsAsync(int id)
        {
            return await _context.Categories
                .Include(c => c.Products)
                    .ThenInclude(p => p.Brand)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<CategoryFormViewModel> BuildFormAsync(int? id)
        {
            if (!id.HasValue)
            {
                return new CategoryFormViewModel();
            }

            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id.Value);

            if (category == null)
            {
                return null;
            }

            return new CategoryFormViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive,
                ExistingImageUrl = category.ImageUrl,
                ProductCount = category.Products.Count
            };
        }

        public async Task<int> CreateAsync(CategoryFormViewModel model)
        {
            var category = new Category
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow,
                ImageUrl = await _files.SaveImageAsync(model.ImageFile, Folder)
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();
            return category.Id;
        }

        public async Task<bool> UpdateAsync(CategoryFormViewModel model)
        {
            var category = await _context.Categories.FindAsync(model.Id);
            if (category == null)
            {
                return false;
            }

            category.Name = model.Name.Trim();
            category.Description = model.Description?.Trim();
            category.IsActive = model.IsActive;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                category.ImageUrl = await _files.ReplaceImageAsync(model.ImageFile, category.ImageUrl, Folder);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return (false, "Category not found.");
            }

            if (category.Products.Any())
            {
                return (false, $"This category cannot be deleted because {category.Products.Count} product(s) are assigned to it. Move or delete those products first.");
            }

            _files.DeleteImage(category.ImageUrl);
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            return (true, "Category deleted successfully.");
        }

        public async Task<Dictionary<int, int>> GetProductCountsAsync()
        {
            return await _context.Products
                .GroupBy(p => p.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count);
        }

        public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            var trimmed = name.Trim();
            return await _context.Categories
                .AnyAsync(c => c.Name == trimmed && (!excludeId.HasValue || c.Id != excludeId.Value));
        }
    }
}