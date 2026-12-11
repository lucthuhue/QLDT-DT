using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Controllers
{
    public class AccountController : Controller
    {
        private readonly QLDTContext _context;

        public AccountController(QLDTContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin") || User.IsInRole("Staff"))
                {
                    return RedirectToAction("Index", "Admin");
                }
                return RedirectToAction("Index", "Home");
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // Đăng nhập: Hiển thị lỗi mật khẩu/tên đăng nhập trực tiếp trên form; lỗi 403 khi tài khoản bị khóa/xóa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == model.Username.Trim());
            if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không chính xác. Vui lòng kiểm tra lại!");
                return View(model);
            }

            // Khi tài khoản bị Admin khóa hoặc vô hiệu hóa -> Chuyển sang trang lỗi 403 Forbidden chuẩn website
            if (!user.IsActive)
            {
                return RedirectToAction("AccessDenied", new { reason = "locked" });
            }

            // Gán Claims chuẩn bảo mật
            var department = user.Department ?? (user.Role == "Admin" ? "Ban Giám Đốc" : (user.Role == "Staff" ? "Bán hàng & POS" : "Khách hàng thân thiết"));
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.GivenName, user.FullName),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim("Department", department),
                new Claim("CanManageProducts", (user.Role == "Admin" || user.Role == "Staff") ? "True" : "False"),
                new Claim("CanDeleteProducts", (user.Role == "Admin") ? "True" : "False")
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(2)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            if (user.Role == "Admin" || user.Role == "Staff")
            {
                return RedirectToAction("Index", "Admin");
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // Đăng ký: Kiểm tra tài khoản hoặc SĐT đã tồn tại -> báo lỗi cảnh báo nổi bật
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1. Kiểm tra username đã tồn tại chưa
            var existingUsername = await _context.Users.AnyAsync(u => u.Username.ToLower() == model.Username.Trim().ToLower());
            if (existingUsername)
            {
                ModelState.AddModelError("Username", "CẢNH BÁO LỖI: Tên đăng nhập này đã tồn tại trong hệ thống TechCare! Vui lòng chọn tên đăng nhập khác hoặc chuyển sang Đăng nhập.");
                TempData["ErrorMessage"] = $"Cảnh báo: Tên tài khoản [{model.Username}] đã được đăng ký trước đó!";
                return View(model);
            }

            // 2. Kiểm tra số điện thoại đã tồn tại
            var existingPhone = await _context.Users.AnyAsync(u => u.PhoneNumber == model.PhoneNumber.Trim());
            if (existingPhone)
            {
                ModelState.AddModelError("PhoneNumber", "CẢNH BÁO LỖI: Số điện thoại này đã được liên kết với một tài khoản TechCare khác! Vui lòng sử dụng số điện thoại khác hoặc đăng nhập.");
                TempData["ErrorMessage"] = $"Cảnh báo: Số điện thoại [{model.PhoneNumber}] đã tồn tại trong hệ thống!";
                return View(model);
            }

            var user = new User
            {
                Username = model.Username.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                Email = model.Email?.Trim(),
                Role = "Customer",
                Department = "Khách hàng thân thiết",
                IsActive = true
            };

            await _context.Users.AddAsync(user);

            // Kiểm tra và tạo luôn hồ sơ khách hàng
            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == model.PhoneNumber.Trim());
            if (customer == null)
            {
                customer = new Customer
                {
                    FullName = model.FullName.Trim(),
                    PhoneNumber = model.PhoneNumber.Trim(),
                    Email = model.Email?.Trim()
                };
                await _context.Customers.AddAsync(customer);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đăng ký tài khoản TechCare thành công! Bạn có thể đăng nhập ngay bây giờ.";
            return RedirectToAction(nameof(Login));
        }

        // Xem hồ sơ cá nhân & quyền & đơn hàng
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var username = User.Identity?.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
            {
                return NotFound();
            }

            Customer? customer = null;
            List<Order> orders = new();

            if (!string.IsNullOrEmpty(user.PhoneNumber))
            {
                customer = await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == user.PhoneNumber);
                orders = await _context.Orders
                    .Include(o => o.OrderDetails)
                        .ThenInclude(od => od.Product)
                    .Where(o => (customer != null && o.CustomerId == customer.Id) || o.CustomerPhone == user.PhoneNumber)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();
            }

            var claimsList = User.Claims.Select(c => new ClaimDto
            {
                Type = c.Type.Contains("/") ? c.Type.Substring(c.Type.LastIndexOf('/') + 1) : c.Type,
                Value = c.Value
            }).ToList();

            if (User.IsInRole("Admin") || User.IsInRole("Staff"))
            {
                ViewBag.PendingVerifyOrders = await _context.Orders
                    .Include(o => o.OrderDetails)
                    .Where(o => !o.IsStockDeducted && o.OrderStatus != "DaHuy")
                    .OrderByDescending(o => o.OrderDate)
                    .Take(15)
                    .ToListAsync();
            }

            var viewModel = new ProfileViewModel
            {
                User = user,
                Customer = customer,
                Orders = orders,
                Claims = claimsList
            };

            return View(viewModel);
        }

        // Cập nhật địa chỉ mặc định của khách hàng
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfileAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address) || address.Trim().Length < 5)
            {
                TempData["ErrorMessage"] = "Vui lòng nhập địa chỉ hợp lệ (tối thiểu 5 ký tự)!";
                return RedirectToAction(nameof(Profile));
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == User.Identity!.Name);
            if (user == null) return NotFound();

            var customer = !string.IsNullOrWhiteSpace(user.PhoneNumber)
                ? await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == user.PhoneNumber)
                : null;

            if (customer == null)
            {
                customer = new Customer
                {
                    FullName = user.FullName,
                    PhoneNumber = user.PhoneNumber ?? ("09" + user.Id.ToString("D8")),
                    Email = user.Email,
                    Address = address.Trim()
                };
                await _context.Customers.AddAsync(customer);
            }
            else
            {
                customer.Address = address.Trim();
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Cập nhật địa chỉ giao hàng mặc định thành công!";
            return RedirectToAction(nameof(Profile));
        }

        // Khách hàng tự cập nhật địa chỉ cho đơn hàng đang chờ xác nhận
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderAddress(int orderId, string shippingAddress)
        {
            if (string.IsNullOrWhiteSpace(shippingAddress) || shippingAddress.Trim().Length < 6)
            {
                TempData["ErrorMessage"] = "Địa chỉ giao hàng mới quá ngắn!";
                return RedirectToAction(nameof(Profile));
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == User.Identity!.Name);
            if (user == null) return NotFound();

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerPhone == user.PhoneNumber);
            if (order == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng thuộc tài khoản của bạn!";
                return RedirectToAction(nameof(Profile));
            }

            if (order.OrderStatus != "ChoXacNhan" && order.OrderStatus != "DangXuLy")
            {
                TempData["ErrorMessage"] = "Đơn hàng đã chuyển giao hoặc hoàn thành, không thể tự đổi địa chỉ!";
                return RedirectToAction(nameof(Profile));
            }

            var km = Helpers.ShippingCalculator.EstimateDistanceFromAddress(shippingAddress);
            var net = order.SubTotalAfterDiscount > 0 ? order.SubTotalAfterDiscount : Math.Max(0, order.TotalAmount - order.DiscountAmount);
            var newShip = Helpers.ShippingCalculator.CalculateOrderShippingFee(order.DeliveryType, km, net);

            order.ShippingAddress = shippingAddress.Trim();
            order.DistanceKm = km;
            order.ShippingFee = newShip;
            order.FinalAmount = net + newShip;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật địa chỉ giao hàng cho đơn [{order.OrderCode}] (Phí ship mới: {(newShip == 0 ? "Miễn phí" : newShip.ToString("N0") + " ₫")})!";
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied(string? reason)
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            ViewBag.Reason = reason;
            return View();
        }

        [HttpGet]
        public IActionResult Deny()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View("AccessDenied");
        }
    }
}
