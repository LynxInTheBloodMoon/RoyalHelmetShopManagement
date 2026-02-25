using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RoyalHelmetShop.Models
{
    public class ReviewViewModel
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        // Cho phép null (thêm dấu ?) vì có thể sản phẩm chưa có ảnh
        public string? ProductImage { get; set; }

        public string OrderCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn số sao.")]
        [Range(1, 5)]
        public int Rating { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung đánh giá.")]
        public string Comment { get; set; } = string.Empty;

        // Cho phép null (khách có thể không up ảnh)
        public List<IFormFile>? ReviewImages { get; set; }
    }
}