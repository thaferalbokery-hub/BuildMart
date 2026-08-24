using BuildMart.Models;
using BuildMart.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.ViewComponents
{
    /// <summary>View Component that renders the wishlist counter in the navigation bar.</summary>
    public class WishlistBadgeViewComponent : ViewComponent
    {
        private readonly IWishlistService _wishlist;
        private readonly UserManager<ApplicationUser> _userManager;

        public WishlistBadgeViewComponent(IWishlistService wishlist, UserManager<ApplicationUser> userManager)
        {
            _wishlist = wishlist;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = _userManager.GetUserId(HttpContext.User);
            var count = await _wishlist.GetCountAsync(userId);

            return View(count);
        }
    }
}