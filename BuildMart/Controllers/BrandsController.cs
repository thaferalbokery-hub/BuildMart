using BuildMart.Services;
using BuildMart.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.Controllers
{
    /// <summary>Public brand browsing pages.</summary>
    public class BrandsController : Controller
    {
        private readonly IBrandService _brands;
        private readonly IProductService _products;

        public BrandsController(IBrandService brands, IProductService products)
        {
            _brands = brands;
            _products = products;
        }

        public async Task<IActionResult> Index()
        {
            var brands = await _brands.GetAllAsync();
            var activeBrands = brands.Where(b => b.IsActive).ToList();

            ViewData["Title"] = "Trusted Brands";
            ViewBag.BrandCount = activeBrands.Count;

            return View(activeBrands);
        }

        public async Task<IActionResult> Details(int id, int page = 1)
        {
            var brand = await _brands.GetByIdAsync(id);
            if (brand == null || !brand.IsActive)
            {
                return NotFound();
            }

            var model = await _products.SearchAsync(new ProductFilterViewModel
            {
                BrandId = id,
                Page = page,
                PageSize = 12
            });

            ViewData["Title"] = $"{brand.Name} Products";
            ViewBag.BrandName = brand.Name;
            ViewBag.BrandDescription = brand.Description;
            ViewBag.BrandLogo = brand.LogoUrl;
            ViewBag.ResultCount = model.TotalCount;

            return View(model);
        }
    }
}