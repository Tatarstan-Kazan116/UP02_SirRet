namespace Marketplace.API.DTOs;

public class CheckoutDto
{
    public int DeliveryMethod { get; set; }  // 1 = самовывоз, 2 = доставка
    public string? DeliveryAddress { get; set; }
    public int PickupPointId { get; set; }
}