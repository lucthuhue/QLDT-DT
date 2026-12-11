using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Models;

namespace QLDT_DT.Services
{
    public class TgddCrawlResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<Product> ImportedProducts { get; set; } = new();
    }

    public class TgddScraperService
    {
        private readonly HttpClient _httpClient;
        private readonly QLDTContext _context;

        public TgddScraperService(HttpClient httpClient, QLDTContext context)
        {
            _httpClient = httpClient;
            _context = context;
            _httpClient.Timeout = TimeSpan.FromSeconds(20);
            if (!_httpClient.DefaultRequestHeaders.UserAgent.Any())
            {
                _httpClient.DefaultRequestHeaders.Add("User-Agent",
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/125.0.0.0 Safari/537.36");
                _httpClient.DefaultRequestHeaders.Add("Accept-Language", "vi-VN,vi;q=0.9,en;q=0.8");
            }
        }

        public async Task<TgddCrawlResult> CrawlFromUrlAsync(string url, int maxItems = 5)
        {
            var result = new TgddCrawlResult();
            if (string.IsNullOrWhiteSpace(url))
            {
                result.Message = "Vui lòng nhập đường dẫn hợp lệ từ thegioididong.com!";
                return result;
            }

            url = url.Trim();
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                url = "https://www.thegioididong.com/" + url.TrimStart('/');
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !uri.Host.Contains("thegioididong.com", StringComparison.OrdinalIgnoreCase))
            {
                result.Message = "Chỉ hỗ trợ cào dữ liệu từ tên miền https://www.thegioididong.com/";
                return result;
            }

            try
            {
                var html = await _httpClient.GetStringAsync(uri);
                if (string.IsNullOrWhiteSpace(html))
                {
                    result.Message = "Không nhận được nội dung HTML từ Thegioididong.com.";
                    return result;
                }

                // Kiểm tra xem đây là trang chi tiết sản phẩm hay trang danh mục
                bool isDetailPage = html.Contains("FETCH_PRODUCT_EXTENDED") || html.Contains("PRODUCT_DETAIL");
                if (isDetailPage)
                {
                    var product = await ParseAndUpsertProductAsync(html, uri.ToString());
                    if (product != null)
                    {
                        result.ImportedProducts.Add(product);
                        result.Success = true;
                        result.Message = $"Đã cào thành công sản phẩm '{product.Name}' (kèm {CountFrames(product.Gallery360Images)} khung ảnh 360°) từ Thế Giới Di Động!";
                    }
                    else
                    {
                        result.Message = "Không trích xuất được thông tin sản phẩm từ trang này.";
                    }
                    return result;
                }

                // Trang danh mục: tìm các link sản phẩm (/dtdd/..., /laptop/..., /tai-nghe/..., /loa-..., /may-tinh-bang/..., /dong-ho-thong-minh/...)
                var pathSegment = uri.AbsolutePath.Trim('/').Split('/').FirstOrDefault() ?? "dtdd";
                var linkPattern = $@"/{Regex.Escape(pathSegment)}/[a-z0-9\-]{{4,}}";
                var productLinks = Regex.Matches(html, linkPattern)
                    .Select(m => m.Value)
                    .Distinct()
                    .Where(l => !l.Contains("-ldp") && !l.Contains("tin-tuc"))
                    .Take(Math.Clamp(maxItems, 1, 12))
                    .ToList();

                if (!productLinks.Any())
                {
                    result.Message = "Không tìm thấy danh sách sản phẩm nào ở đường dẫn danh mục này. Hãy thử nhập trực tiếp link 1 sản phẩm (VD: https://www.thegioididong.com/dtdd/samsung-galaxy-a57-8gb-256gb).";
                    return result;
                }

                foreach (var rel in productLinks)
                {
                    try
                    {
                        var detailUrl = "https://www.thegioididong.com" + rel;
                        var detailHtml = await _httpClient.GetStringAsync(detailUrl);
                        if (detailHtml.Contains("PRODUCT_DETAIL") || detailHtml.Contains("FETCH_PRODUCT_EXTENDED"))
                        {
                            var prod = await ParseAndUpsertProductAsync(detailHtml, detailUrl);
                            if (prod != null)
                            {
                                result.ImportedProducts.Add(prod);
                            }
                        }
                    }
                    catch
                    {
                        // Bỏ qua item lỗi mạng lẻ để tiếp tục cào các sản phẩm khác
                    }
                }

                result.Success = result.ImportedProducts.Any();
                result.Message = result.Success
                    ? $"Đã cào và lưu thành công {result.ImportedProducts.Count} sản phẩm từ Thế Giới Di Động (bao gồm ảnh xoay 360° & thông số chi tiết)!"
                    : "Không cào được sản phẩm nào từ danh mục này.";
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"Lỗi kết nối khi cào dữ liệu từ Thegioididong.com: {ex.Message}";
                return result;
            }
        }

        private async Task<Product?> ParseAndUpsertProductAsync(string html, string sourceUrl)
        {
            // Giải mã chuỗi escape trong Next.js __next_f payload để dễ đọc JSON
            var unescaped = html
                .Replace("\\\"", "\"")
                .Replace("\\u0026", "&")
                .Replace("\\u003c", "<")
                .Replace("\\u003e", ">");

            // 1. Lấy tên sản phẩm
            string name = "";
            var seoTitleMatch = Regex.Match(unescaped, @"""seoInfo"":\{""title"":""([^""]+)""");
            if (seoTitleMatch.Success)
            {
                name = Regex.Replace(seoTitleMatch.Groups[1].Value, @"^(Điện thoại|Laptop|Máy tính bảng|Đồng hồ thông minh|Tai nghe|Loa)\s+", "", RegexOptions.IgnoreCase);
                name = Regex.Replace(name, @"\s+(giá tốt|chính hãng|giá rẻ).*$", "", RegexOptions.IgnoreCase).Trim();
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                var h1Match = Regex.Match(html, @"<h1[^>]*>(.*?)</h1>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                if (h1Match.Success)
                {
                    name = WebUtility.HtmlDecode(Regex.Replace(h1Match.Groups[1].Value, "<.*?>", "")).Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                var titleMatch = Regex.Match(html, @"<title>(.*?)</title>", RegexOptions.IgnoreCase);
                if (titleMatch.Success)
                {
                    name = WebUtility.HtmlDecode(titleMatch.Groups[1].Value.Split('|', '-')[0]).Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(name)) return null;

            // 2. Lấy giá bán & giá gốc
            decimal salePrice = 0;
            decimal originalPrice = 0;
            var pricePoliciesMatch = Regex.Match(unescaped, @"""originalPrice"":(\d+),""policyPrice"":(\d+)");
            if (pricePoliciesMatch.Success)
            {
                decimal.TryParse(pricePoliciesMatch.Groups[1].Value, out originalPrice);
                decimal.TryParse(pricePoliciesMatch.Groups[2].Value, out salePrice);
            }

            if (salePrice <= 0)
            {
                var allPrices = Regex.Matches(unescaped, @"""price"":(\d{6,9})")
                    .Select(m => decimal.TryParse(m.Groups[1].Value, out var p) ? p : 0)
                    .Where(p => p >= 100000)
                    .ToList();
                if (allPrices.Any())
                {
                    salePrice = allPrices.First();
                    originalPrice = allPrices.Max();
                }
            }

            if (salePrice <= 0) salePrice = 9990000;
            if (originalPrice < salePrice) originalPrice = Math.Round(salePrice * 1.1m / 10000m, 0) * 10000m;

            // 3. Lấy Brand & Category từ URL / JSON
            string brandName = "Samsung";
            var brandMatch = Regex.Match(unescaped, @"""brandName"":""([^""]+)""");
            if (brandMatch.Success && !string.IsNullOrWhiteSpace(brandMatch.Groups[1].Value))
            {
                brandName = brandMatch.Groups[1].Value.Trim();
            }

            string catSlug = "dien-thoai-thong-minh";
            if (sourceUrl.Contains("/laptop", StringComparison.OrdinalIgnoreCase)) catSlug = "laptop-ultrabook";
            else if (sourceUrl.Contains("/may-tinh-bang", StringComparison.OrdinalIgnoreCase)) catSlug = "may-tinh-bang";
            else if (sourceUrl.Contains("/dong-ho", StringComparison.OrdinalIgnoreCase)) catSlug = "dong-ho-thong-minh";
            else if (sourceUrl.Contains("/tai-nghe", StringComparison.OrdinalIgnoreCase) || sourceUrl.Contains("/loa", StringComparison.OrdinalIgnoreCase)) catSlug = "am-thanh-tai-nghe";
            else if (sourceUrl.Contains("/phu-kien", StringComparison.OrdinalIgnoreCase) || sourceUrl.Contains("/op-lung", StringComparison.OrdinalIgnoreCase) || sourceUrl.Contains("/sac", StringComparison.OrdinalIgnoreCase)) catSlug = "phu-kien-cao-cap";

            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Slug == catSlug)
                           ?? await _context.Categories.FirstAsync();

            var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Name.ToLower() == brandName.ToLower());
            if (brand == null)
            {
                brand = new Brand
                {
                    Name = brandName,
                    OriginCountry = "Quốc tế",
                    Description = $"Thương hiệu {brandName} (cào từ Thế Giới Di Động)",
                    IsActive = true
                };
                await _context.Brands.AddAsync(brand);
                await _context.SaveChangesAsync();
            }

            // 4. Lấy ảnh đại diện, ảnh xoay 360° (lstItem), ảnh cấu tạo (specsGallery)
            string avatar = "";
            var avatarMatch = Regex.Match(unescaped, @"""avatar"":""(https://cdn[^""]+)""");
            if (avatarMatch.Success) avatar = avatarMatch.Groups[1].Value;

            var galleryUrls = new List<string>();
            var lstItemMatch = Regex.Match(unescaped, @"""lstItem"":\[(.*?)\]");
            if (lstItemMatch.Success)
            {
                var urlMatches = Regex.Matches(lstItemMatch.Groups[1].Value, @"""url"":""(https://[^""]+)""");
                foreach (Match um in urlMatches)
                {
                    var u = um.Groups[1].Value;
                    if (!u.Contains("-tem-") && !galleryUrls.Contains(u))
                    {
                        galleryUrls.Add(u);
                    }
                }
            }

            if (!galleryUrls.Any() && !string.IsNullOrWhiteSpace(avatar))
            {
                galleryUrls.Add(avatar);
            }

            if (string.IsNullOrWhiteSpace(avatar) && galleryUrls.Any())
            {
                avatar = galleryUrls.First();
            }
            if (string.IsNullOrWhiteSpace(avatar))
            {
                avatar = "/images/products/placeholder-phone.svg";
            }

            string? anatomyUrl = null;
            var specsGalleryMatch = Regex.Match(unescaped, @"""specsGallery"":\[\{[^}]*?""url"":""(https://[^""]+)""");
            if (specsGalleryMatch.Success)
            {
                anatomyUrl = specsGalleryMatch.Groups[1].Value;
            }

            // 5. Lấy thông số kỹ thuật chi tiết (specificationTemplate)
            var specDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var attrMatches = Regex.Matches(unescaped, @"""name"":""([^""]{2,60})"",""value"":""([^""]{1,200})""");
            foreach (Match am in attrMatches)
            {
                var k = WebUtility.HtmlDecode(am.Groups[1].Value).Trim();
                var v = WebUtility.HtmlDecode(Regex.Replace(am.Groups[2].Value, "<.*?>", " ")).Trim();
                if (!string.IsNullOrWhiteSpace(k) && !string.IsNullOrWhiteSpace(v) && !specDict.ContainsKey(k))
                {
                    specDict[k] = v;
                }
            }

            string? FindSpec(params string[] keys)
            {
                foreach (var key in keys)
                {
                    var found = specDict.FirstOrDefault(kv => kv.Key.Contains(key, StringComparison.OrdinalIgnoreCase));
                    if (!string.IsNullOrEmpty(found.Value)) return found.Value;
                }
                return null;
            }

            var screen = FindSpec("Màn hình", "Công nghệ màn hình", "Kích thước màn hình");
            var cpu = FindSpec("Chip xử lý", "CPU", "Vi xử lý");
            var ram = FindSpec("RAM");
            var storage = FindSpec("Dung lượng lưu trữ", "Ổ cứng", "Bộ nhớ trong");
            var camera = FindSpec("Camera sau", "Độ phân giải camera");
            var battery = FindSpec("Dung lượng pin", "Pin", "Thời gian sử dụng");
            var dimensions = FindSpec("Kích thước, khối lượng", "Kích thước");

            var perfLines = specDict
                .Take(8)
                .Select(kv => $"{kv.Key}: {kv.Value}")
                .ToList();
            var perfSpecs = perfLines.Any() ? string.Join("|", perfLines) : $"Nguồn dữ liệu: Thế Giới Di Động|Hỗ trợ 360°: {galleryUrls.Count} góc nhìn";

            var seoDescMatch = Regex.Match(unescaped, @"""seoInfo"":\{[^}]*?""description"":""([^""]+)""");
            var shortDesc = seoDescMatch.Success ? WebUtility.HtmlDecode(seoDescMatch.Groups[1].Value) : $"Sản phẩm chính hãng {name} cào trực tiếp từ Thế Giới Di Động.";

            var slug = sourceUrl.TrimEnd('/').Split('/').LastOrDefault() ?? ("tgdd-" + Guid.NewGuid().ToString("N")[..6]);
            var sku = "TGDD-" + slug.ToUpper().Replace("-", "").Substring(0, Math.Min(14, slug.Replace("-", "").Length));

            var existing = await _context.Products.FirstOrDefaultAsync(p => p.Slug == slug || p.SourceUrl == sourceUrl);
            if (existing != null)
            {
                existing.Name = name;
                existing.SalePrice = salePrice;
                existing.OriginalPrice = originalPrice;
                existing.ImageUrl = avatar;
                existing.Gallery360Images = JsonSerializer.Serialize(galleryUrls);
                if (!string.IsNullOrEmpty(anatomyUrl)) existing.AnatomyImageUrl = anatomyUrl;
                if (!string.IsNullOrEmpty(screen)) existing.Screen = screen;
                if (!string.IsNullOrEmpty(cpu)) existing.CPU = cpu;
                if (!string.IsNullOrEmpty(ram)) existing.RAM = ram;
                if (!string.IsNullOrEmpty(storage)) existing.Storage = storage;
                if (!string.IsNullOrEmpty(camera)) existing.Camera = camera;
                if (!string.IsNullOrEmpty(battery)) existing.Battery = battery;
                if (!string.IsNullOrEmpty(dimensions)) existing.Dimensions = dimensions;
                existing.PerformanceSpecs = perfSpecs;
                existing.SourceUrl = sourceUrl;
                existing.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return existing;
            }

            var newProduct = new Product
            {
                Name = name,
                Slug = slug,
                SKU = sku,
                CategoryId = category.Id,
                BrandId = brand.Id,
                OriginalPrice = originalPrice,
                SalePrice = salePrice,
                CostPrice = Math.Round(salePrice * 0.85m / 10000m, 0) * 10000m,
                StockQuantity = 25,
                WarrantyMonths = 12,
                ImageUrl = avatar,
                Gallery360Images = JsonSerializer.Serialize(galleryUrls),
                AnatomyImageUrl = anatomyUrl,
                Dimensions = dimensions ?? "Chuẩn nhà sản xuất",
                PerformanceSpecs = perfSpecs,
                SourceUrl = sourceUrl,
                ShortDescription = shortDesc,
                FullDescription = shortDesc + " Dữ liệu được đồng bộ từ hệ thống Thế Giới Di Động và kích hoạt chế độ xem xoay 360 độ tại TechCare.",
                Screen = screen,
                CPU = cpu,
                RAM = ram,
                Storage = storage,
                Camera = camera,
                Battery = battery,
                Color = "Tiêu chuẩn chính hãng",
                IsFeatured = true,
                IsNew = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Products.AddAsync(newProduct);
            await _context.SaveChangesAsync();
            return newProduct;
        }

        private static int CountFrames(string? galleryJson)
        {
            if (string.IsNullOrWhiteSpace(galleryJson)) return 1;
            try
            {
                var list = JsonSerializer.Deserialize<List<string>>(galleryJson);
                return list?.Count ?? 1;
            }
            catch
            {
                return 1;
            }
        }
    }
}
