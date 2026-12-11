// =================================================================================================
// BÁO CÁO MÔN HỌC: WEB APP DEV TECH - WEB APPLICATION DEVELOPMENT TECHNOLOGY (.NET 10 MVC)
// ĐỀ TÀI: XÂY DỰNG HỆ THỐNG QUẢN LÝ BÁN HÀNG CÔNG NGHỆ & DỊCH VỤ SỬA CHỮA THIẾT BỊ TECHCARE
// SINH VIÊN THỰC HIỆN: NHÓM SINH VIÊN KHOA CÔNG NGHỆ THÔNG TIN
// =================================================================================================

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký dịch vụ MVC (Controllers with Views) & HttpClient kết nối QLDT&DT.Api
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient<TgddScraperService>();
builder.Services.AddHttpClient<TechCareApiClient>(client =>
{
    var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5100";
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

// 2. Cấu hình kết nối Cơ sở dữ liệu Microsoft SQL Server qua Entity Framework Core
builder.Services.AddDbContext<QLDTContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3. Cấu hình Xác thực người dùng bằng Cookie (Authentication)
// Giúp lưu phiên đăng nhập của người dùng an toàn trên trình duyệt
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";               // Trang chuyển hướng khi chưa đăng nhập
        options.LogoutPath = "/Account/Logout";             // Đường dẫn xử lý đăng xuất
        options.AccessDeniedPath = "/Account/AccessDenied"; // Trang báo lỗi khi không đủ quyền (HTTP 403)
        options.ExpireTimeSpan = TimeSpan.FromHours(2);     // Thời hạn cookie phiên làm việc
        options.SlidingExpiration = true;                   // Tự động gia hạn khi người dùng thao tác
    });

// 4. Cấu hình Phân quyền đa cấp (Authorization: Role-based, Claim-based & Policy-based)
// Đáp ứng trọn vẹn yêu cầu bảo mật đề tài báo cáo môn học
builder.Services.AddAuthorization(options =>
{
    // A. Phân quyền theo Vai trò (Role-based Authorization)
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("StaffOrAdmin", policy => policy.RequireRole("Admin", "Staff"));
    options.AddPolicy("CustomerOnly", policy => policy.RequireRole("Customer"));

    // B. Phân quyền theo Đặc quyền/Phòng ban (Claim-based Authorization)
    options.AddPolicy("ManagementDepartment", policy => policy.RequireClaim("Department", "Ban Giám Đốc"));
    options.AddPolicy("CanManageProducts", policy => policy.RequireClaim("CanManageProducts", "True"));
    options.AddPolicy("CanDeleteProducts", policy => policy.RequireClaim("CanDeleteProducts", "True"));

    // C. Phân quyền theo Logic phức hợp (Policy-based with Assertion)
    // Cho phép Admin, Nhân viên và nhân sự thuộc bộ phận Bán hàng được mở Quầy POS
    options.AddPolicy("CanAccessPos", policy => policy.RequireAssertion(context =>
        context.User.IsInRole("Admin") ||
        context.User.IsInRole("Staff") ||
        context.User.HasClaim(c => c.Type == "Department" && (c.Value == "Ban Giám Đốc" || c.Value == "Bán hàng & POS"))
    ));
});

// 5. Cấu hình Session bộ nhớ để lưu trữ Giỏ Hàng của khách hàng
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(12);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// 6. Tự động Khởi tạo & Đổ dữ liệu mẫu (Seed Data) khi ứng dụng khởi chạy lần đầu
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<QLDTContext>();
        await DbInitializer.InitializeAsync(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Lỗi xảy ra trong quá trình khởi tạo dữ liệu ban đầu cho CSDL.");
    }
}

// 7. Cấu hình Pipeline xử lý HTTP Request (Middleware)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();   // Phục vụ file tĩnh (CSS, JS, Hình ảnh SVG nội bộ)
app.UseRouting();       // Định tuyến URL đến Controller/Action tương ứng

app.UseSession();        // Kích hoạt Session giỏ hàng
app.UseAuthentication(); // Bật cơ chế xác thực danh tính người dùng (Cookie)
app.UseAuthorization();  // Bật cơ chế kiểm tra quyền truy cập (Role, Claim, Policy)

// Định tuyến mặc định MVC: Controller=Home, Action=Index
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
