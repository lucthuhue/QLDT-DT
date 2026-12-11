using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class StockReceipt
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ReceiptCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn nhà cung cấp")]
        public int SupplierId { get; set; }
        public virtual Supplier? Supplier { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public DateTime ReceiptDate
        {
            get => CreatedDate;
            set => CreatedDate = value;
        }

        [StringLength(100)]
        public string? StaffName { get; set; } = string.Empty;

        [NotMapped]
        public string? CreatedBy
        {
            get => StaffName;
            set => StaffName = value;
        }

        [Column(TypeName = "decimal(18,0)")]
        public decimal TotalAmount { get; set; } = 0;

        [StringLength(500)]
        public string? Note { get; set; }

        [NotMapped]
        public string? Notes
        {
            get => Note;
            set => Note = value;
        }

        [StringLength(50)]
        public string? Status { get; set; } = "DaNhapKho";

        public virtual ICollection<StockReceiptDetail> ReceiptDetails { get; set; } = new List<StockReceiptDetail>();
    }
}
