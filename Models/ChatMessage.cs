using System.ComponentModel.DataAnnotations;

namespace QLDT_DT.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }

        [Required]
        [StringLength(80)]
        public string SessionKey { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string CustomerName { get; set; } = "Khách hàng";

        [StringLength(20)]
        public string? CustomerPhone { get; set; }

        [Required]
        [StringLength(20)]
        public string SenderRole { get; set; } = "Customer"; // Customer, Staff, Admin

        [Required]
        [StringLength(100)]
        public string SenderName { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Message { get; set; } = string.Empty;

        public bool IsReadByStaff { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
