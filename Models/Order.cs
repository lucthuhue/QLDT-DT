using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string OrderCode { get; set; } = string.Empty;

        public int? CustomerId { get; set; }
        public virtual Customer? Customer { get; set; }

        [Required(ErrorMessage = "Tên khách hàng không được để trống")]
        [StringLength(100)]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [StringLength(20)]
        public string CustomerPhone { get; set; } = string.Empty;

        [StringLength(100)]
        public string? CustomerEmail { get; set; }

        [StringLength(255)]
        public string? ShippingAddress { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        [Column(TypeName = "decimal(18,0)")]
        public decimal TotalAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal DiscountAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal StaffDiscountAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal ComboDiscountAmount { get; set; } = 0;

        [StringLength(30)]
        public string DeliveryType { get; set; } = "HomeDelivery"; // HomeDelivery, StorePickup

        [Column(TypeName = "decimal(10,1)")]
        public decimal DistanceKm { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal ShippingFee { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal SubTotalAfterDiscount { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal VatAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal FinalAmount { get; set; } = 0;

        public bool IsLoyaltyClaimed { get; set; } = false;

        [StringLength(50)]
        public string? DiscountCode { get; set; }

        [StringLength(50)]
        public string PaymentMethod { get; set; } = "COD";

        [StringLength(30)]
        public string PaymentStatus { get; set; } = "ChuaThanhToan";

        [StringLength(30)]
        public string OrderStatus { get; set; } = "ChoXacNhan";

        [StringLength(500)]
        public string? Note { get; set; }

        public bool IsPosOrder { get; set; } = false;

        [StringLength(100)]
        public string? StaffName { get; set; }

        public bool IsStockDeducted { get; set; } = false;

        [StringLength(100)]
        public string? VerifiedBy { get; set; }

        public DateTime? VerifiedAt { get; set; }

        [StringLength(50)]
        public string? WarrantyCode { get; set; }

        public int RewardPoints { get; set; } = 0;

        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
