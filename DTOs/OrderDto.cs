namespace Marketplace.API.DTOs;

public class CreateOrderDto
{
    public int? BuySingleProductId { get; set; } // если null — покупаем корзину
    public int DeliveryMethod { get; set; }      // 1=Самовывоз, 2=Доставка
    public string? DeliveryAddress { get; set; }
    public int? PickupPointId { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string DeliveryMethodText { get; set; } = string.Empty;
    public string? DeliveryAddress { get; set; }
    public string? PickupPointName { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal PriceAtPurchase { get; set; }
    public decimal Subtotal => Quantity * PriceAtPurchase;
}

public class UpdateOrderStatusDto
{
    public string Status { get; set; } = string.Empty;
}