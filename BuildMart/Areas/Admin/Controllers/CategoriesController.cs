using BuildMart.Data;
using BuildMart.Services;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>Complete category CRUD including image upload, update and delete.</summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class CategoriesController : Controller
    {
        private readonly ICategoryService _categories;
        private readonly IFileStorageService _files;

        public CategoriesController(ICategoryService categories, IFileStorageService files)
        {
            _categories = categories;
            _files = files;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _categories.GetAllAsync();

            ViewData["Title"] = "Manage Categories";
            ViewData["ActiveMenu"] = "Categories";
            ViewBag.CategoryCount = categories.Count;
            ViewBag.ActiveCount = categories.Count(c => c.IsActive);

            return View(categories);
        }

        public async Task<IActionResult> Details(int id)
        {
            var category = await _categories.GetWithProductsAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            ViewData["Title"] = category.Name;
            ViewData["ActiveMenu"] = "Categories";
            ViewBag.ProductCount = category.Products.Count;

            return View(category);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["Title"] = "Add New Category";
            ViewData["ActiveMenu"] = "Categories";
            return View(new CategoryFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            ViewData["Title"] = "Add New Category";
            ViewData["ActiveMenu"] = "Categories";

            var imageError = _files.ValidateImage(model.ImageFile);
            if (imageError != null)
            {
                ModelState.AddModelError(nameof(model.ImageFile), imageError);
            }

            if (await _categories.NameExistsAsync(model.Name))
            {
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await _categories.CreateAsync(model);
            TempData["SuccessMessage"] = $"Category \"{model.Name}\" was created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _categories.BuildFormAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Edit {model.Name}";
            ViewData["ActiveMenu"] = "Categories";

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CategoryFormViewModel model)
        {
            ViewData["Title"] = $"Edit {model.Name}";
            ViewData["ActiveMenu"] = "Categories";

            var imageError = _files.ValidateImage(model.ImageFile);
            if (imageError != null)
            {
                ModelState.AddModelError(nameof(model.ImageFile), imageError);
            }

            if (await _categories.NameExistsAsync(model.Name, model.Id))
            {
                ModelState.AddModelError(nameof(model.Name), "Another category with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var updated = await _categories.UpdateAsync(model);
            if (!updated)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = $"Category \"{model.Name}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _categories.GetWithProductsAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Delete {category.Name}";
            ViewData["ActiveMenu"] = "Categories";
            ViewBag.ProductCount = category.Products.Count;

            return View(category);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (success, message) = await _categories.DeleteAsync(id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}