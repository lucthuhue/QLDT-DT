using System.Net.Http.Json;
using System.Text.Json;
using QLDT_DT.Models;
using QLDT_DT.ViewModels;

namespace QLDT_DT.Services
{
    /// <summary>
    /// Typed HttpClient kết nối ASP.NET Core MVC App (QLDT&amp;DT) tới ASP.NET Core Web API (QLDT&amp;DT.Api).
    /// </summary>
    public class TechCareApiClient
    {
        private readonly HttpClient _http;
        private readonly ILogger<TechCareApiClient> _logger;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public TechCareApiClient(HttpClient http, ILogger<TechCareApiClient> logger)
        {
            _http = http;
            _logger = logger;
        }

        public async Task<(List<Product> Items, int TotalItems, int TotalPages)?> GetProductsAsync(
            string? search = null,
            string? category = null,
            string? brand = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string? sort = null,
            int page = 1,
            int pageSize = 12)
        {
            try
            {
                var query = new List<string> { $"page={page}", $"pageSize={pageSize}" };
                if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
                if (!string.IsNullOrWhiteSpace(category)) query.Add($"category={Uri.EscapeDataString(category)}");
                if (!string.IsNullOrWhiteSpace(brand)) query.Add($"brand={Uri.EscapeDataString(brand)}");
                if (minPrice.HasValue) query.Add($"minPrice={minPrice.Value}");
                if (maxPrice.HasValue) query.Add($"maxPrice={maxPrice.Value}");
                if (!string.IsNullOrWhiteSpace(sort)) query.Add($"sort={Uri.EscapeDataString(sort)}");

                var res = await _http.GetFromJsonAsync<ApiPagedResponse<ProductApiDto>>(
                    $"/api/products?{string.Join("&", query)}", JsonOptions);

                if (res?.Success != true || res.Data == null) return null;

                var products = res.Data.Select(MapProductFromDto).ToList();
                return (products, res.TotalItems, res.TotalPages);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gọi GET /api/products từ QLDT&DT.Api.");
                return null;
            }
        }

        public async Task<Product?> GetProductByIdAsync(int id)
        {
            try
            {
                var res = await _http.GetFromJsonAsync<ApiSingleResponse<ProductApiDto>>(
                    $"/api/products/{id}", JsonOptions);
                return res?.Success == true && res.Data != null ? MapProductFromDto(res.Data) : null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gọi GET /api/products/{Id} từ QLDT&DT.Api.", id);
                return null;
            }
        }

