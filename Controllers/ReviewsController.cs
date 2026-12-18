using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Marketplace.API.DTOs;
using Marketplace.API.Models;

namespace Marketplace.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly MarketplaceDbContext _db;
    public ReviewsController(MarketplaceDbContext db) => _db = db;

    // Чтение отзывов — доступно всем (включая гостей)
    [HttpGet("product/{productId}")]
    public async Task<ActionResult<List<ReviewDto>>> GetByProduct(int productId)
    {
        var reviews = await _db.Reviews
            .Include(r => r.User)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                UserLogin = r.User.Login,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt ?? DateTime.UtcNow
            })
            .ToListAsync();
        return Ok(reviews);
    }

    // Создание отзыва — только авторизованные пользователи
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreateReviewDto dto)
    {
        int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        if (dto.Rating < 1 || dto.Rating > 5)
            return BadRequest("Оценка должна быть от 1 до 5");

        if (!await _db.Products.AnyAsync(p => p.Id == dto.ProductId))
            return NotFound("Товар не найден");

        if (await _db.Reviews.AnyAsync(r => r.ProductId == dto.ProductId && r.UserId == userId))
            return BadRequest("Вы уже оставили отзыв на этот товар");

        _db.Reviews.Add(new Review
        {
            ProductId = dto.ProductId,
            UserId = userId,
            Rating = dto.Rating,
            Comment = dto.Comment
        });
        await _db.SaveChangesAsync();
        return Ok();
    }
}