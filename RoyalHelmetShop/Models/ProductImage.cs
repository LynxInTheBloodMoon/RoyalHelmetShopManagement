using System;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models;

public partial class ProductImage
{
    public int ImageId { get; set; }

    public int VariantId { get; set; }

    public string ImageUrl { get; set; } = null!;

    public bool IsCover { get; set; }

    public virtual ProductVariant Variant { get; set; } = null!;
}
