using BuildMart.Models;
using BuildMart.Services;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Controllers
{
    /// <summary>
    /// Shopping cart and checkout. Requires an authenticated customer,
    /// enforced with the [Authorize] attribute at controller level.
    /// </summary>
    [Authorize]
    public class CartController : Controller
    {
        private readonly ICartService _cart;
        private readonly IOrderService _orders;
        private readonly UserManager<ApplicationUser> _userManager;

        public CartController(
            ICartService cart,
            IOrderService orders,
            UserManager<ApplicationUser> userManager)
        {
            _cart = cart;
            _orders = orders;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var model = await _cart.GetCartViewModelAsync(userId);

            ViewData["Title"] = "Shopping Cart";
            ViewBag.ItemCount = model.ItemCount;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1, string returnUrl = null)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _cart.AddToCartAsync(userId, productId, quantity);

            if (success)
            {
                TempData["SuccessMessage"] = message;
            }
            else
            {
                TempData["ErrorMessage"] = message;
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _cart.UpdateQuantityAsync(userId, cartItemId, quantity);

            if (success)
            {
                TempData["SuccessMessage"] = message;
            }
            else
            {
                TempData["ErrorMessage"] = message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _cart.RemoveItemAsync(userId, cartItemId);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            var userId = _userManager.GetUserId(User);
            var cleared = await _cart.ClearCartAsync(userId);

            TempData[cleared ? "SuccessMessage" : "ErrorMessage"] =
                cleared ? "Your shopping cart was cleared." : "Your shopping cart is already empty.";

            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        // Checkout
        // ------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var user = await _userManager.GetUserAsync(User);
            var cart = await _cart.GetCartViewModelAsync(user.Id);

            if (!cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Your shopping cart is empty. Add products before checking out.";
                return RedirectToAction(nameof(Index));
            }

            if (cart.HasStockIssue)
            {
                TempData["ErrorMessage"] = "Some items exceed the available stock. Please update your cart quantities.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["Title"] = "Checkout";
            ViewBag.ItemCount = cart.ItemCount;

            return View(new CheckoutViewModel
            {
                CustomerName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                ShippingAddress = user.Address,
                Cart = cart
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            model.Cart = await _cart.GetCartViewModelAsync(userId);

            ViewData["Title"] = "Checkout";
            ViewBag.ItemCount = model.Cart.ItemCount;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!model.Cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Your shopping cart is empty.";
                return RedirectToAction(nameof(Index));
            }

            var (success, message, orderId) = await _orders.PlaceOrderAsync(userId, model);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, message);
                return View(model);
            }

            TempData["SuccessMessage"] = message;
            return RedirectToAction("Confirmation", "Orders", new { id = orderId });
        }
    }
}