using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminRepairsController : Controller
    {
        private readonly QLDTContext _context;

        public AdminRepairsController(QLDTContext context)
        {
            _context = context;
        }

        // Danh sách phiếu yêu cầu sửa chữa (Cả Admin và Kỹ thuật viên/Nhân viên đều xem được để tiếp nhận)
        [HttpGet]
        public async Task<IActionResult> Index(string? status, string? search)
        {
            var query = _context.RepairRequests
                .Include(r => r.Branch)
                .Include(r => r.Service)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(r => r.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(r => r.CustomerName.Contains(term) 
                                      || r.CustomerPhone.Contains(term) 
                                      || r.DeviceModel.Contains(term)
                                      || r.RequestCode.Contains(term));
            }

            var list = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();

            ViewBag.CurrentStatus = status;
            ViewBag.SearchTerm = search;
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var repair = await _context.RepairRequests
                .Include(r => r.Branch)
                .Include(r => r.Service)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (repair == null)
            {
                return NotFound();
            }

            ViewBag.IsAdmin = User.IsInRole("Admin");
            return View(repair);
        }

        // Cập nhật tiến độ kỹ thuật và trạng thái phiếu sửa chữa (Nhân viên kỹ thuật thao tác được)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? technicianNotes, decimal? finalCost, string? assignedStaffName)
        {
            var repair = await _context.RepairRequests.FindAsync(id);
            if (repair == null)
            {
                return NotFound();
            }

            repair.Status = status;
            if (!string.IsNullOrWhiteSpace(technicianNotes))
            {
                repair.TechnicianNotes = technicianNotes.Trim();
            }
            if (!string.IsNullOrWhiteSpace(assignedStaffName))
            {
                repair.AssignedStaffName = assignedStaffName.Trim();
            }

            if (status == "DaTraKhach" || status == "DaSuaXong")
            {
                repair.CompletedAt = DateTime.UtcNow;
            }

            if (finalCost.HasValue && finalCost.Value > 0)
            {
                repair.FinalCost = finalCost.Value;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật tiến độ phiếu [{repair.RequestCode}] sang trạng thái: {status}!";
            return RedirectToAction(nameof(Details), new { id = repair.Id });
        }

        // CHỈ ADMIN MỚI ĐƯỢC QUẢN LÝ CHI NHÁNH SHOWROOM
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Branches()
        {
            var branches = await _context.RepairBranches.ToListAsync();
            return View(branches);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateBranch(RepairBranch branch)
        {
            if (ModelState.IsValid)
            {
                branch.IsActive = true;
                await _context.RepairBranches.AddAsync(branch);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Thêm chi nhánh '{branch.Name}' thành công!";
            }
            return RedirectToAction(nameof(Branches));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleBranch(int id)
        {
            var branch = await _context.RepairBranches.FindAsync(id);
            if (branch != null)
            {
                branch.IsActive = !branch.IsActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã thay đổi trạng thái chi nhánh '{branch.Name}'!";
            }
            return RedirectToAction(nameof(Branches));
        }

        // CHỈ ADMIN MỚI ĐƯỢC QUẢN LÝ BẢNG GIÁ DỊCH VỤ SỬA CHỮA
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Services()
        {
            var services = await _context.RepairServices.ToListAsync();
            return View(services);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateService(RepairService service)
        {
            if (ModelState.IsValid)
            {
                service.IsActive = true;
                await _context.RepairServices.AddAsync(service);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã thêm dịch vụ sửa chữa '{service.Name}'!";
            }
            return RedirectToAction(nameof(Services));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleService(int id)
        {
            var svc = await _context.RepairServices.FindAsync(id);
            if (svc != null)
            {
                svc.IsActive = !svc.IsActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã thay đổi trạng thái dịch vụ '{svc.Name}'!";
            }
            return RedirectToAction(nameof(Services));
        }
    }
}
