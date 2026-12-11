using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminDiscountsController : Controller
    {
        private readonly QLDTContext _context;

        public AdminDiscountsController(QLDTContext context)
        {
            _context = context;
        }

        // Nhân viên và Admin đều có thể xem danh sách voucher để tư vấn khách hàng
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var discounts = await _context.Discounts
                .OrderByDescending(d => d.Id)
                .ToListAsync();
            ViewBag.IsAdmin = User.IsInRole("Admin");
            return View(discounts);
        }

        // CHỈ ADMIN MỚI ĐƯỢC TẠO MÃ GIẢM GIÁ
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new Discount
            {
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddMonths(1),
                UsageLimit = 100,
                IsActive = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Discount discount)
        {
            if (string.IsNullOrWhiteSpace(discount.Code))
            {
                ModelState.AddModelError("Code", "Vui lòng nhập mã giảm giá (VD: TECHCARE100)");
            }
            else
            {
                discount.Code = discount.Code.Trim().ToUpper();
                if (await _context.Discounts.AnyAsync(d => d.Code == discount.Code))
                {
                    ModelState.AddModelError("Code", $"Mã giảm giá '{discount.Code}' đã tồn tại!");
                }
            }

            if (ModelState.IsValid)
            {
                await _context.Discounts.AddAsync(discount);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Tạo mã giảm giá '{discount.Code}' thành công!";
                return RedirectToAction(nameof(Index));
            }

            return View(discount);
        }

        // CHỈ ADMIN MỚI ĐƯỢC SỬA MÃ GIẢM GIÁ
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var discount = await _context.Discounts.FindAsync(id);
            if (discount == null)
            {
                return NotFound();
            }
            return View(discount);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Discount discount)
        {
            if (id != discount.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                discount.Code = discount.Code.Trim().ToUpper();
                _context.Update(discount);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Cập nhật mã giảm giá '{discount.Code}' thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(discount);
        }

        // CHỈ ADMIN MỚI ĐƯỢC BẬT/TẮT MÃ GIẢM GIÁ
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var discount = await _context.Discounts.FindAsync(id);
            if (discount != null)
            {
                discount.IsActive = !discount.IsActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã thay đổi trạng thái kích hoạt mã '{discount.Code}'!";
            }
            return RedirectToAction(nameof(Index));
        }

        // CHỈ ADMIN MỚI ĐƯỢC XÓA MÃ GIẢM GIÁ
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var discount = await _context.Discounts.FindAsync(id);
            if (discount != null)
            {
                _context.Discounts.Remove(discount);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã xóa mã voucher '{discount.Code}'!";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
