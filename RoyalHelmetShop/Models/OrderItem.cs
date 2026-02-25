using System;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models;

public partial class OrderItem
{
    public int OrderItemId { get; set; }

    public int OrderId { get; set; }

    public int VariantId { get; set; }

    public int Quantity { get; set; }
    public string? SnapshotProductName { get; set; }
    public string? SnapshotImage { get; set; }
    public string? SnapshotColor { get; set; }
    public string? SnapshotSize { get; set; }
    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual ProductVariant Variant { get; set; } = null!;
}
