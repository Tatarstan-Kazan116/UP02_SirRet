using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Marketplace.API.DTOs;
using Marketplace.API.Models;
using Microsoft.AspNetCore.Http;

namespace Marketplace.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly MarketplaceDbContext _db;
    public AdminController(MarketplaceDbContext db) => _db = db;

    // ========== ТОВАРЫ ==========

    [HttpGet("products")]
    public async Task<ActionResult<List<ProductDto>>> GetProducts()
    {
        var list = await _db.Products
            .Include(p => p.Category)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                Description = p.Description,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name,
                ImagePath = p.ImagePath,
                StockQuantity = p.StockQuantity,
                ItemsPerPackage = p.ItemsPerPackage,
                IsAvailable = p.IsAvailable,
                AverageRating = (double?)p.Reviews.Average(r => r.Rating) ?? 0,
                ReviewCount = p.Reviews.Count
            }).ToListAsync();
        return Ok(list);
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Price = dto.Price,
            Description = dto.Description,
            CategoryId = dto.CategoryId,
            ImagePath = dto.ImagePath,
            StockQuantity = dto.StockQuantity,
            ItemsPerPackage = dto.ItemsPerPackage,
            IsAvailable = dto.IsAvailable
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return Ok(new { product.Id });
    }

    [HttpPut("products/{id}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] CreateProductDto dto)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();

        product.Name = dto.Name;
        product.Price = dto.Price;
        product.Description = dto.Description;
        product.CategoryId = dto.CategoryId;
        product.ImagePath = dto.ImagePath;
        product.StockQuantity = dto.StockQuantity;
        product.ItemsPerPackage = dto.ItemsPerPackage;
        product.IsAvailable = dto.IsAvailable;

        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("products/{id}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpPut("products/{id}/availability")]
    public async Task<IActionResult> ToggleAvailability(int id, [FromBody] AvailabilityDto dto)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();
        product.IsAvailable = dto.IsAvailable;
        await _db.SaveChangesAsync();
        return Ok();
    }

    // ========== КАТЕГОРИИ ==========

    [HttpGet("categories")]
    public async Task<ActionResult<List<CategoryDto>>> GetCategories()
    {
        var list = await _db.Categories
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name })
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] CategoryNameDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest("Название обязательно");
        if (await _db.Categories.AnyAsync(c => c.Name == dto.Name))
            return BadRequest("Категория уже существует");
        _db.Categories.Add(new Category { Name = dto.Name });
        await _db.SaveChangesAsync();
        return Ok(new { name = dto.Name });
    }

    [HttpPut("categories/{id}")]
    public async Task<IActionResult> UpdateCategory(int id, [FromBody] CategoryNameDto dto)
    {
        var cat = await _db.Categories.FindAsync(id);
        if (cat == null) return NotFound();
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest("Название обязательно");
        cat.Name = dto.Name;
        await _db.SaveChangesAsync();
        return Ok();
    }

    // ========== ПВЗ ==========

    [HttpGet("pickup-points")]
    public async Task<ActionResult<List<PickupPointDto>>> GetPickupPoints()
    {
        var list = await _db.PickupPoints
            .Select(pp => new PickupPointDto { Id = pp.Id, Name = pp.Name, Address = pp.Address })
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("pickup-points")]
    public async Task<IActionResult> CreatePickupPoint([FromBody] PickupPointDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Address))
            return BadRequest("Название и адрес обязательны");
        _db.PickupPoints.Add(new PickupPoint { Name = dto.Name, Address = dto.Address });
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpPut("pickup-points/{id}")]
    public async Task<IActionResult> UpdatePickupPoint(int id, [FromBody] PickupPointDto dto)
    {
        var pp = await _db.PickupPoints.FindAsync(id);
        if (pp == null) return NotFound();
        pp.Name = dto.Name;
        pp.Address = dto.Address;
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("pickup-points/{id}")]
    public async Task<IActionResult> DeletePickupPoint(int id)
    {
        var pp = await _db.PickupPoints.FindAsync(id);
        if (pp == null) return NotFound();
        _db.PickupPoints.Remove(pp);
        await _db.SaveChangesAsync();
        return Ok();
    }

    // ========== ЗАКАЗЫ ==========

    [HttpGet("orders")]
    public async Task<ActionResult<List<OrderDto>>> GetAllOrders()
    {
        var orders = await _db.Orders
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .Include(o => o.User)
            .Include(o => o.PickupPoint)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return Ok(orders.Select(MapOrder));
    }

    [HttpPatch("orders/{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusDto dto)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order == null) return NotFound();
        order.Status = dto.Status;
        await _db.SaveChangesAsync();
        return Ok();
    }

    // ========== ОТЗЫВЫ ==========

    [HttpGet("reviews")]
    public async Task<ActionResult<List<ReviewDto>>> GetAllReviews()
    {
        var list = await _db.Reviews
            .Include(r => r.User).Include(r => r.Product)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                UserLogin = r.User.Login,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt ?? DateTime.UtcNow,
                ProductName = r.Product.Name
            }).ToListAsync();
        return Ok(list);
    }

    [HttpDelete("reviews/{id}")]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review == null) return NotFound();
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        return Ok();
    }

    // ========== ЗАГРУЗКА КАРТИНКИ ==========

    [HttpPost("upload-image")]
    public async Task<IActionResult> UploadImage(IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest("Файл не получен");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".jpg" && ext != ".png" && ext != ".jpeg") return BadRequest("Только jpg/png");
        var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N") + ext;
        using var stream = System.IO.File.Create(Path.Combine(dir, name));
        await file.CopyToAsync(stream);
        return Ok(new { fileName = name });
    }

    // ========== ВСПОМОГАТЕЛЬНЫЕ ==========

    private static OrderDto MapOrder(Order o) => new()
    {
        Id = o.Id,
        OrderDate = o.OrderDate ?? DateTime.UtcNow,
        TotalAmount = o.TotalAmount,
        DeliveryMethodText = o.DeliveryMethod == 1 ? "Самовывоз" : "Доставка",
        DeliveryAddress = o.DeliveryAddress,
        PickupPointName = o.PickupPoint?.Name,
        Status = o.Status,
        Items = o.OrderItems.Select(oi => new OrderItemDto
        {
            ProductId = oi.ProductId,
            ProductName = oi.Product.Name,
            Quantity = oi.Quantity,
            PriceAtPurchase = oi.PriceAtPurchase
        }).ToList()
    };
}