using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class ReviewService : IReviewService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ILogger<ReviewService> _logger;

    public ReviewService(NexTechStoreDbContext context, ILogger<ReviewService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<ReviewDto>> GetProductReviewsAsync(int productId)
    {
        return await _context.Reviews
            .AsNoTracking()
            .Where(x => x.ProductId == productId && x.IsApproved)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ReviewDto
            {
                Id = x.Id,
                ProductId = x.ProductId,
                UserId = x.UserId,
                UserName = x.User.FullName,
                Rating = x.Rating,
                Comment = x.Comment,
                IsApproved = x.IsApproved,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<ReviewDto?> CreateAsync(int userId, CreateReviewDto dto)
    {
        bool productExists = await _context.Products
            .AsNoTracking()
            .AnyAsync(x => x.Id == dto.ProductId && x.IsActive);

        if (!productExists)
        {
            return null;
        }

        bool alreadyReviewed = await _context.Reviews
            .AsNoTracking()
            .AnyAsync(x => x.ProductId == dto.ProductId && x.UserId == userId);

        if (alreadyReviewed)
        {
            return null;
        }

        // A customer can review a product only if it appears in one of their
        // non-cancelled orders.
        bool purchased = await (
            from order in _context.Orders.AsNoTracking()
            join item in _context.OrderItems.AsNoTracking()
                on order.Id equals item.OrderId
            where order.UserId == userId
                  && item.ProductId == dto.ProductId
                  && order.OrderStatus != "Cancelled"
            select item.Id
        ).AnyAsync();

        if (!purchased)
        {
            return null;
        }

        Review review = new Review
        {
            ProductId = dto.ProductId,
            UserId = userId,
            Rating = dto.Rating,
            Comment = dto.Comment?.Trim(),
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Review {ReviewId} was created by user {UserId}.", review.Id, userId);

        return await _context.Reviews
            .AsNoTracking()
            .Where(x => x.Id == review.Id)
            .Select(x => new ReviewDto
            {
                Id = x.Id,
                ProductId = x.ProductId,
                UserId = x.UserId,
                UserName = x.User.FullName,
                Rating = x.Rating,
                Comment = x.Comment,
                IsApproved = x.IsApproved,
                CreatedAt = x.CreatedAt
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> DeleteAsync(int userId, int id, bool isAdmin)
    {
        Review? review = await _context.Reviews
            .FirstOrDefaultAsync(x => x.Id == id && (isAdmin || x.UserId == userId));

        if (review == null)
        {
            return false;
        }

        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Review {ReviewId} was deleted.", id);

        return true;
    }
}
