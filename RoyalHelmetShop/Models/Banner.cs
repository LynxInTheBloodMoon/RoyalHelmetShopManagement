using System;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models;

public partial class Banner
{
    public int BannerId { get; set; }

    public string ImageUrl { get; set; } = null!;

    public string? ImageUrlMobile { get; set; }

    public string? LinkUrl { get; set; }

    public int SortOrder { get; set; }
}
