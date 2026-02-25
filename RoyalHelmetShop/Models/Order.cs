using System;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public string? OrderCode { get; set; }

    public string? UserId { get; set; }

    public DateTime OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string OrderStatus { get; set; } = null!;

    public string? Notes { get; set; }

    public string ReceiverName { get; set; } = null!;

    public string ReceiverPhoneNumber { get; set; } = null!;

    public string ShippingAddress { get; set; } = null!;

    public string? ReceiverEmail { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
