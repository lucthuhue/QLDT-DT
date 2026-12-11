using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Helpers;
using QLDT_DT.Models;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class PosController : Controller
    {
        private readonly QLDTContext _context;

        public PosController(QLDTContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive)
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            var categories = await _context.Categories
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync();

            var model = new PosViewModel
            {
                Products = products,
                Categories = categories
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder([FromBody] PosCheckoutRequest request)
        {
            if (request == null || request.Items == null || !request.Items.Any())
            {
                return Json(new { success = false, message = "Giỏ hàng rỗng! Vui lòng chọn sản phẩm trước khi thanh toán." });
            }

            // Tìm hoặc tạo khách hàng
            var customerPhone = string.IsNullOrWhiteSpace(request.CustomerPhone) ? "0900000000" : request.CustomerPhone.Trim();
            var customerName = string.IsNullOrWhiteSpace(request.CustomerName) ? "Khách mua lẻ tại quầy" : request.CustomerName.Trim();

            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == customerPhone);
            if (customer == null)
            {
                customer = new Customer
                {
                    FullName = customerName,
                    PhoneNumber = customerPhone,
                    Address = "Mua trực tiếp tại showroom TechCare"
                };
                await _context.Customers.AddAsync(customer);
                await _context.SaveChangesAsync();
            }

            decimal totalAmount = 0;
            var orderDetails = new List<OrderDetail>();

            foreach (var item in request.Items)
            {
                var product = await _context.Products.FindAsync(item.ProductId);
                if (product == null || !product.IsActive)
                {
                    return Json(new { success = false, message = $"Sản phẩm ID {item.ProductId} không tồn tại hoặc đã ngừng bán." });
                }

                if (product.StockQuantity < item.Quantity)
                {
                    return Json(new { success = false, message = $"Sản phẩm '{product.Name}' chỉ còn {product.StockQuantity} trong kho!" });
                }

                decimal itemTotal = product.SalePrice * item.Quantity;
                totalAmount += itemTotal;

                orderDetails.Add(new OrderDetail
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    VariantInfo = product.Color,
                    OriginalUnitPrice = product.OriginalPrice > 0 ? product.OriginalPrice : product.SalePrice,
                    Price = product.SalePrice,
                    DiscountedUnitPrice = product.SalePrice,
                    WarrantyMonths = product.WarrantyMonths,
                    Quantity = item.Quantity,
                    TotalPrice = itemTotal
                });

                product.StockQuantity -= item.Quantity;
            }

            decimal discountAmount = request.DiscountAmount > 0 ? Math.Min(totalAmount, request.DiscountAmount) : 0;
            decimal finalAmount = Math.Max(0, totalAmount - discountAmount);
            var (_, vatAmount) = OrderPricingHelper.CalculateVatBreakdown(finalAmount);

            var orderCode = "POS-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N").Substring(0, 5).ToUpper();
            var warrantyCode = "BH-" + orderCode;
            var staffName = User.Identity?.Name ?? "nhanvien";
            int rewardPoints = Math.Max(2, (int)(finalAmount / 100000m));

            decimal ratio = totalAmount > 0 ? finalAmount / totalAmount : 1m;
            int idx = 1;
            foreach (var od in orderDetails)
            {
                od.DiscountedUnitPrice = Math.Round(od.UnitPrice * ratio, 0);
                od.UnitDiscountAmount = Math.Max(0, od.UnitPrice - od.DiscountedUnitPrice);
                od.TotalPrice = od.DiscountedUnitPrice * od.Quantity;
                od.WarrantyCode = $"{warrantyCode}-{idx:00}";
                idx++;
            }

            var order = new Order
            {
                OrderCode = orderCode,
                CustomerId = customer.Id,
                CustomerName = customerName,
                CustomerPhone = customerPhone,
                ShippingAddress = "Mua trực tiếp tại quầy POS TechCare",
                DeliveryType = "StorePickup",
                DistanceKm = 0,
                ShippingFee = 0,
                Note = "Giao dịch bán tại quầy thu ngân TechCare POS",
                TotalAmount = totalAmount,
                DiscountAmount = discountAmount,
                StaffDiscountAmount = discountAmount,
                SubTotalAfterDiscount = finalAmount,
                VatAmount = vatAmount,
                FinalAmount = finalAmount,
                DiscountCode = discountAmount > 0 ? "GIAM_QUAY_POS" : null,
                PaymentMethod = request.PaymentMethod ?? "Tiền mặt",
                PaymentStatus = "DaThanhToan",
                OrderStatus = "DaHoanThanh",
                IsPosOrder = true,
                IsStockDeducted = true,
                StaffName = staffName,
                VerifiedBy = staffName,
                VerifiedAt = DateTime.UtcNow,
                WarrantyCode = warrantyCode,
                RewardPoints = rewardPoints,
                OrderDate = DateTime.UtcNow
            };

            await _context.Orders.AddAsync(order);
            await _context.SaveChangesAsync();

            foreach (var od in orderDetails)
            {
                od.OrderId = order.Id;
                await _context.OrderDetails.AddAsync(od);
            }

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Tạo đơn hàng POS thành công!",
                orderId = order.Id,
                orderCode = order.OrderCode,
                finalAmount = order.FinalAmount
            });
        }
    }
}
