using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Helpers;
using QLDT_DT.Models;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminChatController : Controller
    {
        private readonly QLDTContext _context;

        public AdminChatController(QLDTContext context)
        {
            _context = context;
        }

        public class ConversationSummaryDto
        {
            public string SessionKey { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string? CustomerPhone { get; set; }
            public string LastMessage { get; set; } = string.Empty;
            public DateTime LastTime { get; set; }
            public int UnreadCount { get; set; }
        }

        public class StaffReplyRequest
        {
            public string SessionKey { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? sessionKey)
        {
            var status = SupportHoursHelper.GetStatus();
            var allMsgs = await _context.ChatMessages
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();

            var conversations = allMsgs
                .GroupBy(m => m.SessionKey)
                .Select(g =>
                {
                    var latest = g.OrderByDescending(x => x.CreatedAt).First();
                    var custMsg = g.FirstOrDefault(x => x.SenderRole == "Customer") ?? latest;
                    return new ConversationSummaryDto
                    {
                        SessionKey = g.Key,
                        CustomerName = custMsg.CustomerName,
                        CustomerPhone = custMsg.CustomerPhone,
                        LastMessage = latest.Message,
                        LastTime = latest.CreatedAt,
                        UnreadCount = g.Count(x => x.SenderRole == "Customer" && !x.IsReadByStaff)
                    };
                })
                .OrderByDescending(c => c.LastTime)
                .ToList();

            var selectedKey = !string.IsNullOrWhiteSpace(sessionKey)
                ? sessionKey.Trim()
                : conversations.FirstOrDefault()?.SessionKey;

            var activeMessages = new List<ChatMessage>();
            if (!string.IsNullOrEmpty(selectedKey))
            {
                activeMessages = await _context.ChatMessages
                    .Where(m => m.SessionKey == selectedKey)
                    .OrderBy(m => m.CreatedAt)
                    .ToListAsync();

                var unread = activeMessages.Where(m => m.SenderRole == "Customer" && !m.IsReadByStaff).ToList();
                if (unread.Any())
                {
                    foreach (var u in unread) u.IsReadByStaff = true;
                    await _context.SaveChangesAsync();
                }
            }

            ViewBag.Conversations = conversations;
            ViewBag.SelectedSessionKey = selectedKey;
            ViewBag.IsWithinHours = status.IsWithinWorkingHours;
            ViewBag.WorkingHours = status.WorkingHoursLabel;
            ViewBag.CurrentTime = status.LocalNow.ToString("HH:mm");
            return View(activeMessages);
        }

        [HttpGet]
        public async Task<IActionResult> MessagesJson(string sessionKey)
        {
            var status = SupportHoursHelper.GetStatus();
            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                return Json(new { messages = Array.Empty<object>(), isWithinHours = status.IsWithinWorkingHours, workingHours = status.WorkingHoursLabel });
            }

            var key = sessionKey.Trim();
            var msgs = await _context.ChatMessages
                .Where(m => m.SessionKey == key)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            var unread = msgs.Where(m => m.SenderRole == "Customer" && !m.IsReadByStaff).ToList();
            if (unread.Any())
            {
                foreach (var u in unread) u.IsReadByStaff = true;
                await _context.SaveChangesAsync();
            }

            return Json(new
            {
                isWithinHours = status.IsWithinWorkingHours,
                workingHours = status.WorkingHoursLabel,
                messages = msgs.Select(m => new
                {
                    m.Id,
                    m.SenderRole,
                    m.SenderName,
                    m.Message,
                    Time = m.CreatedAt.ToLocalTime().ToString("HH:mm")
                })
            });
        }

        [HttpPost]
        public async Task<IActionResult> Reply([FromBody] StaffReplyRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.SessionKey) || string.IsNullOrWhiteSpace(req.Message))
            {
                return BadRequest(new { success = false, message = "Nội dung phản hồi trống!" });
            }

            var key = req.SessionKey.Trim();
            var cust = await _context.ChatMessages
                .Where(m => m.SessionKey == key)
                .OrderBy(m => m.CreatedAt)
                .FirstOrDefaultAsync();

            var staffDisplay = User.FindFirst(System.Security.Claims.ClaimTypes.GivenName)?.Value
                               ?? User.Identity?.Name
                               ?? "Nhân viên TechCare";

            var replyMsg = new ChatMessage
            {
                SessionKey = key,
                CustomerName = cust?.CustomerName ?? "Khách TechCare",
                CustomerPhone = cust?.CustomerPhone,
                SenderRole = User.IsInRole("Admin") ? "Admin" : "Staff",
                SenderName = staffDisplay,
                Message = req.Message.Trim(),
                IsReadByStaff = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.ChatMessages.AddAsync(replyMsg);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                item = new
                {
                    replyMsg.Id,
                    replyMsg.SenderRole,
                    replyMsg.SenderName,
                    replyMsg.Message,
                    Time = replyMsg.CreatedAt.ToLocalTime().ToString("HH:mm")
                }
            });
        }
    }
}