        public async Task<List<Category>?> GetCategoriesAsync()
        {
            try
            {
                var res = await _http.GetFromJsonAsync<ApiListResponse<CategoryApiDto>>("/api/categories", JsonOptions);
                if (res?.Success != true || res.Data == null) return null;

                return res.Data.Select(c => new Category
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Icon = c.Icon ?? string.Empty,
                    Description = c.Description,
                    IsActive = true
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gọi GET /api/categories từ QLDT&DT.Api.");
                return null;
            }
        }

        public async Task<List<Brand>?> GetBrandsAsync()
        {
            try
            {
                var res = await _http.GetFromJsonAsync<ApiListResponse<BrandApiDto>>("/api/brands", JsonOptions);
                if (res?.Success != true || res.Data == null) return null;

                return res.Data.Select(b => new Brand
                {
                    Id = b.Id,
                    Name = b.Name,
                    OriginCountry = b.OriginCountry,
                    Description = b.Description,
                    LogoUrl = b.LogoUrl,
                    IsActive = true
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gọi GET /api/brands từ QLDT&DT.Api.");
                return null;
            }
        }

        public async Task<List<RepairService>?> GetRepairServicesAsync()
        {
            try
            {
                var res = await _http.GetFromJsonAsync<ApiListResponse<RepairServiceApiDto>>("/api/repairs/services", JsonOptions);
                if (res?.Success != true || res.Data == null) return null;

                return res.Data.Select(s => new RepairService
                {
                    Id = s.Id,
                    Name = s.Name,
                    Category = s.Category,
                    Price = s.Price,
                    ApproxPriceRange = s.ApproxPriceRange ?? string.Empty,
                    ExecutionTime = s.ExecutionTime,
                    WarrantyMonths = s.WarrantyMonths,
                    IsActive = true
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gọi GET /api/repairs/services từ QLDT&DT.Api.");
                return null;
            }
        }

        public async Task<List<RepairBranch>?> GetRepairBranchesAsync()
        {
            try
            {
                var res = await _http.GetFromJsonAsync<ApiListResponse<RepairBranchApiDto>>("/api/repairs/branches", JsonOptions);
                if (res?.Success != true || res.Data == null) return null;

                return res.Data.Select(b => new RepairBranch
                {
                    Id = b.Id,
                    Name = b.Name,
                    Address = b.Address,
                    Hotline = b.Hotline ?? string.Empty,
                    OpeningHours = b.OpeningHours ?? string.Empty,
                    IsActive = true
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gọi GET /api/repairs/branches từ QLDT&DT.Api.");
                return null;
            }
        }

        public async Task<List<RepairRequest>?> TrackRepairsAsync(string keyword)
        {
            try
            {
                var res = await _http.GetFromJsonAsync<ApiListResponse<RepairTrackApiDto>>(
                    $"/api/repairs/track?keyword={Uri.EscapeDataString(keyword)}", JsonOptions);
                if (res?.Success != true || res.Data == null) return null;

                return res.Data.Select(r => new RepairRequest
                {
                    RequestCode = r.TicketCode,
                    CustomerName = r.CustomerName,
                    DeviceModel = r.DeviceModel,
                    Status = r.Status,
                    EstimatedCost = r.EstimatedCost,
                    FinalCost = r.FinalCost,
                    TechnicianNotes = r.TechnicianNotes,
                    CreatedAt = r.CreatedAt,
                    ExpectedReturnDate = r.ExpectedReturnDate ?? r.CreatedAt.AddDays(1),
                    Branch = r.BranchName != null ? new RepairBranch { Name = r.BranchName } : null,
                    Service = r.ServiceName != null ? new RepairService { Name = r.ServiceName } : null
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gọi GET /api/repairs/track từ QLDT&DT.Api.");
                return null;
            }
        }

        public async Task<ApiStatsDto?> GetStatsAsync()
        {
            try
            {
                var res = await _http.GetFromJsonAsync<ApiSingleResponse<ApiStatsDto>>("/api/stats", JsonOptions);
                return res?.Success == true ? res.Data : null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gọi GET /api/stats từ QLDT&DT.Api.");
                return null;
            }
        }

        private static Product MapProductFromDto(ProductApiDto dto) => new()
        {
            Id = dto.Id,
            Name = dto.Name,
            Slug = dto.Slug,
            SKU = dto.SKU,
            Category = !string.IsNullOrEmpty(dto.Category) ? new Category { Name = dto.Category } : null,
            Brand = !string.IsNullOrEmpty(dto.Brand) ? new Brand { Name = dto.Brand } : null,
            OriginalPrice = dto.OriginalPrice,
            SalePrice = dto.SalePrice,
            StockQuantity = dto.StockQuantity,
            WarrantyMonths = dto.WarrantyMonths,
            ImageUrl = dto.ImageUrl ?? string.Empty,
            ShortDescription = dto.ShortDescription,
            Screen = dto.Screen,
            CPU = dto.CPU,
            RAM = dto.RAM,
            Storage = dto.Storage,
            Camera = dto.Camera,
            Battery = dto.Battery,
            Color = dto.Color,
            IsFeatured = dto.IsFeatured,
            IsNew = dto.IsNew,
            IsActive = true
        };

        private sealed class ApiSingleResponse<T>
        {
            public bool Success { get; set; }
            public T? Data { get; set; }
        }

        private sealed class ApiListResponse<T>
        {
            public bool Success { get; set; }
            public int Total { get; set; }
            public List<T>? Data { get; set; }
        }

        private sealed class ApiPagedResponse<T>
        {
            public bool Success { get; set; }
            public int TotalItems { get; set; }
            public int Page { get; set; }
            public int PageSize { get; set; }
            public int TotalPages { get; set; }
            public List<T>? Data { get; set; }
        }

        private sealed class CategoryApiDto
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Slug { get; set; } = string.Empty;
            public string? Icon { get; set; }
            public string? Description { get; set; }
        }

        private sealed class BrandApiDto
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string? OriginCountry { get; set; }
            public string? Description { get; set; }
            public string? LogoUrl { get; set; }
        }

        private sealed class RepairServiceApiDto
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public decimal Price { get; set; }
            public string? ApproxPriceRange { get; set; }
            public string? ExecutionTime { get; set; }
            public int WarrantyMonths { get; set; }
        }

        private sealed class RepairBranchApiDto
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string? Hotline { get; set; }
            public string? OpeningHours { get; set; }
        }

        private sealed class RepairTrackApiDto
        {
            public string TicketCode { get; set; } = string.Empty;
            public string CustomerName { get; set; } = string.Empty;
            public string DeviceModel { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string? BranchName { get; set; }
            public string? ServiceName { get; set; }
            public decimal EstimatedCost { get; set; }
            public decimal FinalCost { get; set; }
            public string? TechnicianNotes { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? ExpectedReturnDate { get; set; }
        }

        public sealed class ApiStatsDto
        {
            public int TotalProducts { get; set; }
            public int TotalCategories { get; set; }
            public int TotalBrands { get; set; }
            public int TotalOrders { get; set; }
            public int TotalRepairs { get; set; }
            public decimal TotalRevenue { get; set; }
        }
    }
}
