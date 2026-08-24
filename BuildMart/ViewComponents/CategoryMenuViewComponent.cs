using BuildMart.Services;
using Microsoft.AspNetCore.Mvc;

namespace BuildMart.ViewComponents
{
    /// <summary>View Component that renders the categories dropdown in the main navigation.</summary>
    public class CategoryMenuViewComponent : ViewComponent
    {
        private readonly ICategoryService _categories;

        public CategoryMenuViewComponent(ICategoryService categories)
        {
            _categories = categories;
        }

        public async Task<IViewComponentResult> InvokeAsync(int take = 12)
        {
            var categories = await _categories.GetActiveCategoriesAsync();
            return View(categories.Take(take).ToList());
        }
    }
}