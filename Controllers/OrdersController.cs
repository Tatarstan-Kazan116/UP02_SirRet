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
public class OrdersController : ControllerBase
{
    private readonly MarketplaceDbContext _db;
    public OrdersController(MarketplaceDbContext db) => _db = db;

    private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout([FromBody] CreateOrderDto dto)
    {
        int userId = GetUserId();

        // 1. Определяем, что покупаем: один товар или корзину
        List<(Product Product, int Quantity)> itemsToBuy = new();

        if (dto.BuySingleProductId.HasValue)
        {
            var product = await _db.Products.FindAsync(dto.BuySingleProductId.Value);
            if (product == null) return NotFound("Товар не найден");
            itemsToBuy.Add((product, 1));
        }
        else
        {
            var cartItems = await _db.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == userId)
                .ToListAsync();
            if (!cartItems.Any()) return BadRequest("Корзина пуста");
            foreach (var c in cartItems) itemsToBuy.Add((c.Product, c.Quantity));
        }

        // 2. Проверяем доступность и считаем сумму
        decimal totalAmount = 0;
        var orderItems = new List<OrderItem>();

        foreach (var (product, qty) in itemsToBuy)
        {
            if (!product.IsAvailable)
                return BadRequest($"Товар '{product.Name}' снят с продажи.");
            if (product.StockQuantity < qty)
                return BadRequest($"Недостаточно '{product.Name}' на складе (нужно {qty}, есть {product.StockQuantity}).");

            totalAmount += product.Price * qty;
            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = qty,
                PriceAtPurchase = product.Price  // ⚠️ ФИКСИРУЕМ ЦЕНУ!
            });
            product.StockQuantity -= qty;        // списываем со склада
        }

        // 3. Правило доставки: если < 600 руб → только самовывоз
        if (totalAmount < 600 && dto.DeliveryMethod == 2)
            return BadRequest("При сумме заказа менее 600 руб. доступен только самовывоз из ПВЗ.");

        // 4. Валидация адреса/ПВЗ
        if (dto.DeliveryMethod == 1)
        {
            if (!dto.PickupPointId.HasValue)
                return BadRequest("Укажите ПВЗ для самовывоза.");
            if (!await _db.PickupPoints.AnyAsync(p => p.Id == dto.PickupPointId))
                return BadRequest("Выбранный ПВЗ не существует.");
        }
        else if (dto.DeliveryMethod == 2)
        {
            if (string.IsNullOrWhiteSpace(dto.DeliveryAddress))
                return BadRequest("Укажите адрес доставки.");
        }
        else return BadRequest("Некорректный способ доставки.");

        // 5. Создаём заказ
        var order = new Order
        {
            UserId = userId,
            TotalAmount = totalAmount,
            DeliveryMethod = dto.DeliveryMethod,
            DeliveryAddress = dto.DeliveryAddress,
            PickupPointId = dto.PickupPointId,
            Status = "Оформлен",
            OrderItems = orderItems
        };
        _db.Orders.Add(order);

        // 6. Очищаем корзину, если покупали из неё
        if (!dto.BuySingleProductId.HasValue)
        {
            var cartItems = await _db.CartItems.Where(c => c.UserId == userId).ToListAsync();
            _db.CartItems.RemoveRange(cartItems);
        }

        await _db.SaveChangesAsync();
        return Ok(new { OrderId = order.Id, TotalAmount = totalAmount });
    }

    // История заказов текущего пользователя
    [HttpGet("history")]
    public async Task<ActionResult<List<OrderDto>>> GetHistory([FromQuery] string sortOrder = "desc")
    {
        int userId = GetUserId();
        var query = _db.Orders
            .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
            .Include(o => o.PickupPoint)
            .Where(o => o.UserId == userId);

        query = sortOrder == "asc"
            ? query.OrderBy(o => o.OrderDate)
            : query.OrderByDescending(o => o.OrderDate);

        var orders = await query.ToListAsync();
        return Ok(orders.Select(o => new OrderDto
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
        }));
    }

    [HttpPost("buy-now/{productId}")]
    [Authorize]
    public async Task<IActionResult> BuyNow(int productId, [FromBody] CheckoutDto dto)
    {
        int userId = GetUserId();
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product == null) return NotFound("Товар не найден");
        if (!product.IsAvailable || product.StockQuantity <= 0)
            return BadRequest("Товар недоступен для покупки");

        decimal total = product.Price;
        bool isPickup = dto.DeliveryMethod == 1;
        if (!isPickup && total < 600)
            return BadRequest("При сумме менее 600 руб доступен только самовывоз");
        if (!isPickup && string.IsNullOrWhiteSpace(dto.DeliveryAddress))
            return BadRequest("Укажите адрес доставки");
        if (isPickup && dto.PickupPointId == 0)
            return BadRequest("Выберите ПВЗ");

        var order = new Order
        {
            UserId = userId,
            OrderDate = DateTime.UtcNow,
            TotalAmount = total,
            DeliveryMethod = dto.DeliveryMethod,
            DeliveryAddress = isPickup ? null : dto.DeliveryAddress,
            PickupPointId = isPickup ? dto.PickupPointId : null,
            Status = "Оформлен"
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        _db.OrderItems.Add(new OrderItem
        {
            OrderId = order.Id,
            ProductId = product.Id,
            Quantity = 1,
            PriceAtPurchase = product.Price
        });

        product.StockQuantity -= 1;
        await _db.SaveChangesAsync();
        return Ok(new { orderId = order.Id, total });
    }
}