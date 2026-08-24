using BuildMart.Models;

namespace BuildMart.ViewModels
{
    /// <summary>Strongly typed model for the BuildMart home page.</summary>
    public class HomeViewModel
    {
        public List<Category> Categories { get; set; } = new List<Category>();

        public List<ProductListViewModel> FeaturedProducts { get; set; } = new List<ProductListViewModel>();

        public List<ProductListViewModel> PopularProducts { get; set; } = new List<ProductListViewModel>();

        public List<ProductListViewModel> BestSellers { get; set; } = new List<ProductListViewModel>();

        public List<Brand> Brands { get; set; } = new List<Brand>();

        public List<Review> CustomerReviews { get; set; } = new List<Review>();

        public int TotalProducts { get; set; }

        public int TotalCategories { get; set; }

        public int TotalBrands { get; set; }

        public int TotalCustomers { get; set; }
    }
}