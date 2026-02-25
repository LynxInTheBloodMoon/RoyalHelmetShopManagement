using System;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models;

public partial class CustomerAddress
{
    public int AddressId { get; set; }

    public string UserId { get; set; } = null!;

    public string ReceiverName { get; set; } = null!;

    public string ReceiverPhoneNumber { get; set; } = null!;

    public string FullAddress { get; set; } = null!;

    public string? Ward { get; set; }

    public string? District { get; set; }

    public string? Province { get; set; }

    public bool IsDefaultShipping { get; set; }
}
