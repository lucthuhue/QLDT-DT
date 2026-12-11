using System.ComponentModel.DataAnnotations;

namespace QLDT_DT.Models
{
    public class ChatSession
    {
        public int Id { get; set; }

        [Required]
        [StringLength(80)]
        public string SessionKey { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string CustomerName { get; set; } = "Khách TechCare";

        [StringLength(20)]
        public string? CustomerPhone { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(10);

        public bool IsClosed { get; set; } = false;
    }
}
