using BuildMart.Models;
using BuildMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Controllers
{
    /// <summary>Customer order history, order details and order tracking.</summary>
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orders;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrdersController(IOrderService orders, UserManager<ApplicationUser> userManager)
        {
            _orders = orders;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var model = await _orders.GetMyOrdersAsync(userId);

            ViewData["Title"] = "My Orders";
            ViewBag.OrderCount = model.Count;
            ViewBag.TotalSpent = model
                .Where(o => o.Status != OrderStatus.Cancelled)
                .Sum(o => o.TotalAmount);

            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            var order = await _orders.GetOrderForUserAsync(id, userId);

            if (order == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Order {order.OrderNumber}";
            ViewBag.ItemCount = order.OrderItems.Count;

            return View(order);
        }

        public async Task<IActionResult> Confirmation(int id)
        {
            var userId = _userManager.GetUserId(User);
            var order = await _orders.GetOrderForUserAsync(id, userId);

            if (order == null)
            {
                return NotFound();
            }

            ViewData["Title"] = "Order Confirmation";
            ViewBag.OrderNumber = order.OrderNumber;

            return View(order);
        }

        /// <summary>Order tracking timeline based on the current order status.</summary>
        public async Task<IActionResult> Track(int id)
        {
            var userId = _userManager.GetUserId(User);
            var order = await _orders.GetOrderForUserAsync(id, userId);

            if (order == null)
            {
                return NotFound();
            }

            ViewData["Title"] = $"Track Order {order.OrderNumber}";
            ViewBag.CurrentStatus = order.Status.ToString();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);
            var (success, message) = await _orders.CancelOrderAsync(id, userId);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}