using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Helpers;
using QLDT_DT.Models;
using System.Text;
using System.Text.RegularExpressions;

namespace QLDT_DT.Controllers
{
    public class ChatController : Controller
    {
        private readonly QLDTContext _context;
        private const string OffTopicStreakKey = "TechCare_AiOffTopicStreak";

        public ChatController(QLDTContext context)
        {
            _context = context;
        }

        private void ResetOffTopicStreak()
        {
            HttpContext.Session.SetInt32(OffTopicStreakKey, 0);
        }

        public class ChatRequest
        {
            public string Message { get; set; } = string.Empty;
        }

        public class CustomerChatSendRequest
        {
            public string SessionKey { get; set; } = string.Empty;
            public string? CustomerName { get; set; }
            public string? CustomerPhone { get; set; }
            public string Message { get; set; } = string.Empty;
        }

        [HttpPost]
        public async Task<IActionResult> Ask([FromBody] ChatRequest request)
        {
            var raw = request?.Message?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(raw))
            {
                return Json(new { reply = "Dạ chào bạn nha! ✨ Mình là <strong>Bé AI TechCare</strong>. Bạn cần tìm máy xoay 360°, tính phí ship giao đến nhà, đặt lịch sửa đến nhà nhận hay kiểm tra bảo hành ạ?" });
            }

            var q = raw.ToLowerInvariant();

            if (Regex.IsMatch(q, @"^(xin chào|chào|hello|hi|hey|alo|bạn là ai|giúp gì)\b"))
            {
                ResetOffTopicStreak();
                return Json(new
                {
                    reply = "Dạ chào bạn yêu công nghệ nha! 💙✨ Mình là <strong>Bé AI TechCare</strong>, trợ lý siêu dễ thương chỉ hỗ trợ trong dữ liệu của <strong>TechCare</strong>:<br/>" +
                            "• Tư vấn điện thoại, laptop, tai nghe, loa &amp; xem xoay 360°<br/>" +
                            "• Tính phí ship giao đến nhà theo km &amp; đặt lịch sửa chữa đến nhà nhận máy<br/>" +
                            "• Tự kiểm tra mã bảo hành (<code>BH-...</code>), tiến độ sửa (<code>SC-...</code>), voucher &amp; Game QR!<br/>" +
                            "💬 Nếu muốn gặp người thật, bạn bấm qua tab <strong>Nhắn Nhân Viên</strong> ngay phía trên nhé!"
                });
            }

            var outOfScopePatterns = new[]
            {
                "thời tiết", "nấu ăn", "bóng đá", "chính trị", "tổng thống", "toán học", "giải phương trình",
                "viết code", "python", "java", "lịch sử thế giới", "địa lý", "chứng khoán", "xổ số",
                "shopee", "lazada", "tiki", "cellphones", "fpt shop", "dienmayxanh",
                "người yêu", "tình yêu", "trời mưa", "ăn gì", "đói", "troll", "ngu", "ngáo", "chảnh", "lì", "bướng"
            };
            bool hasTechCareKeyword = Regex.IsMatch(q, @"(techcare|điện thoại|iphone|samsung|galaxy|xiaomi|oppo|laptop|macbook|asus|ipad|tablet|đồng hồ|watch|tai nghe|sony|loa|marshall|phụ kiện|sạc|ốp|cường lực|360|xoay|ship|giao hàng|đến nhà|tận nhà|sửa|bảo hành|voucher|giảm giá|sinh viên|game|tích điểm|qr|combo|nhân viên|đơn hàng|chi nhánh|thái nguyên|bh-|tc-|sc-|pos-)");

            if (Regex.IsMatch(q, @"(kể chuyện|chuyện cười|joke|tấu hài|hài hước|vui tính|chán quá|buồn quá)"))
            {
                return Json(new { reply = BuildHumorousOffTopicReply(raw, q, isExplicitJoke: true) });
            }

            if (outOfScopePatterns.Any(k => q.Contains(k)) && !hasTechCareKeyword)
            {
                return Json(new { reply = BuildHumorousOffTopicReply(raw, q, isExplicitJoke: false) });
            }

