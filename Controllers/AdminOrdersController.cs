using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Helpers;
using QLDT_DT.Models;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminOrdersController : Controller
    {
        private readonly QLDTContext _context;

        public AdminOrdersController(QLDTContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? status, string? search)
        {
            var query = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderDetails)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(o => o.OrderStatus == status);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(o => o.OrderCode.Contains(term) || o.CustomerName.Contains(term) || o.CustomerPhone.Contains(term));
            }

            var orders = await query.OrderByDescending(o => o.OrderDate).ToListAsync();
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentSearch = search;
            return View(orders);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        private async Task<(bool Ok, string? ErrorMessage)> TryDeductOrderStockAsync(Order order)
        {
            var products = new Dictionary<int, Product>();
            foreach (var detail in order.OrderDetails)
            {
                var prod = await _context.Products.FindAsync(detail.ProductId);
                if (prod == null || prod.StockQuantity < detail.Quantity)
                {
                    return (false, $"Không đủ tồn kho cho sản phẩm '{detail.ProductName}' (Còn: {prod?.StockQuantity ?? 0}, Cần: {detail.Quantity})!");
                }
                products[detail.ProductId] = prod;
            }

            foreach (var detail in order.OrderDetails)
            {
                products[detail.ProductId].StockQuantity -= detail.Quantity;
            }

            order.IsStockDeducted = true;
            return (true, null);
        }

        // Nhân viên xác thực đơn hàng (khi khách đã thanh toán -> xác nhận là trừ vào kho!)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyAndConfirm(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            if (order.OrderStatus == "DaHuy")
            {
                TempData["ErrorMessage"] = "Đơn hàng đã bị hủy, không thể xác thực xuất kho!";
                return RedirectToAction(nameof(Details), new { id = order.Id });
            }

            if (!order.IsStockDeducted)
            {
                var (ok, err) = await TryDeductOrderStockAsync(order);
                if (!ok)
                {
                    TempData["ErrorMessage"] = err;
                    return RedirectToAction(nameof(Details), new { id = order.Id });
                }
            }

            order.PaymentStatus = "DaThanhToan";
            if (order.OrderStatus == "ChoXacNhan")
            {
                order.OrderStatus = "DangXuLy";
            }
            order.VerifiedBy = User.Identity?.Name ?? "nhanvien";
            order.VerifiedAt = DateTime.UtcNow;
            if (string.IsNullOrWhiteSpace(order.WarrantyCode))
            {
                order.WarrantyCode = "BH-" + order.OrderCode;
            }

            if (order.Customer != null)
            {
                order.Customer.TotalSpent += order.FinalAmount;
                if (order.RewardPoints <= 0)
                {
                    order.RewardPoints = Math.Max(2, (int)(order.FinalAmount / 100000m));
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Nhân viên [{order.VerifiedBy}] đã xác thực đơn [{order.OrderCode}], xác nhận thanh toán và TRỪ TỒN KHO thành công!";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string orderStatus, string paymentStatus)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();

            // Nếu chuyển sang đã thanh toán & đang xử lý/giao/hoàn thành mà chưa trừ kho -> trừ kho ngay
            if (paymentStatus == "DaThanhToan" &&
                (orderStatus == "DangXuLy" || orderStatus == "DangGiao" || orderStatus == "DaHoanThanh") &&
                !order.IsStockDeducted)
            {
                var (ok, err) = await TryDeductOrderStockAsync(order);
                if (!ok)
                {
                    TempData["ErrorMessage"] = err;
                    return RedirectToAction(nameof(Details), new { id = order.Id });
                }
                order.VerifiedBy ??= User.Identity?.Name ?? "nhanvien";
                order.VerifiedAt ??= DateTime.UtcNow;
            }
            // Nếu hủy đơn mà trước đó đã trừ kho -> hoàn lại tồn kho
            else if (orderStatus == "DaHuy" && order.IsStockDeducted)
            {
                foreach (var detail in order.OrderDetails)
                {
                    var prod = await _context.Products.FindAsync(detail.ProductId);
                    if (prod != null) prod.StockQuantity += detail.Quantity;
                }
                order.IsStockDeducted = false;
            }

            order.OrderStatus = orderStatus;
            order.PaymentStatus = paymentStatus;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã cập nhật trạng thái đơn hàng [{order.OrderCode}] thành công!";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        // Cập nhật địa chỉ giao hàng & tính lại phí ship
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAddress(int id, string shippingAddress, string deliveryType, decimal distanceKm)
        {
            var order = await _context.Orders.Include(o => o.Customer).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();

            if (string.IsNullOrWhiteSpace(shippingAddress))
            {
                TempData["ErrorMessage"] = "Địa chỉ giao hàng không được để trống!";
                return RedirectToAction(nameof(Details), new { id = order.Id });
            }

            var cleanType = string.IsNullOrWhiteSpace(deliveryType) ? "HomeDelivery" : deliveryType;
            var km = cleanType == "StorePickup" ? 0m : (distanceKm > 0 ? distanceKm : ShippingCalculator.EstimateDistanceFromAddress(shippingAddress));
            var netAfterDiscount = order.SubTotalAfterDiscount > 0 ? order.SubTotalAfterDiscount : Math.Max(0, order.TotalAmount - order.DiscountAmount);
            var newShipFee = ShippingCalculator.CalculateOrderShippingFee(cleanType, km, netAfterDiscount);

            order.ShippingAddress = shippingAddress.Trim();
            order.DeliveryType = cleanType;
            order.DistanceKm = km;
            order.ShippingFee = newShipFee;
            order.SubTotalAfterDiscount = netAfterDiscount;
            order.VatAmount = OrderPricingHelper.CalculateVatBreakdown(netAfterDiscount).Vat;
            order.FinalAmount = netAfterDiscount + newShipFee;

            if (order.Customer != null && cleanType != "StorePickup")
            {
                order.Customer.Address = order.ShippingAddress;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật địa chỉ giao hàng & phí vận chuyển ({newShipFee:N0} ₫) cho đơn [{order.OrderCode}]!";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        // Nhân viên áp dụng giảm giá bổ sung cho đơn hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyStaffDiscount(int id, decimal staffDiscountAmount)
        {
            var order = await _context.Orders.Include(o => o.OrderDetails).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();

            if (staffDiscountAmount < 0) staffDiscountAmount = 0;

            decimal nonStaffDiscount = Math.Max(0, order.DiscountAmount - order.StaffDiscountAmount);
            decimal newTotalDiscount = Math.Min(order.TotalAmount, nonStaffDiscount + staffDiscountAmount);
            decimal actualStaffDiscount = newTotalDiscount - nonStaffDiscount;
            decimal netAfterDiscount = Math.Max(0, order.TotalAmount - newTotalDiscount);
            decimal vat = OrderPricingHelper.CalculateVatBreakdown(netAfterDiscount).Vat;

            order.StaffDiscountAmount = actualStaffDiscount;
            order.DiscountAmount = newTotalDiscount;
            order.SubTotalAfterDiscount = netAfterDiscount;
            order.VatAmount = vat;
            order.FinalAmount = netAfterDiscount + order.ShippingFee;
            order.StaffName = User.Identity?.Name;

            decimal ratio = order.TotalAmount > 0 ? netAfterDiscount / order.TotalAmount : 1m;
            foreach (var d in order.OrderDetails)
            {
                d.DiscountedUnitPrice = Math.Round(d.UnitPrice * ratio, 0);
                d.UnitDiscountAmount = Math.Max(0, d.UnitPrice - d.DiscountedUnitPrice);
                d.TotalPrice = d.DiscountedUnitPrice * d.Quantity;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật giảm giá nhân viên ({actualStaffDiscount:N0} ₫) & tính lại VAT trên đơn [{order.OrderCode}]!";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        [HttpGet]
        public async Task<IActionResult> PrintInvoice(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
    }
}
