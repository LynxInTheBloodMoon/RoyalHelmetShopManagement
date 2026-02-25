using System;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models;

public partial class ProductVariant
{
    public int VariantId { get; set; }

    public int ProductId { get; set; }

    public string Sku { get; set; } = null!;

    public decimal Price { get; set; }

    public decimal? ListPrice { get; set; }

    public string? Color { get; set; }

    public string? Size { get; set; }

    public int StockQuantity { get; set; }

    public string Status { get; set; } = null!;

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual Product Product { get; set; } = null!;

    public virtual ICollection<ProductImage> ProductImages { get; set; } = new List<ProductImage>();
}