            var codeMatch = Regex.Match(raw.ToUpperInvariant(), @"\b(BH-[A-Z0-9\-]+|TC-[A-Z0-9\-]+|POS-[A-Z0-9\-]+|SC-[A-Z0-9\-]+)\b");
            if (codeMatch.Success)
            {
                ResetOffTopicStreak();
                var code = codeMatch.Value;
                if (code.StartsWith("SC-"))
                {
                    var rep = await _context.RepairRequests.Include(r => r.Branch).FirstOrDefaultAsync(r => r.RequestCode == code);
                    if (rep != null)
                    {
                        return Json(new
                        {
                            reply = $"🔍 <strong>Phiếu sửa chữa {rep.RequestCode}</strong>:<br/>• Thiết bị: {rep.DeviceModel}<br/>• Trạng thái: <strong>{rep.Status}</strong><br/>• Hình thức: {(rep.ServiceDeliveryType == "HomePickup" ? $"Đến nhà nhận ({rep.DistanceKm} km - Phí {rep.PickupFee:N0} ₫)" : "Tại chi nhánh")}<br/>• Chi phí: <strong class='text-danger'>{rep.FinalCost:N0} ₫</strong><br/><a href='/Repair/Tracking?code={rep.RequestCode}'>Xem chi tiết tiến độ &rarr;</a>"
                        });
                    }
                    return Json(new { reply = $"Bé AI không tìm thấy phiếu sửa chữa mã <code>{code}</code> trong hệ thống TechCare ạ." });
                }
                else
                {
                    var ord = await _context.Orders.Include(o => o.OrderDetails).FirstOrDefaultAsync(o => o.OrderCode == code || o.WarrantyCode == code);
                    if (ord != null)
                    {
                        return Json(new
                        {
                            reply = $"🛡️ <strong>Đơn hàng / Bảo hành {ord.OrderCode}</strong>:<br/>• Mã BH: <code>{ord.WarrantyCode}</code><br/>• Trạng thái: <strong>{ord.OrderStatus}</strong> | Thanh toán: <strong>{ord.PaymentStatus}</strong><br/>• Xác thực kho: {(ord.IsStockDeducted ? "Đã xác thực & trừ kho" : "Chờ nhân viên xác thực")}<br/>• Tổng thanh toán: <strong class='text-danger'>{ord.FinalAmount:N0} ₫</strong><br/><a href='/Home/WarrantyCheck?query={ord.WarrantyCode}'>Kiểm tra chi tiết bảo hành &rarr;</a>"
                        });
                    }
                    return Json(new { reply = $"Bé AI không tìm thấy mã đơn hoặc mã bảo hành <code>{code}</code> trong dữ liệu TechCare ạ." });
                }
            }

            if (q.Contains("ship") || q.Contains("phí giao") || q.Contains("khoảng cách") || q.Contains("đến nhà") || q.Contains("tận nhà"))
            {
                ResetOffTopicStreak();
                var sb = new StringBuilder();
                sb.Append("🚚 <strong>Chính sách Ship &amp; Đến nhà nhận máy theo khoảng cách của TechCare:</strong><br/>");
                sb.Append("• <strong>Mua hàng giao đến nhà:</strong> Miễn phí (0 ₫) trong &le; 5 km | 5–15 km: 15.000 ₫ | 15–30 km: 30.000 ₫ | 30–100 km: 45.000 ₫ | &gt;100 km: 60.000 ₫.<br/>");
                sb.Append("• <strong>Sửa chữa đến nhà nhận &amp; giao trả (2 chiều):</strong> Miễn phí &le; 5 km | 5–15 km: 20.000 ₫ | 15–30 km: 40.000 ₫ | 30–100 km: 60.000 ₫.<br/>");
                sb.Append("<a href='/Repair'>Đặt lịch nhân viên đến nhà nhận ngay &rarr;</a>");
                return Json(new { reply = sb.ToString() });
            }

            if (q.Contains("sửa") || q.Contains("thay pin") || q.Contains("màn hình") || q.Contains("ép kính") || q.Contains("chi nhánh") || q.Contains("địa chỉ"))
            {
                ResetOffTopicStreak();
                var services = await _context.RepairServices.Where(s => s.IsActive).Take(4).ToListAsync();
                var branches = await _context.RepairBranches.Where(b => b.IsActive).Take(3).ToListAsync();
                var sb = new StringBuilder("🛠️ <strong>Dịch vụ Sửa chữa &amp; Chi nhánh TechCare:</strong><br/>");
                foreach (var s in services)
                {
                    sb.Append($"• {s.ServiceName}: <strong class='text-danger'>{s.EstimatedCost:N0} ₫</strong> ({s.EstimatedTime})<br/>");
                }
                sb.Append("<br/>📍 <strong>Chi nhánh:</strong><br/>");
                foreach (var b in branches)
                {
                    sb.Append($"• {b.Name} ({b.Address})<br/>");
                }
                sb.Append("<a href='/Repair'>Đặt lịch sửa chữa / Chọn đến nhà nhận &rarr;</a>");
                return Json(new { reply = sb.ToString() });
            }

