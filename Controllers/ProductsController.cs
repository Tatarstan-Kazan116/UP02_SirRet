using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Marketplace.API.DTOs;
using Marketplace.API.Models;

namespace Marketplace.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly MarketplaceDbContext _db;
    public ProductsController(MarketplaceDbContext db) => _db = db;

    // GET: api/products?search=phone&categoryId=1&minPrice=100&maxPrice=50000
    // Доступно ВСЕМ (включая гостей)
    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetProducts(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice)
    {
        var query = _db.Products
    .Include(p => p.Category)
    .Where(p => p.IsAvailable)      
    .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search));
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);
        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);

        var products = await query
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
                AverageRating = p.Reviews.Any() ? p.Reviews.Average(r => (double)r.Rating) : 0,
                ReviewCount = p.Reviews.Count
            })
            .ToListAsync();

        return Ok(products);
    }

    // GET: api/products/5
    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var p = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (p == null) return NotFound();

        return Ok(new ProductDto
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
            AverageRating = p.Reviews.Any() ? p.Reviews.Average(r => (double)r.Rating) : 0,
            ReviewCount = p.Reviews.Count
        });
    }

    // GET: api/products/categories
    [HttpGet("categories")]
    public async Task<ActionResult<List<object>>> GetCategories()
    {
        var cats = await _db.Categories.Select(c => new { c.Id, c.Name }).ToListAsync();
        return Ok(cats);
    }
}