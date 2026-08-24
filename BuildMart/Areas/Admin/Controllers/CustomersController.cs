using BuildMart.Data;
using BuildMart.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BuildMart.ViewModels;

namespace BuildMart.Areas.Admin.Controllers
{
    /// <summary>Customer (user) management for administrators.</summary>
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Admin)]
    public class CustomersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CustomersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string keyword)
        {
            IQueryable<ApplicationUser> query = _context.Users;

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim();
                query = query.Where(u =>
                    u.FullName.Contains(term) ||
                    u.Email.Contains(term) ||
                    u.PhoneNumber.Contains(term));
            }

            // Column-level projection with per-user order aggregates.
            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new CustomerListViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    Address = u.Address,
                    CreatedAt = u.CreatedAt,
                    IsActive = u.IsActive,
                    OrderCount = u.Orders.Count(o => o.Status != OrderStatus.Cancelled),
                    TotalSpent = u.Orders
                        .Where(o => o.Status != OrderStatus.Cancelled)
                        .Sum(o => (decimal?)o.TotalAmount) ?? 0m
                })
                .ToListAsync();

            // Resolve the role name for each account.
            var adminRoleId = await _context.Roles
                .Where(r => r.Name == RoleConstants.Admin)
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            var adminIds = await _context.UserRoles
                .Where(ur => ur.RoleId == adminRoleId)
                .Select(ur => ur.UserId)
                .ToListAsync();

            foreach (var user in users)
            {
                user.Role = adminIds.Contains(user.Id) ? RoleConstants.Admin : RoleConstants.Customer;
            }

            ViewData["Title"] = "Manage Customers";
            ViewData["ActiveMenu"] = "Customers";
            ViewBag.Keyword = keyword;
            ViewBag.CustomerCount = users.Count(u => u.Role == RoleConstants.Customer);
            ViewBag.AdminCount = users.Count(u => u.Role == RoleConstants.Admin);

            return View(users);
        }

        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            // Eager loading: user -> orders -> order items -> product, plus reviews and wishlist.
            var user = await _context.Users
                .Include(u => u.Orders)
                    .ThenInclude(o => o.OrderItems)
                        .ThenInclude(oi => oi.Product)
                .Include(u => u.Reviews)
                    .ThenInclude(r => r.Product)
                .Include(u => u.WishlistItems)
                    .ThenInclude(w => w.Product)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            ViewData["Title"] = user.FullName;
            ViewData["ActiveMenu"] = "Customers";
            ViewBag.Roles = string.Join(", ", await _userManager.GetRolesAsync(user));
            ViewBag.OrderCount = user.Orders.Count;
            ViewBag.TotalSpent = user.Orders
                .Where(o => o.Status != OrderStatus.Cancelled)
                .Sum(o => o.TotalAmount);

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(string id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (await _userManager.IsInRoleAsync(user, RoleConstants.Admin))
            {
                TempData["ErrorMessage"] = "Administrator accounts cannot be deactivated.";
                return RedirectToAction(nameof(Index));
            }

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = user.IsActive
                ? $"The account of {user.FullName} was activated."
                : $"The account of {user.FullName} was deactivated.";

            return RedirectToAction(nameof(Index));
        }
    }
}