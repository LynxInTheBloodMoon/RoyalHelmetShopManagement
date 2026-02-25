using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace RoyalHelmetShop.Models
{
    public class UserViewModel
    {
        // Thêm '?' để cho phép null
        public ApplicationUser? User { get; set; }
        public IList<string>? Roles { get; set; }
    }

    public class EditUserViewModel
    {
        public string? UserId { get; set; }
        public string? Email { get; set; }
        public IList<string>? UserRoles { get; set; }
        public List<SelectListItem>? AllRoles { get; set; }
    }
}