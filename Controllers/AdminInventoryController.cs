using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminInventoryController : Controller
    {
        private readonly QLDTContext _context;

        public AdminInventoryController(QLDTContext context)
        {
            _context = context;
        }

        // Báo cáo tồn kho toàn hệ thống TechCare
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .OrderBy(p => p.StockQuantity)
                .ToListAsync();

            bool isAdmin = User.IsInRole("Admin");
            ViewBag.IsAdmin = isAdmin;
            ViewBag.LowStockCount = products.Count(p => p.StockQuantity <= 5);
            // GIỚI HẠN NHÂN VIÊN: Nhân viên KHÔNG được xem Tổng giá trị vốn kho
            ViewBag.TotalInventoryValue = isAdmin ? products.Sum(p => (decimal)p.StockQuantity * p.CostPrice) : 0;
            ViewBag.TotalItems = products.Sum(p => p.StockQuantity);

            return View(products);
        }

        // Danh sách phiếu nhập hàng (Stock Receipts)
        [HttpGet]
        public async Task<IActionResult> Receipts()
        {
            var receipts = await _context.StockReceipts
                .Include(r => r.Supplier)
                .Include(r => r.ReceiptDetails)
                .OrderByDescending(r => r.CreatedDate)
                .ToListAsync();

            ViewBag.IsAdmin = User.IsInRole("Admin");
            return View(receipts);
        }

        // CHỈ ADMIN MỚI ĐƯỢC TẠO PHIẾU NHẬP KHO HÀNG MỚI
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateReceipt()
        {
            ViewBag.Suppliers = await _context.Suppliers.ToListAsync();
            ViewBag.Products = await _context.Products.Where(p => p.IsActive).ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateReceipt(int supplierId, string? notes, List<int> productIds, List<int> quantities, List<decimal> unitCosts)
        {
            if (productIds == null || !productIds.Any())
            {
                TempData["ErrorMessage"] = "Vui lòng thêm ít nhất một sản phẩm cần nhập vào phiếu!";
                return RedirectToAction(nameof(CreateReceipt));
            }

            var receiptCode = "PN-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpper();
            decimal totalAmount = 0;
            var details = new List<StockReceiptDetail>();

            for (int i = 0; i < productIds.Count; i++)
            {
                int pid = productIds[i];
                int qty = quantities.Count > i ? quantities[i] : 1;
                decimal cost = unitCosts.Count > i ? unitCosts[i] : 0;

                if (qty <= 0) continue;

                var prod = await _context.Products.FindAsync(pid);
                if (prod == null) continue;

                decimal subTotal = cost * qty;
                totalAmount += subTotal;

                details.Add(new StockReceiptDetail
                {
                    ProductId = pid,
                    Quantity = qty,
                    UnitCost = cost,
                    TotalCost = subTotal
                });

                // Tăng tồn kho và cập nhật giá vốn
                prod.StockQuantity += qty;
                if (cost > 0)
                {
                    prod.CostPrice = cost;
                }
            }

            var receipt = new StockReceipt
            {
                ReceiptCode = receiptCode,
                SupplierId = supplierId,
                CreatedBy = User.Identity?.Name ?? "Admin",
                ReceiptDate = DateTime.UtcNow,
                Notes = notes?.Trim(),
                TotalAmount = totalAmount,
                Status = "DaNhapKho",
                ReceiptDetails = details
            };

            await _context.StockReceipts.AddAsync(receipt);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Tạo phiếu nhập kho [{receiptCode}] thành công! Đã cập nhật số lượng tồn.";
            return RedirectToAction(nameof(Receipts));
        }
    }
}
