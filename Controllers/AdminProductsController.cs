using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;
using QLDT_DT.Services;

namespace QLDT_DT.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminProductsController : Controller
    {
        private readonly QLDTContext _context;
        private readonly TgddScraperService _tgddScraper;

        public AdminProductsController(QLDTContext context, TgddScraperService tgddScraper)
        {
            _context = context;
            _tgddScraper = tgddScraper;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? categoryId, int? brandId, string? search)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .AsQueryable();

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (brandId.HasValue)
            {
                query = query.Where(p => p.BrandId == brandId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p => p.Name.Contains(term) || p.SKU.Contains(term));
            }

            var products = await query.OrderByDescending(p => p.Id).ToListAsync();

            ViewBag.Categories = await _context.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
            ViewBag.Brands = await _context.Brands.OrderBy(b => b.Name).ToListAsync();
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.SelectedBrandId = brandId;
            ViewBag.SearchTerm = search;
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(products);
        }

        // CHỈ ADMIN MỚI ĐƯỢC THÊM SẢN PHẨM MỚI
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
            ViewBag.Brands = await _context.Brands.OrderBy(b => b.Name).ToListAsync();
            return View(new Product
            {
                WarrantyMonths = 12,
                StockQuantity = 10,
                IsActive = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Product product)
        {
            if (string.IsNullOrWhiteSpace(product.Name))
            {
                ModelState.AddModelError("Name", "Vui lòng nhập tên sản phẩm!");
            }

            if (string.IsNullOrWhiteSpace(product.SKU))
            {
                product.SKU = "TC-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
            }

            if (string.IsNullOrWhiteSpace(product.Slug))
            {
                product.Slug = product.Name?.ToLower().Replace(" ", "-").Replace("/", "-") ?? "sp-" + DateTime.UtcNow.Ticks;
            }

            if (string.IsNullOrWhiteSpace(product.Gallery360Images) && !string.IsNullOrWhiteSpace(product.ImageUrl))
            {
                product.Gallery360Images = System.Text.Json.JsonSerializer.Serialize(new[] { product.ImageUrl });
            }

            if (ModelState.IsValid)
            {
                product.CreatedAt = DateTime.UtcNow;
                await _context.Products.AddAsync(product);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Thêm mới sản phẩm '{product.Name}' thành công!";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Categories = await _context.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
            ViewBag.Brands = await _context.Brands.OrderBy(b => b.Name).ToListAsync();
            return View(product);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            ViewBag.Categories = await _context.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
            ViewBag.Brands = await _context.Brands.OrderBy(b => b.Name).ToListAsync();
            ViewBag.IsAdmin = User.IsInRole("Admin");
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product)
        {
            if (id != product.Id)
            {
                return NotFound();
            }

            // GIỚI HẠN NHÂN VIÊN: Nhân viên không được phép xem hoặc chỉnh sửa Giá Vốn (CostPrice)
            var existing = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);
            if (existing == null) return NotFound();

            if (!User.IsInRole("Admin"))
            {
                product.CostPrice = existing.CostPrice;
            }
            if (string.IsNullOrWhiteSpace(product.Slug))
            {
                product.Slug = existing.Slug;
            }
            if (string.IsNullOrWhiteSpace(product.Gallery360Images) && !string.IsNullOrWhiteSpace(product.ImageUrl))
            {
                product.Gallery360Images = existing.Gallery360Images ?? System.Text.Json.JsonSerializer.Serialize(new[] { product.ImageUrl });
            }

            if (ModelState.IsValid)
            {
                product.UpdatedAt = DateTime.UtcNow;
                _context.Update(product);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Cập nhật sản phẩm '{product.Name}' thành công!";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Categories = await _context.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
            ViewBag.Brands = await _context.Brands.OrderBy(b => b.Name).ToListAsync();
            ViewBag.IsAdmin = User.IsInRole("Admin");
            return View(product);
        }

        // =========================================================================================
        // CHUẨN CRUD TOPIC 6: DELETE (GET: XÁC NHẬN & POST: THỰC THI XÓA VỚI ACTIONNAME)
        // =========================================================================================

        // GET: AdminProducts/Delete/5 (Hiển thị trang xác nhận xóa chuẩn Topic 6)
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: AdminProducts/Delete/5 (Thực thi xóa với [HttpPost, ActionName("Delete")] chuẩn Topic 6)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                var hasOrders = await _context.OrderDetails.AnyAsync(od => od.ProductId == id);
                if (hasOrders)
                {
                    product.IsActive = false;
                    _context.Update(product);
                    TempData["SuccessMessage"] = $"Sản phẩm '{product.Name}' đã phát sinh đơn hàng nên được chuyển sang trạng thái Ngừng kinh doanh.";
                }
                else
                {
                    _context.Products.Remove(product);
                    TempData["SuccessMessage"] = $"Đã xóa sản phẩm '{product.Name}'!";
                }
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // =========================================================================================
        // CÀO DỮ LIỆU SẢN PHẨM & ẢNH XOAY 360° TỪ THEGIOIDIDONG.COM
        // =========================================================================================
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult CrawlTgdd()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CrawlTgdd(string tgddUrl, int maxItems = 4)
        {
            var res = await _tgddScraper.CrawlFromUrlAsync(tgddUrl, maxItems);
            if (res.Success)
            {
                TempData["SuccessMessage"] = res.Message;
            }
            else
            {
                TempData["ErrorMessage"] = res.Message;
            }
            ViewBag.CrawlResult = res;
            ViewBag.TgddUrl = tgddUrl;
            return View();
        }
    }
}
