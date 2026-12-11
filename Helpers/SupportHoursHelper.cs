namespace QLDT_DT.Helpers
{
    /// <summary>
    /// Quy định khung giờ làm việc cố định để khách hàng nhắn tin trực tiếp với nhân viên TechCare.
    /// </summary>
    public static class SupportHoursHelper
    {
        public static readonly TimeSpan StartTime = new(8, 0, 0);   // 08:00
        public static readonly TimeSpan EndTime = new(21, 30, 0);   // 21:30
        public const string WorkingHoursLabel = "08:00 - 21:30";

        public record SupportHoursStatus(
            bool IsWithinWorkingHours,
            DateTime LocalNow,
            string WorkingHoursLabel,
            string StatusMessage);

        public static DateTime GetVietnamNow()
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            }
            catch
            {
                return DateTime.UtcNow.AddHours(7);
            }
        }

        public static SupportHoursStatus GetStatus(DateTime? overrideLocalNow = null)
        {
            var localNow = overrideLocalNow ?? GetVietnamNow();
            var tod = localNow.TimeOfDay;
            bool isOpen = tod >= StartTime && tod <= EndTime;
            string msg = isOpen
                ? $"Nhân viên TechCare đang làm việc ({WorkingHoursLabel} hàng ngày)"
                : $"Hiện đã ngoài giờ làm việc của nhân viên ({WorkingHoursLabel} hàng ngày). Bạn vui lòng nhắn lại trong khung giờ trên hoặc hỏi Bé Mochi AI 24/7 nha!";

            return new SupportHoursStatus(isOpen, localNow, WorkingHoursLabel, msg);
        }
    }
}
