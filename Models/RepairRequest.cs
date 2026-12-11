using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class RepairRequest
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string RequestCode { get; set; } = string.Empty;

        [NotMapped]
        public string TicketCode
        {
            get => RequestCode;
            set => RequestCode = value;
        }

        [Required(ErrorMessage = "Tên khách hàng không được để trống")]
        [StringLength(100)]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [StringLength(20)]
        public string CustomerPhone { get; set; } = string.Empty;

        [NotMapped]
        public string PhoneNumber
        {
            get => CustomerPhone;
            set => CustomerPhone = value;
        }

        [StringLength(100)]
        public string? CustomerEmail { get; set; }

        [Required(ErrorMessage = "Dòng máy / Model không được để trống")]
        [StringLength(150)]
        public string DeviceModel { get; set; } = string.Empty;

        [StringLength(50)]
        public string? IMEI { get; set; }

        [Required(ErrorMessage = "Vui lòng mô tả tình trạng lỗi của máy")]
        [StringLength(500)]
        public string IssueDescription { get; set; } = string.Empty;

        public int? BranchId { get; set; }
        public virtual RepairBranch? Branch { get; set; }

        public int? ServiceId { get; set; }
        public virtual RepairService? Service { get; set; }

        [StringLength(30)]
        public string ServiceDeliveryType { get; set; } = "AtBranch"; // AtBranch (Mang tới cửa hàng), HomePickup (Nhân viên đến tận nhà lấy)

        [StringLength(300)]
        public string? PickupAddress { get; set; }

        [Column(TypeName = "decimal(10,1)")]
        public decimal DistanceKm { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal PickupFee { get; set; } = 0;

        [StringLength(100)]
        public string? AssignedStaffName { get; set; }

        public DateTime? AppointmentDate { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "TiepNhan"; // TiepNhan, KiemTra, DangSua, DaSuaXong, DaTraKhach, Huy

        [Column(TypeName = "decimal(18,0)")]
        public decimal EstimatedCost { get; set; } = 0;

        [Column(TypeName = "decimal(18,0)")]
        public decimal FinalCost { get; set; } = 0;

        [StringLength(500)]
        public string? TechnicalNote { get; set; }

        [NotMapped]
        public string? TechnicianNotes
        {
            get => TechnicalNote;
            set => TechnicalNote = value;
        }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }

        [NotMapped]
        public DateTime ExpectedReturnDate
        {
            get => AppointmentDate ?? CreatedAt.AddDays(1);
            set => AppointmentDate = value;
        }
    }
}
