using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class StockReceiptDetail
    {
        public int Id { get; set; }

        public int StockReceiptId { get; set; }
        public virtual StockReceipt? StockReceipt { get; set; }

        public int ProductId { get; set; }
        public virtual Product? Product { get; set; }

        [Required]
        [StringLength(200)]
        public string ProductName { get; set; } = string.Empty;

        public int Quantity { get; set; } = 1;

        [Column(TypeName = "decimal(18,0)")]
        public decimal UnitCost { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal TotalCost { get; set; }
    }
}
