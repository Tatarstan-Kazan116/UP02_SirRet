using System;
using System.Collections.Generic;

namespace Marketplace.API.Models;

public partial class Order
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public DateTime? OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public int DeliveryMethod { get; set; }

    public string? DeliveryAddress { get; set; }

    public int? PickupPointId { get; set; }

    public string? Status { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual PickupPoint? PickupPoint { get; set; }

    public virtual User User { get; set; } = null!;
}
