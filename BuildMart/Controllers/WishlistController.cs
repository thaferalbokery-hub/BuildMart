using BuildMart.Models;
using BuildMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Controllers
{
    /// <summary>Customer wishlist management.</summary>
    [Authorize]
    public class WishlistController : Controller
    {
        private readonly IWishlistService _wishlist;
        private readonly ICartService _cart;
        private readonly UserManager<ApplicationUser> _userManager;

        public WishlistController(
            IWishlistService wishlist,
            ICartService cart,
            UserManager<ApplicationUser> userManager)
        {
            _wishlist = wishlist;
            _cart = cart;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var model = await _wishlist.GetWishlistAsync(userId);

            ViewData["Title"] = "My Wishlist";
            ViewBag.WishlistCount = model.Count;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, string returnUrl = null)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _wishlist.AddAsync(userId, productId);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int wishlistId)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _wishlist.RemoveAsync(userId, wishlistId);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveByProduct(int productId, string returnUrl = null)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _wishlist.RemoveByProductAsync(userId, productId);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Moves a wishlist product into the shopping cart.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToCart(int wishlistId, int productId, int quantity = 1)
        {
            var userId = _userManager.GetUserId(User);
            var (added, message) = await _cart.AddToCartAsync(userId, productId, quantity);

            if (added)
            {
                await _wishlist.RemoveAsync(userId, wishlistId);
                TempData["SuccessMessage"] = message;
            }
            else
            {
                TempData["ErrorMessage"] = message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}