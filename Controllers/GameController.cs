using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;

namespace QLDT_DT.Controllers
{
    public class GameController : Controller
    {
        private readonly QLDTContext _context;
        private const string GuestPointsSessionKey = "TechCare_GuestPoints";
        private const string GuestSubjectSessionKey = "TechCare_GuestGameKey";
        public const int MaxDailyGameCoins = 150;
        public const int FreeDailyWheelSpins = 1;

        public GameController(QLDTContext context)
        {
            _context = context;
        }

        public class EarnCoinsRequest
        {
            public string Game { get; set; } = "candy";
            public int Score { get; set; }
            public int Coins { get; set; }
            public string? Phone { get; set; }
        }

        private async Task<Customer?> ResolveCurrentCustomerAsync(string? phone = null)
        {
            if (!string.IsNullOrWhiteSpace(phone))
            {
                return await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == phone.Trim());
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == User.Identity.Name);
                if (user != null)
                {
                    var cust = !string.IsNullOrWhiteSpace(user.PhoneNumber)
                        ? await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == user.PhoneNumber)
                        : null;

                    if (cust == null)
                    {
                        cust = new Customer
                        {
                            FullName = user.FullName,
                            PhoneNumber = user.PhoneNumber ?? ("09" + user.Id.ToString("D8")),
                            Email = user.Email,
                            Points = 20
                        };
                        await _context.Customers.AddAsync(cust);
                        await _context.SaveChangesAsync();
                    }
                    return cust;
                }
            }
            return null;
        }

        private string ResolveSubjectKey(Customer? customer, string? phone)
        {
            if (customer != null) return "CUST-" + customer.PhoneNumber;
            if (!string.IsNullOrWhiteSpace(phone)) return "PHONE-" + phone.Trim();

            var key = HttpContext.Session.GetString(GuestSubjectSessionKey);
            if (string.IsNullOrEmpty(key))
            {
                key = "GUEST-" + Guid.NewGuid().ToString("N")[..10].ToUpper();
                HttpContext.Session.SetString(GuestSubjectSessionKey, key);
            }
            return key;
        }

        private async Task<DailyGameLog> GetOrCreateTodayLogAsync(string subjectKey)
        {
            var today = DateTime.Now.Date;
            var log = await _context.DailyGameLogs
                .FirstOrDefaultAsync(l => l.SubjectKey == subjectKey && l.PlayDate == today);

            if (log == null)
            {
                log = new DailyGameLog
                {
                    SubjectKey = subjectKey,
                    PlayDate = today,
                    WheelSpinsUsed = 0,
                    BonusSpinsAllowed = 0,
                    DailyGameCoinsEarned = 0
                };
                await _context.DailyGameLogs.AddAsync(log);
                await _context.SaveChangesAsync();
            }
            return log;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? phone)
        {
            var customer = await ResolveCurrentCustomerAsync(phone);
            int points = customer?.Points ?? (HttpContext.Session.GetInt32(GuestPointsSessionKey) ?? 0);
            var subjectKey = ResolveSubjectKey(customer, phone);
            var todayLog = await GetOrCreateTodayLogAsync(subjectKey);

            var gameDiscounts = await _context.Discounts
                .Where(d => d.IsActive && (d.Code.StartsWith("GAME") || d.Code.StartsWith("DAY"))
                            && (d.EndDate == null || d.EndDate >= DateTime.UtcNow)
                            && d.UsedCount < d.UsageLimit)
                .OrderByDescending(d => d.Id)
                .Take(8)
                .ToListAsync();

            ViewBag.Customer = customer;
            ViewBag.Points = points;
            ViewBag.Phone = phone ?? customer?.PhoneNumber;
            ViewBag.GameDiscounts = gameDiscounts;
            ViewBag.SpinsRemaining = Math.Max(0, (FreeDailyWheelSpins + todayLog.BonusSpinsAllowed) - todayLog.WheelSpinsUsed);
            ViewBag.DailyCoinsEarned = todayLog.DailyGameCoinsEarned;
            ViewBag.MaxDailyGameCoins = MaxDailyGameCoins;
            return View();
        }

        // Quét mã QR trên hóa đơn để nhận điểm thưởng + tặng 1 lượt quay thêm
        [HttpGet]
        public async Task<IActionResult> ClaimOrderPoints(string orderCode)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
            {
                TempData["ErrorMessage"] = "Mã đơn hàng QR không hợp lệ!";
                return RedirectToAction(nameof(Index));
            }

            var order = await _context.Orders
                .Include(o => o.Customer)
                .FirstOrDefaultAsync(o => o.OrderCode == orderCode.Trim().ToUpper());

            if (order == null)
            {
                TempData["ErrorMessage"] = $"Không tìm thấy đơn hàng [{orderCode}] để tích điểm QR!";
                return RedirectToAction(nameof(Index));
            }

            if (order.IsLoyaltyClaimed)
            {
                TempData["ErrorMessage"] = $"Mã QR của đơn [{order.OrderCode}] đã được quét tích điểm trước đó rồi!";
                return RedirectToAction(nameof(Index), new { phone = order.CustomerPhone });
            }

            int pts = order.RewardPoints > 0 ? order.RewardPoints : Math.Max(5, (int)(order.FinalAmount / 100000m));
            if (order.Customer != null)
            {
                order.Customer.Points += pts;
            }
            else
            {
                int current = HttpContext.Session.GetInt32(GuestPointsSessionKey) ?? 0;
                HttpContext.Session.SetInt32(GuestPointsSessionKey, current + pts);
            }

            var subjectKey = ResolveSubjectKey(order.Customer, order.CustomerPhone);
            var todayLog = await GetOrCreateTodayLogAsync(subjectKey);
            todayLog.BonusSpinsAllowed += 1;

            order.IsLoyaltyClaimed = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Quét QR thành công! Bạn đã nhận +{pts} Xu TechCare & +1 lượt quay thưởng từ đơn [{order.OrderCode}]!";
            return RedirectToAction(nameof(Index), new { phone = order.CustomerPhone });
        }

        // Vòng quay may mắn: Giới hạn 1 lượt miễn phí mỗi ngày, có ô Chúc bạn may mắn lần sau & ô tặng mã giảm giá theo ngày
        [HttpPost]
        public async Task<IActionResult> Spin(string? phone)
        {
            var customer = await ResolveCurrentCustomerAsync(phone);
            var subjectKey = ResolveSubjectKey(customer, phone);
            var todayLog = await GetOrCreateTodayLogAsync(subjectKey);

            int spinsRemaining = (FreeDailyWheelSpins + todayLog.BonusSpinsAllowed) - todayLog.WheelSpinsUsed;
            if (spinsRemaining <= 0)
            {
                return Json(new
                {
                    success = false,
                    spinsRemaining = 0,
                    message = "Hôm nay bạn đã dùng hết lượt quay (1 lượt miễn phí/ngày)! Hãy chơi Candy Crush / Xếp gạch để kiếm Xu đổi lượt hoặc quay lại vào ngày mai nhé."
                });
            }

            // 8 ô vòng quay:
            // 0: +20 Xu | 1: Chúc bạn may mắn lần sau | 2: +50 Xu | 3: Mã Giảm 50K Hôm Nay
            // 4: +30 Xu | 5: Chúc bạn may mắn lần sau | 6: Mã Giảm 10% Hôm Nay | 7: +100 Xu
            int idx = Random.Shared.Next(8);
            todayLog.WheelSpinsUsed += 1;

            int wonPoints = 0;
            string? dailyVoucherCode = null;
            string msg;

            switch (idx)
            {
                case 0:
                    wonPoints = 20;
                    msg = "Chúc mừng! Bạn vừa quay trúng +20 Xu TechCare!";
                    break;
                case 2:
                    wonPoints = 50;
                    msg = "Tuyệt vời! Bạn vừa quay trúng +50 Xu TechCare!";
                    break;
                case 4:
                    wonPoints = 30;
                    msg = "Chúc mừng! Bạn vừa quay trúng +30 Xu TechCare!";
                    break;
                case 7:
                    wonPoints = 100;
                    msg = "JACKPOT! Bạn vừa quay trúng +100 Xu TechCare!";
                    break;
                case 3:
                    dailyVoucherCode = "DAY50K-" + Guid.NewGuid().ToString("N")[..5].ToUpper();
                    await _context.Discounts.AddAsync(new Discount
                    {
                        Code = dailyVoucherCode,
                        Description = $"Quà vòng quay ngày {DateTime.Now:dd/MM}: Giảm 50.000 ₫ đơn từ 500k",
                        DiscountType = "FixedAmount",
                        DiscountValue = 50000,
                        MinOrderAmount = 500000,
                        MaxDiscountAmount = 50000,
                        StartDate = DateTime.UtcNow.AddMinutes(-5),
                        EndDate = DateTime.UtcNow.Date.AddDays(1),
                        UsageLimit = 1,
                        UsedCount = 0,
                        IsActive = true
                    });
                    msg = $"Trúng quà tặng theo ngày! Mã giảm giá 50.000 ₫ hôm nay của bạn: {dailyVoucherCode}";
                    break;
                case 6:
                    dailyVoucherCode = "DAY10P-" + Guid.NewGuid().ToString("N")[..5].ToUpper();
                    await _context.Discounts.AddAsync(new Discount
                    {
                        Code = dailyVoucherCode,
                        Description = $"Quà vòng quay ngày {DateTime.Now:dd/MM}: Giảm 10% tối đa 300k",
                        DiscountType = "Percentage",
                        DiscountValue = 10,
                        MinOrderAmount = 1000000,
                        MaxDiscountAmount = 300000,
                        StartDate = DateTime.UtcNow.AddMinutes(-5),
                        EndDate = DateTime.UtcNow.Date.AddDays(1),
                        UsageLimit = 1,
                        UsedCount = 0,
                        IsActive = true
                    });
                    msg = $"Trúng quà tặng theo ngày! Mã giảm giá 10% hôm nay của bạn: {dailyVoucherCode}";
                    break;
                default:
                    wonPoints = 0;
                    msg = "Chúc bạn may mắn lần sau nhé! Hãy thử sức với Candy Crush hoặc Xếp gạch để săn thêm Xu nha!";
                    break;
            }

            int totalPoints;
            if (customer != null)
            {
                customer.Points += wonPoints;
                totalPoints = customer.Points;
            }
            else
            {
                int current = HttpContext.Session.GetInt32(GuestPointsSessionKey) ?? 0;
                totalPoints = current + wonPoints;
                HttpContext.Session.SetInt32(GuestPointsSessionKey, totalPoints);
            }

            await _context.SaveChangesAsync();
            int newRemaining = Math.Max(0, (FreeDailyWheelSpins + todayLog.BonusSpinsAllowed) - todayLog.WheelSpinsUsed);

            return Json(new
            {
                success = true,
                slotIndex = idx,
                wonPoints,
                dailyVoucherCode,
                totalPoints,
                spinsRemaining = newRemaining,
                message = msg
            });
        }

        // Đổi Xu để mua thêm 1 lượt Vòng quay hoặc đổi Voucher theo ngày
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BuyExtraSpin(string? phone)
        {
            const int cost = 30;
            var customer = await ResolveCurrentCustomerAsync(phone);
            int currentPoints = customer?.Points ?? (HttpContext.Session.GetInt32(GuestPointsSessionKey) ?? 0);

            if (currentPoints < cost)
            {
                TempData["ErrorMessage"] = $"Cần {cost} Xu để đổi thêm 1 lượt quay hôm nay (Bạn hiện có {currentPoints} Xu).";
                return RedirectToAction(nameof(Index), new { phone });
            }

            if (customer != null) customer.Points -= cost;
            else HttpContext.Session.SetInt32(GuestPointsSessionKey, currentPoints - cost);

            var subjectKey = ResolveSubjectKey(customer, phone);
            var todayLog = await GetOrCreateTodayLogAsync(subjectKey);
            todayLog.BonusSpinsAllowed += 1;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã đổi 30 Xu thành +1 lượt Vòng Quay May Mắn hôm nay!";
            return RedirectToAction(nameof(Index), new { phone });
        }

        // Tích điểm từ Candy Crush (TechMatch) & Xếp Gạch (TechBlocks) — CÓ GIỚI HẠN XU THEO NGÀY (150 Xu/ngày)
        [HttpPost]
        public async Task<IActionResult> EarnGameCoins([FromBody] EarnCoinsRequest req)
        {
            if (req == null || req.Coins <= 0)
            {
                return Json(new { success = false, message = "Chưa có Xu thưởng hợp lệ." });
            }

            var customer = await ResolveCurrentCustomerAsync(req.Phone);
            var subjectKey = ResolveSubjectKey(customer, req.Phone);
            var todayLog = await GetOrCreateTodayLogAsync(subjectKey);

            int remainingCap = Math.Max(0, MaxDailyGameCoins - todayLog.DailyGameCoinsEarned);
            if (remainingCap <= 0)
            {
                int currentPts = customer?.Points ?? (HttpContext.Session.GetInt32(GuestPointsSessionKey) ?? 0);
                return Json(new
                {
                    success = false,
                    awardedCoins = 0,
                    dailyCoinsEarned = todayLog.DailyGameCoinsEarned,
                    dailyCoinCap = MaxDailyGameCoins,
                    totalPoints = currentPts,
                    message = $"Bạn đã đạt giới hạn tối đa {MaxDailyGameCoins} Xu/ngày từ trò chơi! Quay lại vào ngày mai để săn tiếp nhé."
                });
            }

            int awarded = Math.Min(Math.Min(req.Coins, 30), remainingCap);
            todayLog.DailyGameCoinsEarned += awarded;

            int totalPoints;
            if (customer != null)
            {
                customer.Points += awarded;
                totalPoints = customer.Points;
            }
            else
            {
                int current = HttpContext.Session.GetInt32(GuestPointsSessionKey) ?? 0;
                totalPoints = current + awarded;
                HttpContext.Session.SetInt32(GuestPointsSessionKey, totalPoints);
            }

            await _context.SaveChangesAsync();

            var gameTitle = req.Game == "tetris" ? "Xếp Gạch TechBlocks" : "Ghép Kẹo Candy TechMatch";
            return Json(new
            {
                success = true,
                awardedCoins = awarded,
                dailyCoinsEarned = todayLog.DailyGameCoinsEarned,
                dailyCoinCap = MaxDailyGameCoins,
                totalPoints,
                message = $"+{awarded} Xu từ {gameTitle}! (Hôm nay: {todayLog.DailyGameCoinsEarned}/{MaxDailyGameCoins} Xu)"
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RedeemVoucher(int tier, string? phone)
        {
            int requiredPoints;
            string prefix;
            string discountType;
            decimal discountValue;
            decimal minOrder;
            decimal? maxDiscount;
            string desc;

            switch (tier)
            {
                case 1:
                    requiredPoints = 50;
                    prefix = "GAME50K";
                    discountType = "FixedAmount";
                    discountValue = 50000;
                    minOrder = 500000;
                    maxDiscount = 50000;
                    desc = $"Mã đổi Xu ({DateTime.Now:dd/MM}): Giảm 50.000 ₫ đơn từ 500k";
                    break;
                case 2:
                    requiredPoints = 100;
                    prefix = "GAME150K";
                    discountType = "FixedAmount";
                    discountValue = 150000;
                    minOrder = 1500000;
                    maxDiscount = 150000;
                    desc = $"Mã đổi Xu ({DateTime.Now:dd/MM}): Giảm 150.000 ₫ đơn từ 1.5 triệu";
                    break;
                case 3:
                    requiredPoints = 200;
                    prefix = "GAME15P";
                    discountType = "Percentage";
                    discountValue = 15;
                    minOrder = 2000000;
                    maxDiscount = 500000;
                    desc = $"Mã VIP đổi Xu ({DateTime.Now:dd/MM}): Giảm 15% tối đa 500k";
                    break;
                default:
                    TempData["ErrorMessage"] = "Gói đổi điểm không hợp lệ!";
                    return RedirectToAction(nameof(Index), new { phone });
            }

            var customer = await ResolveCurrentCustomerAsync(phone);
            int currentPoints = customer?.Points ?? (HttpContext.Session.GetInt32(GuestPointsSessionKey) ?? 0);

            if (currentPoints < requiredPoints)
            {
                TempData["ErrorMessage"] = $"Bạn hiện có {currentPoints} Xu, cần tối thiểu {requiredPoints} Xu để đổi mã này!";
                return RedirectToAction(nameof(Index), new { phone });
            }

            if (customer != null)
            {
                customer.Points -= requiredPoints;
            }
            else
            {
                HttpContext.Session.SetInt32(GuestPointsSessionKey, currentPoints - requiredPoints);
            }

            var code = $"{prefix}-{Guid.NewGuid().ToString("N")[..5].ToUpper()}";
            var voucher = new Discount
            {
                Code = code,
                Description = desc,
                DiscountType = discountType,
                DiscountValue = discountValue,
                MinOrderAmount = minOrder,
                MaxDiscountAmount = maxDiscount,
                StartDate = DateTime.UtcNow.AddMinutes(-5),
                EndDate = DateTime.UtcNow.Date.AddDays(7),
                UsageLimit = 1,
                UsedCount = 0,
                IsActive = true
            };

            await _context.Discounts.AddAsync(voucher);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đổi thành công mã giảm giá [{code}]! Hãy bấm 'Dùng ngay' để áp dụng vào Giỏ hàng.";
            return RedirectToAction(nameof(Index), new { phone });
        }
    }
}
