using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Marketplace.API.Models;

namespace Marketplace.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PickupPointsController : ControllerBase
{
    private readonly MarketplaceDbContext _db;
    public PickupPointsController(MarketplaceDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<PickupPoint>>> GetAll() => await _db.PickupPoints.ToListAsync();
}