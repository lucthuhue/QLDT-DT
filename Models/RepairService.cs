using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class RepairService
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên dịch vụ sửa chữa không được để trống")]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [NotMapped]
        public string ServiceName
        {
            get => Name;
            set => Name = value;
        }

        [Required(ErrorMessage = "Phân loại dịch vụ không được để trống")]
        [StringLength(100)]
        public string Category { get; set; } = "Sửa Chữa";

        [NotMapped]
        public string DeviceType
        {
            get => Category;
            set => Category = value;
        }

        [Column(TypeName = "decimal(18,0)")]
        [Range(0, 100000000, ErrorMessage = "Giá dịch vụ không hợp lệ")]
        public decimal Price { get; set; }

        [StringLength(120)]
        public string? ApproxPriceRange { get; set; } // Giá xấp xỉ tham khảo (VD: ~ 350.000 - 1.200.000 ₫)

        [NotMapped]
        public decimal EstimatedCost
        {
            get => Price;
            set => Price = value;
        }

        public int WarrantyMonths { get; set; } = 6;

        [NotMapped]
        public string WarrantyPeriod
        {
            get => $"{WarrantyMonths} tháng";
            set
            {
                if (!string.IsNullOrEmpty(value))
                {
                    var digits = new string(value.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digits, out int w))
                    {
                        WarrantyMonths = w;
                    }
                }
            }
        }

        [StringLength(100)]
        public string ExecutionTime { get; set; } = "30 - 60 phút";

        [NotMapped]
        public string EstimatedTime
        {
            get => ExecutionTime;
            set => ExecutionTime = value;
        }

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(50)]
        public string Icon { get; set; } = "bi-wrench-adjustable";

        public bool IsActive { get; set; } = true;
    }
}
