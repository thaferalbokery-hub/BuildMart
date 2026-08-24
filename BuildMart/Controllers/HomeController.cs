using BuildMart.Data;
using BuildMart.Services;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Controllers
{
    /// <summary>Public storefront home page and static information pages.</summary>
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IProductService _products;
        private readonly ICategoryService _categories;
        private readonly IBrandService _brands;
        private readonly IReviewService _reviews;

        public HomeController(
            ApplicationDbContext context,
            IProductService products,
            ICategoryService categories,
            IBrandService brands,
            IReviewService reviews)
        {
            _context = context;
            _products = products;
            _categories = categories;
            _brands = brands;
            _reviews = reviews;
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel
            {
                Categories = await _categories.GetActiveCategoriesAsync(),
                FeaturedProducts = await _products.GetFeaturedAsync(8),
                PopularProducts = await _products.GetPopularAsync(8),
                BestSellers = await _products.GetBestSellersAsync(4),
                Brands = await _brands.GetActiveBrandsAsync(),
                CustomerReviews = await _reviews.GetHomePageReviewsAsync(3),
                TotalProducts = await _context.Products.CountAsync(p => p.IsActive)
            };

            model.TotalCategories = model.Categories.Count;
            model.TotalBrands = model.Brands.Count;
            model.TotalCustomers = await _context.Users.CountAsync();

            // ViewData / ViewBag demonstration: page metadata and quick statistics.
            ViewData["Title"] = "BuildMart - Quality Building Materials";
            ViewData["MetaDescription"] = "Buy cement, steel, bricks, tiles, paint, plumbing and electrical materials from BuildMart.";
            ViewBag.HeroHeadline = "Quality Materials. Reliable Construction.";
            ViewBag.HeroSubHeadline = "Everything You Need to Build with Confidence.";
            ViewBag.ProductCount = model.TotalProducts;
            ViewBag.CategoryCount = model.TotalCategories;

            return View(model);
        }

        public IActionResult About()
        {
            ViewData["Title"] = "About BuildMart";
            ViewBag.FoundedYear = 2011;
            return View();
        }

        public IActionResult Contact()
        {
            ViewData["Title"] = "Contact Us";
            ViewBag.SupportEmail = "support@buildmart.com";
            ViewBag.SupportPhone = "+1 (800) 555-0142";
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            ViewData["Title"] = "Something Went Wrong";
            ViewBag.RequestId = HttpContext.TraceIdentifier;
            return View();
        }
    }
}