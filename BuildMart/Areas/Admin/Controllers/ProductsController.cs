using BuildMart.Data;
using BuildMart.Services;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>Complete product CRUD plus product image management for administrators.</summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class ProductsController : Controller
    {
        private readonly IProductService _products;
        private readonly IFileStorageService _files;

        public ProductsController(IProductService products, IFileStorageService files)
        {
            _products = products;
            _files = files;
        }

        // -------------------- READ / LIST --------------------
        public async Task<IActionResult> Index([FromQuery] ProductFilterViewModel filter)
        {
            filter ??= new ProductFilterViewModel();
            filter.PageSize = 15;

            var model = await _products.SearchAsync(filter, adminMode: true);

            ViewData["Title"] = "Manage Products";
            ViewData["ActiveMenu"] = "Products";
            ViewBag.ResultCount = model.TotalCount;

            return View(model);
        }

        // -------------------- DETAILS --------------------
        public async Task<IActionResult> Details(int id)
        {
            var product = await _products.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            ViewData["Title"] = product.Name;
            ViewData["ActiveMenu"] = "Products";
            ViewBag.GalleryCount = product.ProductImages.Count;
            ViewBag.TagCount = product.ProductTags.Count;

            return View(product);
        }

        // -------------------- CREATE --------------------
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Add New Product";
            ViewData["ActiveMenu"] = "Products";

            return View(await _products.BuildFormAsync(null));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductFormViewModel model)
        {
            ViewData["Title"] = "Add New Product";
            ViewData["ActiveMenu"] = "Products";

            ValidateUploads(model);

            if (!ModelState.IsValid)
            {
                await RepopulateAsync(model);
                return View(model);
            }

            var id = await _products.CreateAsync(model);
            TempData["SuccessMessage"] = $"Product \"{model.Name}\" was created successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // -------------------- UPDATE --------------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _products.BuildFormAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Edit {model.Name}";
            ViewData["ActiveMenu"] = "Products";

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductFormViewModel model)
        {
            ViewData["Title"] = $"Edit {model.Name}";
            ViewData["ActiveMenu"] = "Products";

            ValidateUploads(model);

            if (!ModelState.IsValid)
            {
                await RepopulateAsync(model);
                return View(model);
            }

            var updated = await _products.UpdateAsync(model);
            if (!updated)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = $"Product \"{model.Name}\" was updated successfully.";
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        // -------------------- DELETE --------------------
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _products.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Delete {product.Name}";
            ViewData["ActiveMenu"] = "Products";
            ViewBag.HasOrders = product.OrderItems.Any();

            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var deleted = await _products.DeleteAsync(id);
            TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
                ? "The product was removed. Products with existing orders are deactivated instead of deleted."
                : "Product not found.";

            return RedirectToAction(nameof(Index));
        }

        // -------------------- IMAGE CRUD --------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddImage(int productId, IFormFile imageFile, bool isPrimary = false)
        {
            var error = _files.ValidateImage(imageFile);
            if (imageFile == null || imageFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Please choose an image file to upload.";
                return RedirectToAction(nameof(Edit), new { id = productId });
            }

            if (error != null)
            {
                TempData["ErrorMessage"] = error;
                return RedirectToAction(nameof(Edit), new { id = productId });
            }

            var added = await _products.AddGalleryImageAsync(productId, imageFile, isPrimary);
            TempData[added ? "SuccessMessage" : "ErrorMessage"] = added
                ? "The image was uploaded successfully."
                : "The image could not be uploaded.";

            return RedirectToAction(nameof(Edit), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(int imageId, int productId)
        {
            var deleted = await _products.DeleteGalleryImageAsync(imageId);
            TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
                ? "The image was deleted from the gallery and from server storage."
                : "Image not found.";

            return RedirectToAction(nameof(Edit), new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPrimaryImage(int imageId, int productId)
        {
            var updated = await _products.SetPrimaryImageAsync(imageId);
            TempData[updated ? "SuccessMessage" : "ErrorMessage"] = updated
                ? "The primary product image was updated."
                : "Image not found.";

            return RedirectToAction(nameof(Edit), new { id = productId });
        }

        // -------------------- helpers --------------------
        private void ValidateUploads(ProductFormViewModel model)
        {
            var mainError = _files.ValidateImage(model.ImageFile);
            if (mainError != null)
            {
                ModelState.AddModelError(nameof(model.ImageFile), mainError);
            }

            if (model.GalleryFiles != null)
            {
                foreach (var file in model.GalleryFiles.Where(f => f != null && f.Length > 0))
                {
                    var galleryError = _files.ValidateImage(file);
                    if (galleryError != null)
                    {
                        ModelState.AddModelError(nameof(model.GalleryFiles), galleryError);
                        break;
                    }
                }
            }

            if (model.DiscountPrice.HasValue && model.DiscountPrice.Value >= model.Price)
            {
                ModelState.AddModelError(nameof(model.DiscountPrice),
                    "The discount price must be lower than the regular price.");
            }
        }

        private async Task RepopulateAsync(ProductFormViewModel model)
        {
            var fresh = await _products.BuildFormAsync(model.Id > 0 ? model.Id : (int?)null);

            model.Categories = fresh.Categories;
            model.Brands = fresh.Brands;
            model.AvailableTags = fresh.AvailableTags;
            model.ExistingGallery = fresh.ExistingGallery;
            model.ExistingImageUrl ??= fresh.ExistingImageUrl;
        }
    }
}