using BuildMart.Data;
using BuildMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>
    /// Admin dashboard. The [Authorize(Roles = "Admin")] attribute guarantees that
    /// customers can never reach any action in the Admin area.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class DashboardController : Controller
    {
        private readonly IReportService _reports;

        public DashboardController(IReportService reports)
        {
            _reports = reports;
        }

        public async Task<IActionResult> Index()
        {
            var model = await _reports.GetDashboardAsync();

            ViewData["Title"] = "Admin Dashboard";
            ViewData["ActiveMenu"] = "Dashboard";
            ViewBag.GeneratedAt = DateTime.UtcNow.ToString("dd MMM yyyy HH:mm") + " UTC";
            ViewBag.TotalProducts = model.TotalProducts;
            ViewBag.PendingReviews = model.PendingReviews;

            return View(model);
        }

        public IActionResult Settings()
        {
            ViewData["Title"] = "Store Settings";
            ViewData["ActiveMenu"] = "Settings";
            ViewBag.StoreName = "BuildMart";
            ViewBag.Currency = "USD";
            ViewBag.LowStockThreshold = InventoryService.LowStockThreshold;
            ViewBag.SupportEmail = "support@buildmart.com";
            ViewBag.SupportPhone = "+1 (800) 555-0142";

            return View();
        }
    }
}