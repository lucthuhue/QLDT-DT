using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminController : Controller
    {
        private readonly QLDTContext _context;

        public AdminController(QLDTContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            bool isAdmin = User.IsInRole("Admin");

            var totalOrders = await _context.Orders.CountAsync();
            var totalProducts = await _context.Products.CountAsync();
            var totalCustomers = await _context.Customers.CountAsync();
            var totalRepairs = await _context.RepairRequests.CountAsync();

            // GIỚI HẠN NHÂN VIÊN: Nhân viên KHÔNG được xem Doanh thu tài chính của công ty (Bí mật kinh doanh)
            decimal totalRevenue = 0;
            if (isAdmin)
            {
                totalRevenue = await _context.Orders
                    .Where(o => o.PaymentStatus == "DaThanhToan" || o.OrderStatus == "DaHoanThanh")
                    .SumAsync(o => (decimal?)o.FinalAmount) ?? 0;
            }

            var pendingOrders = await _context.Orders
                .Where(o => o.OrderStatus == "ChoXacNhan" || o.OrderStatus == "DangXuLy")
                .CountAsync();

            var activeRepairs = await _context.RepairRequests
                .Where(r => r.Status != "DaTraKhach" && r.Status != "Huy")
                .CountAsync();

            var lowStockProducts = await _context.Products
                .Include(p => p.Category)
                .Where(p => p.StockQuantity <= 5 && p.IsActive)
                .OrderBy(p => p.StockQuantity)
                .Take(5)
                .ToListAsync();

            var recentOrders = await _context.Orders
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            var recentRepairs = await _context.RepairRequests
                .Include(r => r.Branch)
                .Include(r => r.Service)
                .OrderByDescending(r => r.CreatedAt)
                .Take(5)
                .ToListAsync();

            var model = new DashboardViewModel
            {
                TotalOrders = totalOrders,
                TotalProducts = totalProducts,
                TotalCustomers = totalCustomers,
                TotalRepairs = totalRepairs,
                TotalRevenue = totalRevenue,
                PendingOrders = pendingOrders,
                ActiveRepairs = activeRepairs,
                LowStockProducts = lowStockProducts,
                RecentOrders = recentOrders,
                RecentRepairs = recentRepairs
            };

            ViewBag.IsAdmin = isAdmin;
            return View(model);
        }
    }
}
