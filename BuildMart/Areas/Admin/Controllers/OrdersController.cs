using BuildMart.Data;
using BuildMart.Models;
using BuildMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>Order management: listing, details and status updates.</summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orders;

        public OrdersController(IOrderService orders)
        {
            _orders = orders;
        }

        public async Task<IActionResult> Index(OrderStatus? status, string keyword)
        {
            var model = await _orders.GetAllOrdersAsync(status, keyword);

            ViewData["Title"] = "Manage Orders";
            ViewData["ActiveMenu"] = "Orders";
            ViewBag.StatusFilter = status;
            ViewBag.Keyword = keyword;
            ViewBag.OrderCount = model.Count;
            ViewBag.TotalValue = model
                .Where(o => o.Status != OrderStatus.Cancelled)
                .Sum(o => o.TotalAmount);

            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _orders.GetOrderAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Order {order.OrderNumber}";
            ViewData["ActiveMenu"] = "Orders";
            ViewBag.ItemCount = order.OrderItems.Count;
            ViewBag.CustomerEmail = order.ApplicationUser?.Email;

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
        {
            var (success, message) = await _orders.UpdateStatusAsync(id, status);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePaymentStatus(int id, PaymentStatus paymentStatus)
        {
            var (success, message) = await _orders.UpdatePaymentStatusAsync(id, paymentStatus);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}