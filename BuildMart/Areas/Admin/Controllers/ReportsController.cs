using BuildMart.Data;
using BuildMart.Models;
using BuildMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>
    /// Database-driven reporting. Every figure shown in these views is produced by a
    /// LINQ aggregate query inside ReportService against the live database.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class ReportsController : Controller
    {
        private readonly IReportService _reports;

        public ReportsController(IReportService reports)
        {
            _reports = reports;
        }

        public IActionResult Index()
        {
            ViewData["Title"] = "Reports";
            ViewData["ActiveMenu"] = "Reports";
            return View();
        }

        public async Task<IActionResult> Sales(DateTime? fromDate, DateTime? toDate)
        {
            var model = await _reports.GetSalesReportAsync(fromDate, toDate);

            ViewData["Title"] = "Sales Report";
            ViewData["ActiveMenu"] = "Reports";
            ViewBag.ReportPeriod = $"{model.FromDate:dd MMM yyyy} - {model.ToDate:dd MMM yyyy}";
            ViewBag.ProductLineCount = model.SalesByProduct.Count;

            return View(model);
        }

        public async Task<IActionResult> Products()
        {
            var model = await _reports.GetProductReportAsync();

            ViewData["Title"] = "Product Report";
            ViewData["ActiveMenu"] = "Reports";
            ViewBag.InventoryValue = model.InventoryValue;

            return View(model);
        }

        public async Task<IActionResult> Customers()
        {
            var model = await _reports.GetCustomerReportAsync();

            ViewData["Title"] = "Customer Report";
            ViewData["ActiveMenu"] = "Reports";
            ViewBag.TotalCustomers = model.TotalCustomers;

            return View(model);
        }

        public async Task<IActionResult> Orders(OrderStatus? status)
        {
            var model = await _reports.GetOrderReportAsync(status);

            ViewData["Title"] = "Order Report";
            ViewData["ActiveMenu"] = "Reports";
            ViewBag.StatusFilter = status;
            ViewBag.TotalOrders = model.TotalOrders;

            return View(model);
        }
    }
}