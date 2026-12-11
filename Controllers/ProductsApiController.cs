using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Controllers.Api
{
    [ApiController]
    [Route("api/products")]
    [Produces("application/json")]
    public class ProductsApiController : ControllerBase
    {
        private readonly QLDTContext _context;

        public ProductsApiController(QLDTContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Lấy danh sách sản phẩm có lọc theo danh mục, thương hiệu, từ khóa, giá và phân trang.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetProducts(
            [FromQuery] string? search,
            [FromQuery] string? category,
            [FromQuery] string? brand,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] string? sort,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var query = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p => p.Name.Contains(term) || p.SKU.Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p => p.Category != null && p.Category.Slug == category);
            }

            if (!string.IsNullOrWhiteSpace(brand))
            {
                var b = brand.Trim().ToLower();
                query = query.Where(p => p.Brand != null && p.Brand.Name.ToLower() == b);
            }

            if (minPrice.HasValue) query = query.Where(p => p.SalePrice >= minPrice.Value);
            if (maxPrice.HasValue) query = query.Where(p => p.SalePrice <= maxPrice.Value);

            query = sort switch
            {
                "price-asc" => query.OrderBy(p => p.SalePrice),
                "price-desc" => query.OrderByDescending(p => p.SalePrice),
                "name-asc" => query.OrderBy(p => p.Name),
                "newest" => query.OrderByDescending(p => p.CreatedAt),
                _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.Id)
            };

            var totalItems = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => MapToDto(p))
                .ToListAsync();

            return Ok(new
            {
                success = true,
                totalItems,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                data = items
            });
        }

        /// <summary>
        /// Lấy chi tiết 1 sản phẩm theo Id.
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (product == null)
                return NotFound(new { success = false, message = $"Không tìm thấy sản phẩm có Id = {id}." });

            return Ok(new { success = true, data = MapToDto(product) });
        }

        /// <summary>
        /// Thêm sản phẩm mới qua API.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProductUpsertApiRequest req)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, errors = ModelState });

            if (await _context.Products.AnyAsync(p => p.SKU == req.SKU))
                return Conflict(new { success = false, message = $"Mã SKU '{req.SKU}' đã tồn tại." });

            var slug = GenerateSlug(req.Name) + "-" + Guid.NewGuid().ToString("N")[..4];
            var product = new Product
            {
                Name = req.Name.Trim(),
                Slug = slug,
                SKU = req.SKU.Trim().ToUpperInvariant(),
                CategoryId = req.CategoryId,
                BrandId = req.BrandId,
                OriginalPrice = req.OriginalPrice > 0 ? req.OriginalPrice : req.SalePrice,
                SalePrice = req.SalePrice,
                CostPrice = Math.Round(req.SalePrice * 0.85m, 0),
                StockQuantity = req.StockQuantity,
                WarrantyMonths = req.WarrantyMonths,
                ImageUrl = string.IsNullOrWhiteSpace(req.ImageUrl) ? "/images/products/placeholder-phone.svg" : req.ImageUrl.Trim(),
                ShortDescription = req.ShortDescription,
                Screen = req.Screen,
                CPU = req.CPU,
                RAM = req.RAM,
                Storage = req.Storage,
                Camera = req.Camera,
                Battery = req.Battery,
                Color = req.Color,
                IsFeatured = req.IsFeatured,
                IsNew = req.IsNew,
                IsActive = true
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = product.Id }, new
            {
                success = true,
                message = "Tạo sản phẩm thành công.",
                data = new { product.Id, product.Name, product.SKU, product.Slug, product.SalePrice }
            });
        }

        /// <summary>
        /// Cập nhật thông tin sản phẩm theo Id.
        /// </summary>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ProductUpsertApiRequest req)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, errors = ModelState });

            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
            if (product == null)
                return NotFound(new { success = false, message = $"Không tìm thấy sản phẩm Id = {id}." });

            product.Name = req.Name.Trim();
            product.SKU = req.SKU.Trim().ToUpperInvariant();
            product.CategoryId = req.CategoryId;
            product.BrandId = req.BrandId;
            product.OriginalPrice = req.OriginalPrice > 0 ? req.OriginalPrice : req.SalePrice;
            product.SalePrice = req.SalePrice;
            product.StockQuantity = req.StockQuantity;
            product.WarrantyMonths = req.WarrantyMonths;
            if (!string.IsNullOrWhiteSpace(req.ImageUrl)) product.ImageUrl = req.ImageUrl.Trim();
            product.ShortDescription = req.ShortDescription;
            product.Screen = req.Screen;
            product.CPU = req.CPU;
            product.RAM = req.RAM;
            product.Storage = req.Storage;
            product.Camera = req.Camera;
            product.Battery = req.Battery;
            product.Color = req.Color;
            product.IsFeatured = req.IsFeatured;
            product.IsNew = req.IsNew;

            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Cập nhật sản phẩm thành công." });
        }

        /// <summary>
        /// Ngừng kinh doanh (soft delete) sản phẩm theo Id.
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
            if (product == null)
                return NotFound(new { success = false, message = $"Không tìm thấy sản phẩm Id = {id}." });

            product.IsActive = false;
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = $"Đã ẩn sản phẩm '{product.Name}' (Id = {id})." });
        }

        private static ProductApiDto MapToDto(Product p) => new()
        {
            Id = p.Id,
            Name = p.Name,
            Slug = p.Slug,
            SKU = p.SKU,
            Category = p.Category?.Name,
            Brand = p.Brand?.Name,
            OriginalPrice = p.OriginalPrice,
            SalePrice = p.SalePrice,
            DiscountPercent = p.OriginalPrice > p.SalePrice && p.OriginalPrice > 0
                ? (int)Math.Round((1 - (p.SalePrice / p.OriginalPrice)) * 100)
                : 0,
            StockQuantity = p.StockQuantity,
            WarrantyMonths = p.WarrantyMonths,
            ImageUrl = p.ImageUrl,
            ShortDescription = p.ShortDescription,
            Screen = p.Screen,
            CPU = p.CPU,
            RAM = p.RAM,
            Storage = p.Storage,
            Camera = p.Camera,
            Battery = p.Battery,
            Color = p.Color,
            IsFeatured = p.IsFeatured,
            IsNew = p.IsNew
        };

        private static string GenerateSlug(string text)
        {
            return string.Join("-", text.Trim().ToLowerInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