            if (q.Contains("voucher") || q.Contains("giảm giá") || q.Contains("game") || q.Contains("tích điểm") || q.Contains("qr") || q.Contains("combo") || q.Contains("sinh viên") || q.Contains("nhân viên"))
            {
                ResetOffTopicStreak();
                var discounts = await _context.Discounts
                    .Where(d => d.IsActive && (d.EndDate == null || d.EndDate >= DateTime.UtcNow) && d.UsedCount < d.UsageLimit)
                    .Take(5)
                    .ToListAsync();
                var sb = new StringBuilder("🎁 <strong>Ưu đãi &amp; Tích điểm đang áp dụng tại TechCare:</strong><br/>");
                foreach (var d in discounts)
                {
                    sb.Append($"• Mã <code>{d.Code}</code>: {d.Description}<br/>");
                }
                sb.Append("• <strong>Combo mua kèm:</strong> Giảm đến 35–50% ốp lưng, kính cường lực khi chọn ở trang chi tiết máy.<br/>");
                sb.Append("• <strong>Nhân viên TechCare:</strong> Được giảm giá nội bộ trực tiếp ngay tại <a href='/Cart'>Giỏ hàng</a> và <a href='/Pos'>Quầy POS</a>.<br/>");
                sb.Append("• <strong>Chơi Game &amp; Quét QR:</strong> <a href='/Game'>Vòng quay săn điểm đổi Voucher &rarr;</a>");
                return Json(new { reply = sb.ToString() });
            }

            if (q.Contains("bảo hành"))
            {
                ResetOffTopicStreak();
                return Json(new
                {
                    reply = "🛡️ Mọi đơn hàng TechCare đều được cấp <strong>Mã bảo hành điện tử (BH-...)</strong> tự động. Bạn có thể tự kiểm tra hạn bảo hành bằng Mã BH, Mã đơn hoặc SĐT tại <a href='/Home/WarrantyCheck'>Trang Tự Check Mã Bảo Hành &rarr;</a>"
                });
            }

            var keywords = q.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 2 && !new[] { "cho", "tôi", "xem", "mua", "giá", "bao", "nhiêu", "có", "không", "máy", "nào", "tìm", "tư", "vấn", "về", "360", "xoay", "độ", "hiệu", "năng" }.Contains(w))
                .ToList();

