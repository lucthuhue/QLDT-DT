using System.ComponentModel.DataAnnotations;

namespace QLDT_DT.ViewModels
{
    public class ProductApiDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string SKU { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string? Brand { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal SalePrice { get; set; }
        public int DiscountPercent { get; set; }
        public int StockQuantity { get; set; }
        public int WarrantyMonths { get; set; }
        public string? ImageUrl { get; set; }
        public string? ShortDescription { get; set; }
        public string? Screen { get; set; }
        public string? CPU { get; set; }
        public string? RAM { get; set; }
        public string? Storage { get; set; }
        public string? Camera { get; set; }
        public string? Battery { get; set; }
        public string? Color { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsNew { get; set; }
    }

    public class ProductUpsertApiRequest
    {
        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc")]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mã SKU là bắt buộc")]
        [StringLength(50)]
        public string SKU { get; set; } = string.Empty;

        [Required]
        public int CategoryId { get; set; }

        [Required]
        public int BrandId { get; set; }

        [Range(0, 500000000)]
        public decimal OriginalPrice { get; set; }

        [Range(0, 500000000)]
        public decimal SalePrice { get; set; }

        [Range(0, 100000)]
        public int StockQuantity { get; set; } = 10;

        public int WarrantyMonths { get; set; } = 12;
        public string? ImageUrl { get; set; }
        public string? ShortDescription { get; set; }
        public string? Screen { get; set; }
        public string? CPU { get; set; }
        public string? RAM { get; set; }
        public string? Storage { get; set; }
        public string? Camera { get; set; }
        public string? Battery { get; set; }
        public string? Color { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsNew { get; set; } = true;
    }

    public class RepairCreateApiRequest
    {
        [Required(ErrorMessage = "Họ tên khách hàng là bắt buộc")]
        [StringLength(100)]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại là bắt buộc")]
        [StringLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên thiết bị là bắt buộc")]
        [StringLength(150)]
        public string DeviceModel { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mô tả lỗi là bắt buộc")]
        [StringLength(1000)]
        public string IssueDescription { get; set; } = string.Empty;

        public int BranchId { get; set; }
        public int? ServiceId { get; set; }
        public string? IMEI { get; set; }
    }
}
