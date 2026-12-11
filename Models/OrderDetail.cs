using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class OrderDetail
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public virtual Order? Order { get; set; }

        public int ProductId { get; set; }
        public virtual Product? Product { get; set; }

        [Required]
        [StringLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? VariantInfo { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal OriginalUnitPrice { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal DiscountedUnitPrice { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal UnitDiscountAmount { get; set; } = 0;

        public bool IsComboItem { get; set; } = false;

        public int WarrantyMonths { get; set; } = 12;

        [StringLength(50)]
        public string? WarrantyCode { get; set; }

        [NotMapped]
        public decimal Price
        {
            get => UnitPrice;
            set => UnitPrice = value;
        }

        public int Quantity { get; set; } = 1;

        [Column(TypeName = "decimal(18,0)")]
        public decimal TotalPrice { get; set; }
    }
}
