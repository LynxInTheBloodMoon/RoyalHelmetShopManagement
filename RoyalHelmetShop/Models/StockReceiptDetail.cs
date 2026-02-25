using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RoyalHelmetShop.Models
{
    public class StockReceiptDetail
    {
        [Key]
        public int DetailId { get; set; }

        public int ReceiptId { get; set; }

        // SỬA: Cho phép Null (int?)
        public int? VariantId { get; set; }

        public int Quantity { get; set; }

        public decimal ImportPrice { get; set; }
        public string? SnapshotProductName { get; set; }
        public string? SnapshotSku { get; set; }

        [ForeignKey("ReceiptId")]
        public virtual StockReceipt? StockReceipt { get; set; }

        [ForeignKey("VariantId")]
        public virtual ProductVariant? Variant { get; set; }
    }
}