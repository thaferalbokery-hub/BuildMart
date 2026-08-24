using BuildMart.Data;
using BuildMart.Models;
using BuildMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>Inventory overview and stock updates.</summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class InventoryController : Controller
    {
        private readonly IInventoryService _inventory;

        public InventoryController(IInventoryService inventory)
        {
            _inventory = inventory;
        }

        public async Task<IActionResult> Index(StockStatus? status, string keyword)
        {
            var model = await _inventory.GetInventoryAsync(status, keyword);

            ViewData["Title"] = "Inventory Management";
            ViewData["ActiveMenu"] = "Inventory";
            ViewBag.LowStockThreshold = InventoryService.LowStockThreshold;
            ViewBag.RowCount = model.Rows.Count;

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> UpdateStock(int id)
        {
            var model = await _inventory.GetStockFormAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Update Stock - {model.ProductName}";
            ViewData["ActiveMenu"] = "Inventory";

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStock(ViewModels.StockUpdateViewModel model)
        {
            ViewData["Title"] = $"Update Stock - {model.ProductName}";
            ViewData["ActiveMenu"] = "Inventory";

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var (success, message) = await _inventory.UpdateStockAsync(model.ProductId, model.StockQuantity);
            if (!success)
            {
                ModelState.AddModelError(nameof(model.StockQuantity), message);
                return View(model);
            }

            TempData["SuccessMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Inline quick update straight from the inventory table.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickUpdate(int productId, int stockQuantity, StockStatus? status, string keyword)
        {
            var (success, message) = await _inventory.UpdateStockAsync(productId, stockQuantity);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;

            return RedirectToAction(nameof(Index), new { status, keyword });
        }
    }
}