using BuildMart.Services;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Controllers
{
    /// <summary>Public category browsing pages.</summary>
    public class CategoriesController : Controller
    {
        private readonly ICategoryService _categories;
        private readonly IProductService _products;

        public CategoriesController(ICategoryService categories, IProductService products)
        {
            _categories = categories;
            _products = products;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _categories.GetActiveCategoriesAsync();
            var counts = await _categories.GetProductCountsAsync();

            ViewData["Title"] = "Product Categories";
            ViewBag.ProductCounts = counts;
            ViewBag.CategoryCount = categories.Count;

            return View(categories);
        }

        /// <summary>Shows all products that belong to one category (row-level filtering).</summary>
        public async Task<IActionResult> Details(int id, int page = 1)
        {
            var category = await _categories.GetByIdAsync(id);
            if (category == null || !category.IsActive)
            {
                return NotFound();
            }

            var model = await _products.SearchAsync(new ProductFilterViewModel
            {
                CategoryId = id,
                Page = page,
                PageSize = 12
            });

            ViewData["Title"] = $"{category.Name} Products";
            ViewBag.CategoryName = category.Name;
            ViewBag.CategoryDescription = category.Description;
            ViewBag.CategoryImage = category.ImageUrl;
            ViewBag.ResultCount = model.TotalCount;

            return View(model);
        }
    }
}