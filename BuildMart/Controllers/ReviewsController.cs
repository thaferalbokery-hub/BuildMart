using BuildMart.Models;
using BuildMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Controllers
{
    /// <summary>Customer view of their own product reviews.</summary>
    [Authorize]
    public class ReviewsController : Controller
    {
        private readonly IReviewService _reviews;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReviewsController(IReviewService reviews, UserManager<ApplicationUser> userManager)
        {
            _reviews = reviews;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var model = await _reviews.GetMyReviewsAsync(userId);

            ViewData["Title"] = "My Reviews";
            ViewBag.ReviewCount = model.Count;
            ViewBag.ApprovedCount = model.Count(r => r.IsApproved);
            ViewBag.AverageRating = model.Any() ? Math.Round(model.Average(r => r.Rating), 1) : 0;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _reviews.DeleteOwnReviewAsync(id, userId);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}