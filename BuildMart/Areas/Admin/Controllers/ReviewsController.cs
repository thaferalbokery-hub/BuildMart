using BuildMart.Data;
using BuildMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>Review moderation: approve, reject and delete customer reviews.</summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class ReviewsController : Controller
    {
        private readonly IReviewService _reviews;

        public ReviewsController(IReviewService reviews)
        {
            _reviews = reviews;
        }

        public async Task<IActionResult> Index(bool? approved)
        {
            var model = await _reviews.GetAllReviewsAsync(approved);
            var all = await _reviews.GetAllReviewsAsync(null);

            ViewData["Title"] = "Manage Reviews";
            ViewData["ActiveMenu"] = "Reviews";
            ViewBag.ApprovedFilter = approved;
            ViewBag.TotalCount = all.Count;
            ViewBag.PendingCount = all.Count(r => !r.IsApproved);
            ViewBag.ApprovedCount = all.Count(r => r.IsApproved);
            ViewBag.AverageRating = all.Any() ? Math.Round(all.Average(r => r.Rating), 1) : 0;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, bool? approved)
        {
            var (success, message) = await _reviews.ApproveAsync(id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index), new { approved });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, bool? approved)
        {
            var (success, message) = await _reviews.RejectAsync(id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index), new { approved });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, bool? approved)
        {
            var (success, message) = await _reviews.DeleteAsync(id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index), new { approved });
        }
    }
}