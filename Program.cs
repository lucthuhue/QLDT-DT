using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký Web API Controllers & cấu hình JSON
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

// 2. Kết nối SQL Server dùng chung CSDL QLDT_DB
builder.Services.AddDbContext<QLDTContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3. Cấu hình CORS cho phép ASP.NET Core MVC Web App (port 5002 / 7169) gọi API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowMvcApp", policy =>
    {
        policy.WithOrigins("http://localhost:5002", "https://localhost:7169")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// 4. Tự động đảm bảo CSDL & dữ liệu mẫu sẵn sàng khi chạy API độc lập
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
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("QLDT_DT.Api");
        logger.LogError(ex, "Lỗi khởi tạo dữ liệu trong QLDT&DT.Api.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowMvcApp");
app.UseAuthorization();

// Endpoint chào mừng tại / và /api
app.MapGet("/", () => Results.Redirect("/api"));
app.MapGet("/api", () => Results.Ok(new
{
    service = "QLDT&DT - TechCare ASP.NET Core Web API",
    version = "1.0",
    endpoints = new[]
    {
        "GET /api/products",
        "GET /api/products/{id}",
        "POST /api/products",
        "PUT /api/products/{id}",
        "DELETE /api/products/{id}",
        "GET /api/categories",
        "GET /api/brands",
        "GET /api/repairs/services",
        "GET /api/repairs/branches",
        "GET /api/repairs/track?keyword=...",
        "POST /api/repairs",
        "GET /api/orders/track/{orderCode}",
        "GET /api/stats"
    }
}));

app.MapControllers();

app.Run();
