using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập Tên người nhận")]
        public string ReceiverName { get; set; } = string.Empty; // SỬA 1: Gán giá trị mặc định

        [Required(ErrorMessage = "Vui lòng nhập Số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string ReceiverPhoneNumber { get; set; } = string.Empty; // SỬA 2: Gán giá trị mặc định

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? ReceiverEmail { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Địa chỉ giao hàng")]
        public string ShippingAddress { get; set; } = string.Empty; // SỬA 3: Gán giá trị mặc định

        public string? Notes { get; set; }

        // ----- Thông tin hiển thị (Giữ nguyên) -----
        public List<CartItem> CartItems { get; set; } = new List<CartItem>();
        public decimal SubTotalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public string? AppliedPromoCode { get; set; }
    }
}