using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class Discount
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã voucher không được để trống")]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mô tả khuyến mãi không được để trống")]
        [StringLength(250)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string DiscountType { get; set; } = "FixedAmount"; // FixedAmount, Percentage

        [Column(TypeName = "decimal(18,0)")]
        [Range(1, 100000000, ErrorMessage = "Giá trị giảm giá không hợp lệ")]
        public decimal DiscountValue { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal MinOrderAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal? MaxDiscountAmount { get; set; }

        public DateTime StartDate { get; set; } = DateTime.Now;
        public DateTime? EndDate { get; set; }

        public int UsageLimit { get; set; } = 100;
        public int UsedCount { get; set; } = 0;

        public bool IsActive { get; set; } = true;
    }
}
