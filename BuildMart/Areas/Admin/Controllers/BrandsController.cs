using BuildMart.Data;
using BuildMart.Services;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>Complete brand CRUD including brand logo upload, update and delete.</summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class BrandsController : Controller
    {
        private readonly IBrandService _brands;
        private readonly IFileStorageService _files;

        public BrandsController(IBrandService brands, IFileStorageService files)
        {
            _brands = brands;
            _files = files;
        }

        public async Task<IActionResult> Index()
        {
            var brands = await _brands.GetAllAsync();

            ViewData["Title"] = "Manage Brands";
            ViewData["ActiveMenu"] = "Brands";
            ViewBag.BrandCount = brands.Count;
            ViewBag.ActiveCount = brands.Count(b => b.IsActive);

            return View(brands);
        }

        public async Task<IActionResult> Details(int id)
        {
            var brand = await _brands.GetWithProductsAsync(id);
            if (brand == null)
            {
                return NotFound();
            }

            ViewData["Title"] = brand.Name;
            ViewData["ActiveMenu"] = "Brands";
            ViewBag.ProductCount = brand.Products.Count;

            return View(brand);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["Title"] = "Add New Brand";
            ViewData["ActiveMenu"] = "Brands";
            return View(new BrandFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BrandFormViewModel model)
        {
            ViewData["Title"] = "Add New Brand";
            ViewData["ActiveMenu"] = "Brands";

            var logoError = _files.ValidateImage(model.LogoFile);
            if (logoError != null)
            {
                ModelState.AddModelError(nameof(model.LogoFile), logoError);
            }

            if (await _brands.NameExistsAsync(model.Name))
            {
                ModelState.AddModelError(nameof(model.Name), "A brand with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await _brands.CreateAsync(model);
            TempData["SuccessMessage"] = $"Brand \"{model.Name}\" was created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _brands.BuildFormAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Edit {model.Name}";
            ViewData["ActiveMenu"] = "Brands";

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(BrandFormViewModel model)
        {
            ViewData["Title"] = $"Edit {model.Name}";
            ViewData["ActiveMenu"] = "Brands";

            var logoError = _files.ValidateImage(model.LogoFile);
            if (logoError != null)
            {
                ModelState.AddModelError(nameof(model.LogoFile), logoError);
            }

            if (await _brands.NameExistsAsync(model.Name, model.Id))
            {
                ModelState.AddModelError(nameof(model.Name), "Another brand with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var updated = await _brands.UpdateAsync(model);
            if (!updated)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = $"Brand \"{model.Name}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var brand = await _brands.GetWithProductsAsync(id);
            if (brand == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Delete {brand.Name}";
            ViewData["ActiveMenu"] = "Brands";
            ViewBag.ProductCount = brand.Products.Count;

            return View(brand);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (success, message) = await _brands.DeleteAsync(id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}