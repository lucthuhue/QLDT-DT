using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;
using QLDT_DT.Services;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Controllers
{
    // =========================================================================================
    // ĐỒ ÁN MÔN HỌC: WEB APP DEV TECH - WEB APPLICATION DEVELOPMENT TECHNOLOGY (.NET 10 MVC)
    // ĐỀ TÀI: HỆ THỐNG QUẢN LÝ BÁN LẺ THIẾT BỊ DI ĐỘNG & TRUNG TÂM SỬA CHỮA BẢO HÀNH TECHCARE
    // SINH VIÊN THỰC HIỆN: NHÓM SINH VIÊN KHOA CÔNG NGHỆ THÔNG TIN
    // =========================================================================================
    public class HomeController : Controller
    {
        private readonly QLDTContext _context;
        private readonly TechCareApiClient _apiClient;

        public HomeController(QLDTContext context, TechCareApiClient apiClient)
        {
            _context = context;
            _apiClient = apiClient;
        }

        // -------------------------------------------------------------------------------------
        // 1. TRANG CHỦ (Home/Index): Hiển thị Banner, Sản phẩm nổi bật, Khuyến mại Sinh viên
        // -------------------------------------------------------------------------------------
        public async Task<IActionResult> Index()
        {
            // Lấy danh mục sản phẩm đang kinh doanh (ưu tiên qua QLDT&DT.Api)
            ViewBag.Categories = await _apiClient.GetCategoriesAsync()
                ?? await _context.Categories
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.DisplayOrder)
                    .ToListAsync();

            // Lấy danh sách thương hiệu uy tín
            ViewBag.Brands = (await _apiClient.GetBrandsAsync())?.Take(8).ToList()
                ?? await _context.Brands
                    .Where(b => b.IsActive)
                    .Take(8)
                    .ToListAsync();

            // Sản phẩm công nghệ nổi bật (Featured)
            var featuredProducts = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive && p.IsFeatured)
                .Take(8)
                .ToListAsync();

            // Sản phẩm mới cập bến (New Arrivals)
            var newProducts = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive && p.IsNew)
                .Take(8)
                .ToListAsync();

            // Lọc riêng điện thoại thông minh phục vụ người dùng xem nhanh (ưu tiên qua QLDT&DT.Api)
            var apiPhones = await _apiClient.GetProductsAsync(category: "dien-thoai-thong-minh", page: 1, pageSize: 8);
            List<Product> phones;
            if (apiPhones != null)
            {
                phones = apiPhones.Value.Items;
            }
            else
            {
                phones = new();
                var phoneCategory = await _context.Categories.FirstOrDefaultAsync(c => c.Slug == "dien-thoai-thong-minh");
                if (phoneCategory != null)
                {
                    phones = await _context.Products
                        .Include(p => p.Brand)
                        .Where(p => p.IsActive && p.CategoryId == phoneCategory.Id)
                        .Take(8)
                        .ToListAsync();
                }
            }

            ViewBag.FeaturedProducts = featuredProducts;
            ViewBag.NewProducts = newProducts;
            ViewBag.Phones = phones;

            // Thông tin showroom tiếp nhận sửa chữa & bảng giá niêm yết cho khách hàng
            ViewBag.Branches = (await _apiClient.GetRepairBranchesAsync())?.Take(4).ToList()
                ?? await _context.RepairBranches.Where(b => b.IsActive).Take(4).ToListAsync();
            ViewBag.RepairServices = (await _apiClient.GetRepairServicesAsync())?.Take(4).ToList()
                ?? await _context.RepairServices.Where(s => s.IsActive).Take(4).ToListAsync();

            return View();
        }

        // -------------------------------------------------------------------------------------
        // 2. DANH MỤC SẢN PHẨM (Home/Products): Bộ lọc đa tiêu chí chuẩn Suno/MISA eShop
        // -------------------------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Products(string? category, string? brand, decimal? minPrice, decimal? maxPrice, string? sort, string? search, int page = 1)
        {
            int pageSize = 12;
            List<Product> products;
            int totalItems;
            int totalPages;

            var apiResult = await _apiClient.GetProductsAsync(search, category, brand, minPrice, maxPrice, sort, page, pageSize);
            if (apiResult != null)
            {
                products = apiResult.Value.Items;
                totalItems = apiResult.Value.TotalItems;
                totalPages = apiResult.Value.TotalPages;
            }
            else
            {
                var query = _context.Products
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Where(p => p.IsActive)
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = search.Trim();
                    query = query.Where(p => p.Name.Contains(term) || p.SKU.Contains(term) || (p.ShortDescription != null && p.ShortDescription.Contains(term)));
                }

                if (!string.IsNullOrWhiteSpace(category))
                {
                    query = query.Where(p => p.Category != null && p.Category.Slug == category);
                }

                if (!string.IsNullOrWhiteSpace(brand))
                {
                    query = query.Where(p => p.Brand != null && p.Brand.Name.ToLower() == brand.ToLower());
                }

                if (minPrice.HasValue)
                {
                    query = query.Where(p => p.SalePrice >= minPrice.Value);
                }

                if (maxPrice.HasValue)
                {
                    query = query.Where(p => p.SalePrice <= maxPrice.Value);
                }

                query = sort switch
                {
                    "price-asc" => query.OrderBy(p => p.SalePrice),
                    "price-desc" => query.OrderByDescending(p => p.SalePrice),
                    "name-asc" => query.OrderBy(p => p.Name),
                    "newest" => query.OrderByDescending(p => p.CreatedAt),
                    _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.Id)
                };

                totalItems = await query.CountAsync();
                products = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
                totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            }

            ViewBag.Categories = await _apiClient.GetCategoriesAsync()
                ?? await _context.Categories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToListAsync();
            ViewBag.Brands = await _apiClient.GetBrandsAsync()
                ?? await _context.Brands.Where(b => b.IsActive).ToListAsync();
            ViewBag.CurrentCategory = category;
            ViewBag.CurrentBrand = brand;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.Sort = sort;
            ViewBag.Search = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(products);
        }

        // -------------------------------------------------------------------------------------
        // 3. CHI TIẾT SẢN PHẨM (Home/Detail): Thông số phần cứng & gợi ý phụ kiện/dịch vụ
        // -------------------------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (product == null)
            {
                return NotFound();
            }

            var relatedProducts = await _context.Products
                .Where(p => p.CategoryId == product.CategoryId && p.Id != product.Id && p.IsActive)
                .Take(4)
                .ToListAsync();

            // Lấy danh sách phụ kiện mua kèm giảm giá (Combo)
            var bundleProducts = new List<Product>();
            if (!string.IsNullOrWhiteSpace(product.BundleProductIds))
            {
                var ids = product.BundleProductIds
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => int.TryParse(s.Trim(), out var pid) ? pid : 0)
                    .Where(pid => pid > 0)
                    .ToList();
                if (ids.Any())
                {
                    bundleProducts = await _context.Products
                        .Where(p => ids.Contains(p.Id) && p.IsActive && p.Id != product.Id)
                        .ToListAsync();
                }
            }
            if (!bundleProducts.Any())
            {
                bundleProducts = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.IsActive && p.Id != product.Id && p.Category != null &&
                                (p.Category.Slug == "phu-kien-cao-cap" || p.Category.Slug == "am-thanh-tai-nghe"))
                    .OrderBy(p => p.SalePrice)
                    .Take(3)
                    .ToListAsync();
            }

            ViewBag.RelatedProducts = relatedProducts;
            ViewBag.BundleProducts = bundleProducts;
            ViewBag.RepairServices = await _context.RepairServices.Where(s => s.IsActive).Take(3).ToListAsync();

            return View(product);
        }

        // -------------------------------------------------------------------------------------
        // 4. THÔNG TIN BÁO CÁO ĐỒ ÁN SINH VIÊN (Home/AboutProject): Dành cho Giảng viên chấm điểm
        // -------------------------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> AboutProject()
        {
            ViewBag.TotalProducts = await _context.Products.CountAsync();
            ViewBag.TotalOrders = await _context.Orders.CountAsync();
            ViewBag.TotalRepairs = await _context.RepairRequests.CountAsync();
            ViewBag.TotalUsers = await _context.Users.CountAsync();
            ViewBag.TotalBranches = await _context.RepairBranches.CountAsync();
            ViewBag.TotalServices = await _context.RepairServices.CountAsync();

            return View();
        }

        // =========================================================================================
        // MINH HỌA CÁC ACTION RESULT & PARAMETER BINDING ĐẶC TRƯNG THEO GIÁO TRÌNH (TOPIC 4 & 5)
        // =========================================================================================

        /// <summary>
        /// Minh họa Action Result File() - Topic 4 & Topic 5
        /// Cho phép sinh viên và giảng viên tải trực tiếp tài liệu báo cáo đề án về máy
        /// </summary>
        [HttpGet]
        public IActionResult DownloadProjectGuide()
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "README.md");
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("Tài liệu hướng dẫn báo cáo không tìm thấy trên máy chủ!");
            }
            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            return File(fileBytes, "text/markdown", "BAO_CAO_DO_AN_TECHCARE.md");
        }

        /// <summary>
        /// Minh họa Action Result Content() & Parameter [FromHeader] - Topic 4 & Topic 5
        /// </summary>
        [HttpGet]
        public IActionResult ServerInfo([FromHeader(Name = "User-Agent")] string? userAgent)
        {
            return Content($"TechCare System (ASP.NET Core .NET 10 MVC) - Client User-Agent: {userAgent ?? "Standard Browser"}", "text/plain");
        }

        /// <summary>
        /// Minh họa Route Attribute [Route("...")] & Route Parameter - Topic 4 & Topic 5
        /// URL thân thiện: /products/view/1
        /// </summary>
        [HttpGet]
        [Route("products/view/{id:int}")]
        public async Task<IActionResult> ViewProduct(int id)
        {
            return await Detail(id);
        }

        // -------------------------------------------------------------------------------------
        // 5. TỰ CHECK MÃ BẢO HÀNH ĐIỆN TỬ (Home/WarrantyCheck | /bao-hanh)
        // -------------------------------------------------------------------------------------
        [HttpGet]
        [Route("Home/WarrantyCheck")]
        [Route("bao-hanh")]
        public async Task<IActionResult> WarrantyCheck(string? query)
        {
            var results = new List<WarrantyLookupItemViewModel>();
            var term = query?.Trim();

            if (!string.IsNullOrWhiteSpace(term))
            {
                var upper = term.ToUpperInvariant();
                var orders = await _context.Orders
                    .Include(o => o.OrderDetails)
                        .ThenInclude(od => od.Product)
                    .Where(o =>
                        (o.WarrantyCode != null && o.WarrantyCode.ToUpper() == upper) ||
                        o.OrderCode.ToUpper() == upper ||
                        o.CustomerPhone == term ||
                        o.OrderDetails.Any(od => od.WarrantyCode != null && od.WarrantyCode.ToUpper() == upper))
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

                foreach (var o in orders)
                {
                    foreach (var d in o.OrderDetails)
                    {
                        if (!string.IsNullOrEmpty(d.WarrantyCode) &&
                            upper.StartsWith("BH-") &&
                            o.WarrantyCode?.ToUpper() != upper &&
                            d.WarrantyCode.ToUpper() != upper)
                        {
                            continue;
                        }

                        var months = d.WarrantyMonths > 0 ? d.WarrantyMonths : (d.Product?.WarrantyMonths ?? 12);
                        var startDate = o.VerifiedAt ?? o.OrderDate;
                        var expiryDate = startDate.AddMonths(months);
                        var remaining = (int)Math.Ceiling((expiryDate - DateTime.UtcNow).TotalDays);
                        bool isVerified = o.VerifiedAt.HasValue || o.IsPosOrder || o.PaymentStatus == "DaThanhToan";
                        bool isValid = isVerified && remaining > 0 && o.OrderStatus != "DaHuy";

                        results.Add(new WarrantyLookupItemViewModel
                        {
                            OrderCode = o.OrderCode,
                            WarrantyCode = d.WarrantyCode ?? o.WarrantyCode ?? ("BH-" + o.OrderCode),
                            CustomerName = o.CustomerName,
                            CustomerPhone = o.CustomerPhone,
                            ProductName = d.ProductName,
                            ProductImage = d.Product?.ImageUrl ?? "/images/products/placeholder-phone.svg",
                            Quantity = d.Quantity,
                            PurchaseDate = startDate,
                            VerifiedAt = o.VerifiedAt,
                            WarrantyMonths = months,
                            ExpiryDate = expiryDate,
                            RemainingDays = Math.Max(0, remaining),
                            IsValid = isValid,
                            IsVerified = isVerified,
                            StatusLabel = o.OrderStatus == "DaHuy"
                                ? "Đơn đã hủy (Không hiệu lực)"
                                : !isVerified
                                    ? "Chờ nhân viên xác thực đơn hàng"
                                    : (remaining > 0 ? $"Còn bảo hành ({remaining} ngày)" : "Đã hết hạn bảo hành")
                        });
                    }
                }
            }

            ViewBag.Query = query;
            return View(results);
        }

        public IActionResult ApiDocs()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
