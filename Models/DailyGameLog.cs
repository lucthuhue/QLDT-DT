using System.ComponentModel.DataAnnotations;

namespace QLDT_DT.Models
{
    public class DailyGameLog
    {
        public int Id { get; set; }

        [Required]
        [StringLength(80)]
        public string SubjectKey { get; set; } = string.Empty; // SĐT khách hoặc User/Session key

        public DateTime PlayDate { get; set; } = DateTime.UtcNow.Date; // Ngày UTC/VN

        public int WheelSpinsUsed { get; set; } = 0;

        public int BonusSpinsAllowed { get; set; } = 0; // Lượt quay thêm nếu đổi xu hoặc quét QR

        public int DailyGameCoinsEarned { get; set; } = 0; // Số xu đã kiếm từ Candy Crush / Xếp gạch hôm nay
    }
}
