namespace Marketplace.API.DTOs;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public int? ItemsPerPackage { get; set; }
    public bool IsAvailable { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public class CreateProductDto
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public string? ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public int? ItemsPerPackage { get; set; }
    public bool IsAvailable { get; set; } = true;
}