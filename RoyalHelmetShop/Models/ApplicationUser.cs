using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema; // Thêm thư viện này

namespace RoyalHelmetShop.Models
{
    public class ApplicationUser : IdentityUser
    {
        // ==== THÊM MỚI ====
        [PersonalData] // Đánh dấu để tuân thủ GDPR (tùy chọn)
        [Column(TypeName = "nvarchar(255)")]
        public string FullName { get; set; } = string.Empty; // Giá trị mặc định

        public virtual ICollection<CustomerAddress> CustomerAddresses { get; set; } = new List<CustomerAddress>();
        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
        public virtual ICollection<Cart> Carts { get; set; } = new List<Cart>();
    }
}