using System;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models;

public partial class Promotion
{
    public int PromotionId { get; set; }

    public string PromoCode { get; set; } = null!;

    public string? Description { get; set; }

    public string PromotionType { get; set; } = null!;

    public decimal Value { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }
}
