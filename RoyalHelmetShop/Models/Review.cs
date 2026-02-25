using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RoyalHelmetShop.Models
{
    public class Review
    {
        [Key]
        public int ReviewID { get; set; }

        public int ProductID { get; set; }
        [ForeignKey("ProductID")]
        public virtual Product Product { get; set; } = null!; // Báo cho compiler biết EF sẽ lo việc này

        public string UserID { get; set; } = string.Empty; // Khởi tạo chuỗi rỗng

        [ForeignKey("UserID")]
        public virtual ApplicationUser User { get; set; } = null!; // Báo cho compiler biết EF sẽ lo việc này

        public int Rating { get; set; }

        // Khởi tạo chuỗi rỗng để tránh null
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string Status { get; set; } = "VISIBLE"; // Gán giá trị mặc định

        // Khởi tạo List rỗng để không bao giờ bị null reference khi loop
        public virtual ICollection<ReviewImage> ReviewImages { get; set; } = new List<ReviewImage>();
    }
}