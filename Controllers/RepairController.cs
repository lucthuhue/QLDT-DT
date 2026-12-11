using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Helpers;
using QLDT_DT.Models;
using QLDT_DT.Services;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Controllers
{
    public class RepairController : Controller
    {
        private readonly QLDTContext _context;
        private readonly TechCareApiClient _apiClient;

        public RepairController(QLDTContext context, TechCareApiClient apiClient)
        {
            _context = context;
            _apiClient = apiClient;
        }

        // Trang dịch vụ sửa chữa chính hãng & danh sách chi nhánh TechCare
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var services = await _apiClient.GetRepairServicesAsync()
                ?? await _context.RepairServices
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Price)
                    .ToListAsync();

            var branches = await _apiClient.GetRepairBranchesAsync()
                ?? await _context.RepairBranches
                    .Where(b => b.IsActive)
                    .ToListAsync();

            ViewBag.Services = services;
            ViewBag.Branches = branches;

            var model = new RepairBookingViewModel();
            return View(model);
        }

        // Đặt lịch hẹn sửa chữa trực tuyến
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRequest(RepairBookingViewModel model)
        {
            if (model.ServiceDeliveryType == "HomePickup" && string.IsNullOrWhiteSpace(model.PickupAddress))
            {
                ModelState.AddModelError("PickupAddress", "Vui lòng nhập địa chỉ nhà để nhân viên TechCare đến lấy máy!");
            }

            if (!ModelState.IsValid)
            {
                var services = await _context.RepairServices.Where(s => s.IsActive).OrderBy(s => s.Price).ToListAsync();
                var branches = await _context.RepairBranches.Where(b => b.IsActive).ToListAsync();
                ViewBag.Services = services;
                ViewBag.Branches = branches;
                TempData["ErrorMessage"] = "Vui lòng điền đầy đủ các thông tin cần thiết!";
                return View("Index", model);
            }

            var ticketCode = "SC-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpper();

            decimal estimatedCost = 0;
            if (model.ServiceId.HasValue)
            {
                var svc = await _context.RepairServices.FindAsync(model.ServiceId.Value);
                if (svc != null) estimatedCost = svc.Price;
            }

            decimal distanceKm = model.ServiceDeliveryType == "HomePickup"
                ? (model.DistanceKm > 0 ? model.DistanceKm : ShippingCalculator.EstimateDistanceFromAddress(model.PickupAddress))
                : 0m;
            decimal pickupFee = ShippingCalculator.CalculateRepairPickupFee(model.ServiceDeliveryType, distanceKm);

            var repairRequest = new RepairRequest
            {
                RequestCode = ticketCode,
                CustomerName = model.CustomerName.Trim(),
                CustomerPhone = model.PhoneNumber.Trim(),
                CustomerEmail = model.CustomerEmail?.Trim(),
                DeviceModel = model.DeviceModel.Trim(),
                IMEI = model.IMEI?.Trim(),
                IssueDescription = model.IssueDescription.Trim(),
                BranchId = model.BranchId,
                ServiceId = model.ServiceId,
                ServiceDeliveryType = model.ServiceDeliveryType,
                PickupAddress = model.ServiceDeliveryType == "HomePickup" ? model.PickupAddress?.Trim() : null,
                DistanceKm = distanceKm,
                PickupFee = pickupFee,
                AssignedStaffName = model.ServiceDeliveryType == "HomePickup" ? "Lê Văn Đức (Kỹ thuật viên đến nhà nhận)" : null,
                Status = "TiepNhan",
                EstimatedCost = estimatedCost,
                FinalCost = estimatedCost + pickupFee,
                CreatedAt = DateTime.UtcNow,
                ExpectedReturnDate = DateTime.UtcNow.AddDays(1)
            };

            await _context.RepairRequests.AddAsync(repairRequest);
            await _context.SaveChangesAsync();

            var pickupNote = model.ServiceDeliveryType == "HomePickup"
                ? $" Nhân viên sẽ đến nhà nhận máy ({distanceKm:0.#} km, phí: {(pickupFee == 0 ? "Miễn phí" : pickupFee.ToString("N0") + " ₫")})."
                : "";
            TempData["SuccessMessage"] = $"Đặt lịch sửa chữa thành công! Mã phiếu của bạn là: {ticketCode}.{pickupNote}";
            return RedirectToAction(nameof(Tracking), new { code = ticketCode });
        }

        // Tra cứu tiến độ sửa chữa trực tuyến theo mã phiếu hoặc SĐT
        [HttpGet]
        public async Task<IActionResult> Tracking(string? code, string? phone)
        {
            RepairRequest? repair = null;
            List<RepairRequest> repairs = new();

            if (!string.IsNullOrWhiteSpace(code))
            {
                var term = code.Trim().ToUpper();
                var apiTickets = await _apiClient.TrackRepairsAsync(term);
                repair = apiTickets != null
                    ? apiTickets.FirstOrDefault()
                    : await _context.RepairRequests
                        .Include(r => r.Branch)
                        .Include(r => r.Service)
                        .FirstOrDefaultAsync(r => r.RequestCode == term);
            }
            else if (!string.IsNullOrWhiteSpace(phone))
            {
                var cleanPhone = phone.Trim();
                repairs = await _apiClient.TrackRepairsAsync(cleanPhone)
                    ?? await _context.RepairRequests
                        .Include(r => r.Branch)
                        .Include(r => r.Service)
                        .Where(r => r.CustomerPhone == cleanPhone)
                        .OrderByDescending(r => r.CreatedAt)
                        .ToListAsync();
            }

            ViewBag.SearchCode = code;
            ViewBag.SearchPhone = phone;
            ViewBag.RepairsList = repairs;

            return View(repair);
        }
    }
}
