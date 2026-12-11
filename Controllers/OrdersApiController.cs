using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;

namespace QLDT_DT.Controllers.Api
{
    [ApiController]
    [Route("api/orders")]
    [Produces("application/json")]
    public class OrdersApiController : ControllerBase
    {
        private readonly QLDTContext _context;

        public OrdersApiController(QLDTContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Tra cứu trạng thái đơn hàng theo mã đơn (OrderCode).
        /// </summary>
        [HttpGet("track/{orderCode}")]
        public async Task<IActionResult> TrackOrder(string orderCode)
        {
            if (string.IsNullOrWhiteSpace(orderCode))
                return BadRequest(new { success = false, message = "Mã đơn hàng không hợp lệ." });

            var code = orderCode.Trim();
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderDetails)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(o => o.OrderCode == code);

            if (order == null)
                return NotFound(new { success = false, message = $"Không tìm thấy đơn hàng '{code}'." });

            return Ok(new
            {
                success = true,
                data = new
                {
                    order.OrderCode,
                    order.OrderStatus,
                    order.PaymentStatus,
                    order.PaymentMethod,
                    order.DeliveryType,
                    order.TotalAmount,
                    order.DiscountAmount,
                    order.ShippingFee,
                    order.OrderDate,
                    Items = order.OrderDetails.Select(d => new
                    {
                        d.ProductId,
                        ProductName = d.Product?.Name,
                        d.Quantity,
                        d.UnitPrice,
                        d.WarrantyMonths,
                        d.WarrantyCode
                    })
                }
            });
        }

        /// <summary>
        /// Thống kê tổng quan hệ thống TechCare cho Dashboard / Tích hợp ngoài.
        /// </summary>
        [HttpGet("/api/stats")]
        public async Task<IActionResult> GetSystemStats()
        {
            var totalProducts = await _context.Products.CountAsync(p => p.IsActive);
            var totalCategories = await _context.Categories.CountAsync(c => c.IsActive);
            var totalBrands = await _context.Brands.CountAsync(b => b.IsActive);
            var totalOrders = await _context.Orders.CountAsync();
            var totalRepairs = await _context.RepairRequests.CountAsync();
            var totalRevenue = await _context.Orders
                .Where(o => o.OrderStatus != "DaHuy")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

            return Ok(new
            {
                success = true,
                timestamp = DateTime.UtcNow,
                data = new
                {
                    totalProducts,
                    totalCategories,
                    totalBrands,
                    totalOrders,
                    totalRepairs,
                    totalRevenue
                }
            });
        }
    }
}
