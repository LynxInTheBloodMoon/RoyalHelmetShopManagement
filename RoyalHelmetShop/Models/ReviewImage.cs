using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RoyalHelmetShop.Models
{
    public class ReviewImage
    {
        [Key]
        public int ImageID { get; set; }

        public int ReviewID { get; set; }

        [ForeignKey("ReviewID")]
        public virtual Review Review { get; set; } = null!; // EF sẽ gán

        public string ImageURL { get; set; } = string.Empty; // Tránh null
    }
}