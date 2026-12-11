using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên sản phẩm không được để trống")]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string Slug { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mã SKU không được để trống")]
        [StringLength(50)]
        public string SKU { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public int CategoryId { get; set; }
        public virtual Category? Category { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn thương hiệu")]
        public int BrandId { get; set; }
        public virtual Brand? Brand { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        [Range(0, 1000000000, ErrorMessage = "Giá niêm yết không hợp lệ")]
        public decimal OriginalPrice { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        [Range(0, 1000000000, ErrorMessage = "Giá bán không hợp lệ")]
        public decimal SalePrice { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal CostPrice { get; set; }

        [Range(0, 100000, ErrorMessage = "Số lượng tồn kho không hợp lệ")]
        public int StockQuantity { get; set; } = 0;

        public int WarrantyMonths { get; set; } = 12;

        [StringLength(1000)]
        public string ImageUrl { get; set; } = string.Empty;

        [StringLength(500)]
        public string? ShortDescription { get; set; }

        public string? FullDescription { get; set; }

        // Thông số kỹ thuật
        [StringLength(150)]
        public string? Screen { get; set; }

        [StringLength(150)]
        public string? CPU { get; set; }

        [StringLength(50)]
        public string? RAM { get; set; }

        [StringLength(50)]
        public string? Storage { get; set; }

        [StringLength(250)]
        public string? Camera { get; set; }

        [StringLength(150)]
        public string? Battery { get; set; }

        [StringLength(100)]
        public string? Color { get; set; }

        // Dữ liệu 360 độ, cấu tạo & hiệu năng chi tiết (cào từ TGDĐ / nội bộ)
        public string? Gallery360Images { get; set; } // JSON array các URL ảnh xoay 360°

        [StringLength(1000)]
        public string? AnatomyImageUrl { get; set; } // Ảnh sơ đồ cấu tạo & kích thước máy

        [StringLength(200)]
        public string? Dimensions { get; set; } // Kích thước & trọng lượng (VD: 161.5 x 76.8 x 6.9 mm | 179g)

        public string? PerformanceSpecs { get; set; } // JSON hoặc chuỗi hiệu năng chi tiết (GPU, AnTuTu, Sạc, Kết nối...)

        [StringLength(500)]
        public string? SourceUrl { get; set; } // Link nguồn cào dữ liệu (thegioididong.com)

        [StringLength(200)]
        public string? BundleProductIds { get; set; } // IDs sản phẩm mua kèm giảm giá (Combo)

        public bool IsFeatured { get; set; } = false;
        public bool IsNew { get; set; } = false;
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        public virtual ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
