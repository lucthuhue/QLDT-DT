using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLDT_DT.Models
{
    public class RepairBranch
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên trung tâm / chi nhánh không được để trống")]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Địa chỉ chi nhánh không được để trống")]
        [StringLength(300)]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại hotline không được để trống")]
        [StringLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [NotMapped]
        public string Hotline
        {
            get => PhoneNumber;
            set => PhoneNumber = value;
        }

        [StringLength(100)]
        public string OpeningHours { get; set; } = "08:00 - 21:30";

        [StringLength(500)]
        public string? GoogleMapUrl { get; set; }

        public bool IsActive { get; set; } = true;

        public virtual ICollection<RepairRequest> RepairRequests { get; set; } = new List<RepairRequest>();
    }
}
