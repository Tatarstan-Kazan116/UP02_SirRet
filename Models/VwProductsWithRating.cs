using System;
using System.Collections.Generic;

namespace Marketplace.API.Models;

public partial class VwProductsWithRating
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public decimal Price { get; set; }

    public string? Description { get; set; }

    public int CategoryId { get; set; }

    public string? ImagePath { get; set; }

    public int StockQuantity { get; set; }

    public int? ItemsPerPackage { get; set; }

    public bool IsAvailable { get; set; }

    public DateTime? CreatedAt { get; set; }

    public double AverageRating { get; set; }

    public int? ReviewCount { get; set; }
}
