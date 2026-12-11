using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminUsersController : Controller
    {
        private readonly QLDTContext _context;

        public AdminUsersController(QLDTContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users.OrderBy(u => u.Id).ToListAsync();
            return View(users);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateUserViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            if (await _context.Users.AnyAsync(u => u.Username.ToLower() == model.Username.Trim().ToLower()))
            {
                ModelState.AddModelError("Username", "Tên đăng nhập này đã tồn tại trong hệ thống TechCare!");
            }

            if (ModelState.IsValid)
            {
                var user = new User
                {
                    Username = model.Username.Trim(),
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                    FullName = model.FullName.Trim(),
                    Email = model.Email?.Trim(),
                    PhoneNumber = model.PhoneNumber?.Trim(),
                    Role = model.Role,
                    Department = model.Department ?? (model.Role == "Admin" ? "Ban Giám Đốc" : (model.Role == "Staff" ? "Bán hàng & POS" : "Khách hàng")),
                    IsActive = true
                };

                await _context.Users.AddAsync(user);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Tạo tài khoản [{user.Username}] thành công!";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                if (user.Username.ToLower() == "admin")
                {
                    TempData["ErrorMessage"] = "Không thể vô hiệu hóa tài khoản Quản trị viên tối cao!";
                    return RedirectToAction(nameof(Index));
                }

                user.IsActive = !user.IsActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã thay đổi trạng thái tài khoản [{user.Username}]!";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, string newPassword)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null && !string.IsNullOrWhiteSpace(newPassword))
            {
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword.Trim());
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã đặt lại mật khẩu cho tài khoản [{user.Username}]!";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
