using System.Collections.Generic;

namespace RoyalHelmetShop.Areas.Admin.Models
{
    public class StockReceiptViewModel
    {
        public string? Note { get; set; }

        // Danh sách các dòng nhập kho
        public List<StockReceiptItem> Items { get; set; } = new List<StockReceiptItem>();
    }

    public class StockReceiptItem
    {
        public int VariantId { get; set; }
        public int Quantity { get; set; }
        public decimal ImportPrice { get; set; }
    }
}