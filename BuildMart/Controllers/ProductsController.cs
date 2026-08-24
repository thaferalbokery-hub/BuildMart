using BuildMart.Services;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BuildMart.Models;

namespace BuildMart.Controllers
{
    /// <summary>Public product catalog: listing, search, filtering and details.</summary>
    public class ProductsController : Controller
    {
        private readonly IProductService _products;
        private readonly IReviewService _reviews;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductsController(
            IProductService products,
            IReviewService reviews,
            UserManager<ApplicationUser> userManager)
        {
            _products = products;
            _reviews = reviews;
            _userManager = userManager;
        }

        /// <summary>
        /// Catalog with LINQ powered search and filtering.
        /// The filter is bound from the query string, e.g.
        /// /Products?Keyword=cement&amp;CategoryId=1&amp;MinPrice=5&amp;MaxPrice=50
        /// </summary>
        public async Task<IActionResult> Index([FromQuery] ProductFilterViewModel filter)
        {
            var model = await _products.SearchAsync(filter);

            ViewData["Title"] = string.IsNullOrWhiteSpace(filter?.Keyword)
                ? "All Products"
                : $"Search Results for \"{filter.Keyword}\"";
            ViewBag.ResultCount = model.TotalCount;
            ViewBag.IsSearch = !string.IsNullOrWhiteSpace(filter?.Keyword);

            return View(model);
        }

        /// <summary>Dedicated search results action so the URL reads naturally.</summary>
        public async Task<IActionResult> Search([FromQuery] ProductFilterViewModel filter)
        {
            var model = await _products.SearchAsync(filter);

            ViewData["Title"] = $"Search Results for \"{filter?.Keyword}\"";
            ViewBag.ResultCount = model.TotalCount;
            ViewBag.IsSearch = true;

            return View("Index", model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            var model = await _products.GetDetailsAsync(id, userId);

            if (model == null)
            {
                return NotFound();
            }

            await _products.IncrementViewCountAsync(id);

            ViewData["Title"] = model.Product.Name;
            ViewBag.CategoryName = model.Product.Category?.Name;
            ViewBag.BrandName = model.Product.Brand?.Name;
            ViewBag.ReviewCount = model.ReviewCount;

            return View(model);
        }

        /// <summary>Customers submit a star rating and a comment for a purchased product.</summary>
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int productId, int rating, string comment)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _reviews.AddReviewAsync(userId, productId, rating, comment);

            if (success)
            {
                TempData["SuccessMessage"] = message;
            }
            else
            {
                TempData["ErrorMessage"] = message;
            }

            return RedirectToAction(nameof(Details), new { id = productId });
        }
    }
}