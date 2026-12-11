using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Controllers.Api
{
    [ApiController]
    [Route("api/repairs")]
    [Produces("application/json")]
    public class RepairsApiController : ControllerBase
    {
        private readonly QLDTContext _context;

        public RepairsApiController(QLDTContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Lấy bảng giá dịch vụ sửa chữa TechCare.
        /// </summary>
        [HttpGet("services")]
        public async Task<IActionResult> GetServices()
        {
            var services = await _context.RepairServices
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Price)
                .Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.Category,
                    s.Price,
                    s.ApproxPriceRange,
                    s.ExecutionTime,
                    s.WarrantyMonths
                })
                .ToListAsync();

            return Ok(new { success = true, total = services.Count, data = services });
        }

        /// <summary>
        /// Lấy danh sách chi nhánh tiếp nhận sửa chữa.
        /// </summary>
        [HttpGet("branches")]
        public async Task<IActionResult> GetBranches()
        {
            var branches = await _context.RepairBranches
                .AsNoTracking()
                .Where(b => b.IsActive)
                .Select(b => new
                {
                    b.Id,
                    b.Name,
                    b.Address,
                    b.Hotline,
                    b.OpeningHours
                })
                .ToListAsync();

            return Ok(new { success = true, total = branches.Count, data = branches });
        }

        /// <summary>
        /// Tra cứu tiến độ phiếu sửa chữa theo mã phiếu hoặc số điện thoại.
        /// </summary>
        [HttpGet("track")]
        public async Task<IActionResult> Track([FromQuery] string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return BadRequest(new { success = false, message = "Vui lòng nhập mã phiếu hoặc số điện thoại." });

            var term = keyword.Trim();
            var tickets = await _context.RepairRequests
                .AsNoTracking()
                .Include(r => r.Branch)
                .Include(r => r.Service)
                .Where(r => r.RequestCode == term || r.CustomerPhone == term)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new
                {
                    r.TicketCode,
                    r.CustomerName,
                    r.DeviceModel,
                    r.Status,
                    BranchName = r.Branch != null ? r.Branch.Name : null,
                    ServiceName = r.Service != null ? r.Service.Name : null,
                    r.EstimatedCost,
                    r.FinalCost,
                    r.TechnicianNotes,
                    r.CreatedAt,
                    r.ExpectedReturnDate
                })
                .ToListAsync();

            return Ok(new { success = true, total = tickets.Count, data = tickets });
        }

        /// <summary>
        /// Đặt lịch sửa chữa mới qua API.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateRepair([FromBody] RepairCreateApiRequest req)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, errors = ModelState });

            var branchId = req.BranchId > 0
                ? req.BranchId
                : await _context.RepairBranches.Where(b => b.IsActive).Select(b => b.Id).FirstOrDefaultAsync();

            if (branchId == 0)
                return BadRequest(new { success = false, message = "Không tìm thấy chi nhánh tiếp nhận." });

            decimal estimated = 0;
            if (req.ServiceId.HasValue)
            {
                var svc = await _context.RepairServices.FindAsync(req.ServiceId.Value);
                if (svc != null) estimated = svc.Price;
            }

            var ticketCode = $"SC-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(100, 999)}";
            var entity = new RepairRequest
            {
                TicketCode = ticketCode,
                CustomerName = req.CustomerName.Trim(),
                PhoneNumber = req.PhoneNumber.Trim(),
                DeviceModel = req.DeviceModel.Trim(),
                IMEI = req.IMEI?.Trim(),
                IssueDescription = req.IssueDescription.Trim(),
                BranchId = branchId,
                ServiceId = req.ServiceId,
                Status = "TiepNhan",
                EstimatedCost = estimated,
                FinalCost = estimated,
                CreatedAt = DateTime.UtcNow
            };

            _context.RepairRequests.Add(entity);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(Track), new { keyword = ticketCode }, new
            {
                success = true,
                message = "Đặt lịch sửa chữa thành công.",
                data = new { entity.Id, entity.TicketCode, entity.Status, entity.EstimatedCost }
            });
        }
    }
}
