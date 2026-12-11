using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;

namespace QLDT_DT.Controllers.Api
{
    [ApiController]
    [Route("api/categories")]
    [Produces("application/json")]
    public class CategoriesApiController : ControllerBase
    {
        private readonly QLDTContext _context;

        public CategoriesApiController(QLDTContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Lấy danh sách danh mục sản phẩm kèm số lượng sản phẩm đang bán.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetCategories()
        {
            var data = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.Slug,
                    c.Icon,
                    c.Description,
                    ProductCount = c.Products.Count(p => p.IsActive)
                })
                .ToListAsync();

            return Ok(new { success = true, total = data.Count, data });
        }

        /// <summary>
        /// Lấy danh sách thương hiệu kèm số lượng sản phẩm.
        /// </summary>
        [HttpGet("/api/brands")]
        public async Task<IActionResult> GetBrands()
        {
            var data = await _context.Brands
                .AsNoTracking()
                .Where(b => b.IsActive)
                .Select(b => new
                {
                    b.Id,
                    b.Name,
                    b.OriginCountry,
                    b.Description,
                    b.LogoUrl,
                    ProductCount = b.Products.Count(p => p.IsActive)
                })
                .ToListAsync();

            return Ok(new { success = true, total = data.Count, data });
        }
    }
}