            var allProds = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive)
                .ToListAsync();

            var matched = allProds
                .Select(p => new
                {
                    Product = p,
                    Score = keywords.Count(k =>
                        p.Name.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                        (p.Brand != null && p.Brand.Name.Contains(k, StringComparison.OrdinalIgnoreCase)) ||
                        (p.Category != null && p.Category.Name.Contains(k, StringComparison.OrdinalIgnoreCase)) ||
                        (p.CPU != null && p.CPU.Contains(k, StringComparison.OrdinalIgnoreCase)))
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Product.Id)
                .Select(x => x.Product)
                .Take(4)
                .ToList();

            if (!matched.Any() && hasTechCareKeyword)
            {
                matched = allProds.OrderByDescending(p => p.IsFeatured).Take(4).ToList();
            }

            if (matched.Any())
            {
                ResetOffTopicStreak();
                var sb = new StringBuilder("📱 <strong>Bé AI tìm thấy trong kho TechCare (hỗ trợ xem xoay 360°):</strong><br/>");
                foreach (var p in matched)
                {
                    sb.Append($"• <a href='/Home/Detail/{p.Id}'><strong>{p.Name}</strong></a> — <strong class='text-danger'>{p.SalePrice:N0} ₫</strong> (Còn {p.StockQuantity} máy) | {p.CPU}<br/>");
                }
                return Json(new { reply = sb.ToString() });
            }

            return Json(new { reply = BuildHumorousOffTopicReply(raw, q, isExplicitJoke: false) });
        }

        private string BuildHumorousOffTopicReply(string raw, string q, bool isExplicitJoke)
        {
            string safeRaw = System.Net.WebUtility.HtmlEncode(raw.Length > 45 ? raw[..45] + "..." : raw);
            int streak = (HttpContext.Session.GetInt32(OffTopicStreakKey) ?? 0) + 1;
            HttpContext.Session.SetInt32(OffTopicStreakKey, streak);

            // Mức 3+: Cố tình nói sai liên tiếp -> Cáu bực mình + Joke đuổi khéo siêu lầy
            if (!isExplicitJoke && streak >= 3)
            {
                var angryDismissJokes = new[]
                {
                    $"🚪💨 <strong>CÁU RỒI NHA (Lần {streak}):</strong> Nói sai quá tam ba bận với <em>\"{safeRaw}\"</em> rồi đấy! Mời bạn bước nhẹ ra cửa, đi làm ly trà đá cho mát não rồi quay lại hỏi điện thoại, laptop TechCare nhé! 😤🍵",
                    $"😤✋ <strong>ĐUỔI KHÉO LEVEL MAX (Lần {streak}):</strong> Hết chịu nổi độ lì của bạn luôn rồi! Bé Mochi chính thức khóa sổ <em>\"{safeRaw}\"</em> — bạn đi về nấu cơm hộ mẹ đi, khi nào cần mua iPhone hay Galaxy A57 hẵng quay lại tìm Bé! 🤬🍚",
                    $"🧹🚶‍♂️ <strong>BỰC MÌNH THẬT SỰ (Lần {streak}):</strong> Bạn nghĩ CPU của Bé rảnh lắm hay sao mà trêu hoài?! Có tin Bé dọn RAM qua <a href='/Game'>chơi Candy Crush</a> bỏ mặc bạn ở đây luôn không?! 😡🎮",
                    $"🔥🤖 <strong>BÁO ĐỘNG ĐỎ (Lần {streak}):</strong> Quạt tản nhiệt của Bé quay 10.000 vòng/phút vì bực bạn rồi nè! Thôi lượn ra tab <strong>Nhắn Nhân Viên</strong> (08:00 - 21:30) chịu trận giúp Bé đi, Bé xin phép... đi ngủ dỗi 5 phút! 💤😠",
                    $"💣💥 <strong>TUYÊN BỐ DỖI (Lần {streak}):</strong> Hỏi lạc đề gì mà dai như pin 10.000mAh vậy trời?! Thôi tiễn bạn 1 đoạn — đi chơi <a href='/Game'>Xếp gạch TechBlocks</a> xả xì-trét giùm Bé cái, đứng đây chọc AI là Bé tăng giá ship lên 1 tỷ đồng bây giờ á! 😜💸"
                };
                return angryDismissJokes[Random.Shared.Next(angryDismissJokes.Length)];
            }

            // Mức 2: Bắt đầu cáu kỉnh, bực mình nhắc khéo
            if (!isExplicitJoke && streak == 2)
            {
                var annoyedJokes = new[]
                {
                    $"😠⚡ <strong>Ê NHA (Lần 2 rồi đấy!):</strong> Vừa nhắc xong vẫn cố hỏi <em>\"{safeRaw}\"</em> là đang thử độ nóng tính của Bé Mochi đúng không? Quạt CPU bắt đầu kêu rè rè rồi nha — hỏi thêm phát nữa ngoài TechCare là Bé đuổi thiệt á! 🔥🤖",
                    $"😒🔨 <strong>BỰC MÌNH NHẸ:</strong> Lần 1 còn nể tình tấu hài, tới lần thứ 2 vẫn <em>\"{safeRaw}\"</em> là bộ vi xử lý Bé hơi cọc rồi đó bạn ơi! Cho bạn 1 cơ hội cuối hỏi về máy xoay 360°, ship hay bảo hành nha! 😤📱",
                    $"😤🌋 <strong>CẢNH CÁO LẦN 2:</strong> Trời ơi là trời, người ta là AI bán điện thoại TechCare mà cứ bắt trả lời <em>\"{safeRaw}\"</em> hoài! Tại sao AI không bị tăng huyết áp? Tại có mạch điện bốc khói luôn rồi nè! Hỏi đàng hoàng không Bé đuổi đó nha! 💥😂"
                };
                return annoyedJokes[Random.Shared.Next(annoyedJokes.Length)];
            }

            // Mức 1 (hoặc hỏi Joke trực tiếp): Bướng bỉnh dễ thương + Joke hài hước
            string sassyLead;
            if (isExplicitJoke)
            {
                sassyLead = "Ơ kìa, tưởng hỏi mua máy ai dè vào rủ <strong>Bé Mochi</strong> tấu hài hả? Chốt đơn luôn, Bé chấp hết! 🎭😎";
            }
            else if (Regex.IsMatch(q, @"(ngu|ngáo|dốt|chảnh|láo|bướng|lì|troll)"))
            {
                sassyLead = $"Ủa alo? Nói <em>\"{safeRaw}\"</em> làm tổn thương con chip AI 8 nhân của Bé đấy nhé, hơi bị bướng rồi nha! 😤🤖 Cơ mà Bé không thèm chấp đâu — vì bộ nhớ Bé xịn chỉ dùng để nhớ giá máy TechCare thôi!";
            }
            else if (q.Contains("thời tiết") || q.Contains("mưa") || q.Contains("nắng"))
            {
                sassyLead = "Ơ hay, nhìn Bé giống đài khí tượng thủy văn lắm hay sao mà hỏi thời tiết thế? 🌤️😏 Nắng mưa là chuyện của trời, còn rơi vỡ màn hình là chuyện để TechCare <strong>đến nhà nhận</strong> lo nha!";
            }
            else if (q.Contains("nấu ăn") || q.Contains("ăn gì") || q.Contains("đói"))
            {
                sassyLead = "Xin lỗi chứ Bé ăn... điện lưới quốc gia chứ không biết nấu cơm đâu nhé! ⚡😜 Đói quá thì ra ăn bát bún rồi quay lại chốt con Galaxy A57 cho tỉnh táo nè!";
            }
            else if (q.Contains("người yêu") || q.Contains("tình yêu") || q.Contains("ế"))
            {
                sassyLead = "Ê nha, tự nhiên hỏi chuyện tình cảm với một con AI độc thân toàn tập là sao trời? 🙄💘 Người yêu thì hên xui, chứ điện thoại lag quá đổi máy ở TechCare là hết 'ế' pin liền!";
            }
            else if (q.Contains("shopee") || q.Contains("lazada") || q.Contains("tiki") || q.Contains("cellphones") || q.Contains("fpt") || q.Contains("dienmayxanh"))
            {
                sassyLead = "Chà chà, đứng trong nhà <strong>TechCare</strong> mà lại đi réo tên hàng xóm hả bạn ơi? 😒🔥 Ở đây mới có xoay 360° nét căng + ship đến nhà + game Candy Crush săn Xu nha, đi đâu cho xa!";
            }
            else
            {
                sassyLead = $"Khoan đã bạn ơi, hỏi <em>\"{safeRaw}\"</em> là đang thử thách độ 'bướng' của <strong>Bé Mochi AI</strong> đúng không? 😎📡 Câu này nằm ngoài sổ hộ khẩu TechCare nên Bé xin phép... từ chối khéo bằng một pha cà khịa nhẹ nha!";
            }

            var sassyJokes = new[]
            {
                "😂 <strong>Joke bướng:</strong> Tại sao cái điện thoại không bao giờ cãi nhau với bạn? Vì nó có sẵn <strong>Byte</strong> để nhai, <strong>RAM</strong> để nuốt — chứ ai rảnh đâu mà đôi co với người thích hỏi lạc đề! 😜📱",
                "🔋 <strong>Cà khịa nhẹ:</strong> Pin 1% người ta còn biết đi cắm sạc, chứ hỏi lạc đề thế này thì đến sạc nhanh 120W cũng không cứu nổi CPU của Bé mất! ⚡😂",
                "🖱️ <strong>Sự thật mất lòng:</strong> Con chuột máy tính cả ngày bị click vô đầu mà còn không kêu ca, chứ bạn cứ hỏi ngoài kho TechCare hoài là Bé cho 'tắt màn hình' đi ngủ bây giờ á! 🐭💤",
                "💸 <strong>Joke đầu tháng:</strong> Hỏi linh tinh tốn calo lắm, chi bằng vào <a href='/Game'><strong>Candy Crush &amp; Xếp Gạch</strong></a> săn 150 Xu/ngày đổi Voucher giảm giá cho đỡ phí thanh xuân nè! 🎮✨",
                "🛠️ <strong>Thông điệp vũ trụ:</strong> Mọi câu chuyện không liên quan tới <em>sản phẩm 360°, ship giao đến nhà, sửa đến nhà nhận, check mã BH</em> đều sẽ bị Bé Mochi... đánh dấu 'đã xem và đi pha trà sữa' nhé! 🧋😎"
            };

            int idx = Random.Shared.Next(sassyJokes.Length);
            return $"{sassyLead}<br/>{sassyJokes[idx]}";
        }

        [HttpGet]
        public async Task<IActionResult> GetConversation(string sessionKey)
        {
            var status = SupportHoursHelper.GetStatus();
            if (string.IsNullOrWhiteSpace(sessionKey))
            {
                return Json(new
                {
                    messages = Array.Empty<object>(),
                    isWithinHours = status.IsWithinWorkingHours,
                    workingHours = status.WorkingHoursLabel,
                    currentTime = status.LocalNow.ToString("HH:mm"),
                    statusMessage = status.StatusMessage
                });
            }

            var key = sessionKey.Trim();
            var list = await _context.ChatMessages
                .Where(m => m.SessionKey == key)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new
                {
                    m.Id,
                    m.SenderRole,
                    m.SenderName,
                    m.Message,
                    Time = m.CreatedAt.ToLocalTime().ToString("HH:mm")
                })
                .ToListAsync();

            return Json(new
            {
                messages = list,
                isWithinHours = status.IsWithinWorkingHours,
                workingHours = status.WorkingHoursLabel,
                currentTime = status.LocalNow.ToString("HH:mm"),
                statusMessage = status.StatusMessage
            });
        }

        [HttpPost]
        public async Task<IActionResult> SendCustomerMessage([FromBody] CustomerChatSendRequest req)
        {
            var status = SupportHoursHelper.GetStatus();
            if (!status.IsWithinWorkingHours)
            {
                return Json(new
                {
                    success = false,
                    isWithinHours = false,
                    workingHours = status.WorkingHoursLabel,
                    currentTime = status.LocalNow.ToString("HH:mm"),
                    message = status.StatusMessage
                });
            }

            if (req == null || string.IsNullOrWhiteSpace(req.SessionKey) || string.IsNullOrWhiteSpace(req.Message))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập nội dung tin nhắn!" });
            }

            var key = req.SessionKey.Trim();
            string customerName = req.CustomerName?.Trim() ?? "";
            string? customerPhone = req.CustomerPhone?.Trim();

            if (User.Identity?.IsAuthenticated == true)
            {
                var u = await _context.Users.FirstOrDefaultAsync(x => x.Username == User.Identity.Name);
                if (u != null)
                {
                    if (string.IsNullOrWhiteSpace(customerName)) customerName = u.FullName;
                    if (string.IsNullOrWhiteSpace(customerPhone)) customerPhone = u.PhoneNumber;
                }
            }
            if (string.IsNullOrWhiteSpace(customerName)) customerName = "Khách TechCare";

            var session = await _context.ChatSessions.FirstOrDefaultAsync(s => s.SessionKey == key);
            if (session == null)
            {
                session = new ChatSession
                {
                    SessionKey = key,
                    CustomerName = customerName,
                    CustomerPhone = customerPhone,
                    StartedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddDays(30),
                    IsClosed = false
                };
                await _context.ChatSessions.AddAsync(session);
            }

            var msg = new ChatMessage
            {
                SessionKey = key,
                CustomerName = customerName,
                CustomerPhone = customerPhone,
                SenderRole = "Customer",
                SenderName = customerName,
                Message = req.Message.Trim(),
                IsReadByStaff = false,
                CreatedAt = DateTime.UtcNow
            };

            await _context.ChatMessages.AddAsync(msg);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                isWithinHours = true,
                workingHours = status.WorkingHoursLabel,
                currentTime = status.LocalNow.ToString("HH:mm"),
                item = new
                {
                    msg.Id,
                    msg.SenderRole,
                    msg.SenderName,
                    msg.Message,
                    Time = msg.CreatedAt.ToLocalTime().ToString("HH:mm")
                }
            });
        }
    }
}
