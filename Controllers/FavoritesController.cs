using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Marketplace.API.DTOs;
using Marketplace.API.Models;

namespace Marketplace.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly MarketplaceDbContext _db;
    public FavoritesController(MarketplaceDbContext db) => _db = db;

    private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    // Получить список избранных товаров
    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetFavorites()
    {
        int userId = GetUserId();

        // Сначала загружаем Favorites с Include, потом в памяти делаем Select
        var favorites = await _db.Favorites
            .Where(f => f.UserId == userId)
            .Include(f => f.Product)
                .ThenInclude(p => p.Category)
            .ToListAsync();

        // Теперь в памяти (не в БД) проецируем в DTO
        var products = favorites.Select(f => new ProductDto
        {
            Id = f.Product.Id,
            Name = f.Product.Name,
            Price = f.Product.Price,
            Description = f.Product.Description,
            CategoryId = f.Product.CategoryId,
            CategoryName = f.Product.Category.Name,
            ImagePath = f.Product.ImagePath,
            StockQuantity = f.Product.StockQuantity,
            ItemsPerPackage = f.Product.ItemsPerPackage,
            IsAvailable = f.Product.IsAvailable,
            AverageRating = f.Product.Reviews.Any() ? f.Product.Reviews.Average(r => (double)r.Rating) : 0,
            ReviewCount = f.Product.Reviews.Count
        }).ToList();

        return Ok(products);
    }

    // Добавить товар в избранное
    [HttpPost("{productId}")]
    public async Task<IActionResult> Add(int productId)
    {
        int userId = GetUserId();
        if (await _db.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId))
            return BadRequest("Товар уже в избранном");

        _db.Favorites.Add(new Favorite { UserId = userId, ProductId = productId });
        await _db.SaveChangesAsync();
        return Ok();
    }

    // Удалить из избранного
    [HttpDelete("{productId}")]
    public async Task<IActionResult> Remove(int productId)
    {
        int userId = GetUserId();
        var fav = await _db.Favorites.FirstOrDefaultAsync(
            f => f.UserId == userId && f.ProductId == productId);
        if (fav == null) return NotFound();

        _db.Favorites.Remove(fav);
        await _db.SaveChangesAsync();
        return Ok();
    }

    // Перенести из избранного в корзину
    [HttpPost("{productId}/to-cart")]
    public async Task<IActionResult> MoveToCart(int productId)
    {
        int userId = GetUserId();

        var fav = await _db.Favorites.FirstOrDefaultAsync(
            f => f.UserId == userId && f.ProductId == productId);
        if (fav == null) return NotFound();

        var cart = await _db.CartItems.FirstOrDefaultAsync(
            c => c.UserId == userId && c.ProductId == productId);

        if (cart != null)
            cart.Quantity++;
        else
            _db.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductId = productId,
                Quantity = 1
            });

        _db.Favorites.Remove(fav);
        await _db.SaveChangesAsync();
        return Ok();
    }
}