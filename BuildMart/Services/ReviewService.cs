using BuildMart.Data;
using BuildMart.Models;
using BuildMart.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Services
{
    public interface IReviewService
    {
        Task<(bool Success, string Message)> AddReviewAsync(string userId, int productId, int rating, string comment);

        Task<List<MyReviewViewModel>> GetMyReviewsAsync(string userId);

        Task<List<ReviewRowViewModel>> GetAllReviewsAsync(bool? approvedOnly);

        Task<(bool Success, string Message)> ApproveAsync(int reviewId);

        Task<(bool Success, string Message)> RejectAsync(int reviewId);

        Task<(bool Success, string Message)> DeleteAsync(int reviewId);

        Task<(bool Success, string Message)> DeleteOwnReviewAsync(int reviewId, string userId);

        Task<List<Review>> GetHomePageReviewsAsync(int take);
    }

    public class ReviewService : IReviewService
    {
        private readonly ApplicationDbContext _context;

        public ReviewService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Creates a review. Rating is validated to the 1..5 range.</summary>
        public async Task<(bool Success, string Message)> AddReviewAsync(string userId, int productId, int rating, string comment)
        {
            if (rating < 1 || rating > 5)
            {
                return (false, "Rating must be between 1 and 5 stars.");
            }

            if (string.IsNullOrWhiteSpace(comment) || comment.Trim().Length < 5)
            {
                return (false, "Please write a comment of at least 5 characters.");
            }

            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId);
            if (product == null)
            {
                return (false, "Product not found.");
            }

            var alreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.ProductId == productId && r.ApplicationUserId == userId);

            if (alreadyReviewed)
            {
                return (false, "You have already reviewed this product.");
            }

            var hasPurchased = await _context.OrderItems
                .AnyAsync(oi => oi.ProductId == productId && oi.Order.ApplicationUserId == userId);

            if (!hasPurchased)
            {
                return (false, "You can only review products that you have purchased.");
            }

            _context.Reviews.Add(new Review
            {
                ProductId = productId,
                ApplicationUserId = userId,
                Rating = rating,
                Comment = comment.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsApproved = false
            });

            await _context.SaveChangesAsync();
            return (true, "Thank you! Your review was submitted and is awaiting approval.");
        }

        public async Task<List<MyReviewViewModel>> GetMyReviewsAsync(string userId)
        {
            return await _context.Reviews
                .Include(r => r.Product)
                .Where(r => r.ApplicationUserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new MyReviewViewModel
                {
                    Id = r.Id,
                    ProductId = r.ProductId,
                    ProductName = r.Product.Name,
                    ProductImageUrl = r.Product.ImageUrl,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    IsApproved = r.IsApproved
                })
                .ToListAsync();
        }

        public async Task<List<ReviewRowViewModel>> GetAllReviewsAsync(bool? approvedOnly)
        {
            IQueryable<Review> query = _context.Reviews
                .Include(r => r.Product)
                .Include(r => r.ApplicationUser);

            if (approvedOnly.HasValue)
            {
                query = query.Where(r => r.IsApproved == approvedOnly.Value);
            }

            return await query
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewRowViewModel
                {
                    Id = r.Id,
                    ProductId = r.ProductId,
                    ProductName = r.Product.Name,
                    CustomerName = r.ApplicationUser.FullName,
                    CustomerEmail = r.ApplicationUser.Email,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    IsApproved = r.IsApproved
                })
                .ToListAsync();
        }

        public async Task<(bool Success, string Message)> ApproveAsync(int reviewId)
        {
            var review = await _context.Reviews.FindAsync(reviewId);
            if (review == null)
            {
                return (false, "Review not found.");
            }

            review.IsApproved = true;
            await _context.SaveChangesAsync();
            return (true, "The review was approved and is now visible on the product page.");
        }

        public async Task<(bool Success, string Message)> RejectAsync(int reviewId)
        {
            var review = await _context.Reviews.FindAsync(reviewId);
            if (review == null)
            {
                return (false, "Review not found.");
            }

            review.IsApproved = false;
            await _context.SaveChangesAsync();
            return (true, "The review was rejected and hidden from the product page.");
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int reviewId)
        {
            var review = await _context.Reviews.FindAsync(reviewId);
            if (review == null)
            {
                return (false, "Review not found.");
            }

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();
            return (true, "The review was deleted.");
        }

        public async Task<(bool Success, string Message)> DeleteOwnReviewAsync(int reviewId, string userId)
        {
            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == reviewId && r.ApplicationUserId == userId);

            if (review == null)
            {
                return (false, "Review not found.");
            }

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();
            return (true, "Your review was deleted.");
        }

        /// <summary>Top approved reviews shown in the home page testimonials section.</summary>
        public async Task<List<Review>> GetHomePageReviewsAsync(int take)
        {
            return await _context.Reviews
                .Include(r => r.ApplicationUser)
                .Include(r => r.Product)
                .Where(r => r.IsApproved && r.Rating >= 4)
                .OrderByDescending(r => r.CreatedAt)
                .Take(take)
                .ToListAsync();
        }
    }
}