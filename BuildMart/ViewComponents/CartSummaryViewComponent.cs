using BuildMart.Models;
using BuildMart.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.ViewComponents
{
    /// <summary>
    /// View Component that renders the live cart badge in the navigation bar.
    /// A View Component is used here (instead of a partial view) because the
    /// component needs to run its own database query on every request.
    /// </summary>
    public class CartSummaryViewComponent : ViewComponent
    {
        private readonly ICartService _cart;
        private readonly UserManager<ApplicationUser> _userManager;

        public CartSummaryViewComponent(ICartService cart, UserManager<ApplicationUser> userManager)
        {
            _cart = cart;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = _userManager.GetUserId(HttpContext.User);
            var count = await _cart.GetItemCountAsync(userId);

            return View(count);
        }
    }
}