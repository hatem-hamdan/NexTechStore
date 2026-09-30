using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/reviews")]
public class ReviewsController : BaseController
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet("product/{productId:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProductReviews(int productId)
    {
        return Ok(await _reviewService.GetProductReviewsAsync(productId));
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [EnableRateLimiting("Review")]
    public async Task<IActionResult> Create(CreateReviewDto dto)
    {
        ReviewDto? review = await _reviewService.CreateAsync(GetUserId(), dto);

        if (review == null)
        {
            return BadRequest(new { message = "لا يمكن إضافة التقييم. يجب أن تكون قد اشتريت المنتج وألا تكون قد قيمته مسبقًا." });
        }

        return Ok(review);
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        bool isAdmin = User.IsInRole("Admin");
        bool deleted = await _reviewService.DeleteAsync(GetUserId(), id, isAdmin);

        if (!deleted)
        {
            return NotFound(new { message = "التقييم غير موجود أو لا تملك صلاحية حذفه." });
        }

        return Ok(new { message = "تم حذف التقييم." });
    }
}
