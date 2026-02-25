
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models; 
using Stripe;
using RoyalHelmetShop.Services;
using Microsoft.AspNetCore.Identity.UI.Services;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    // Đọc file secrets.json 
    builder.Configuration.AddUserSecrets<Program>();
}
// === LẤY CHUỖI KẾT NỐI ===
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// === ĐĂNG KÝ RoyalHelmetDbContext ===
// Báo cho dự án biết CSDL của chúng ta ở đâu
builder.Services.AddDbContext<RoyalHelmetDbContext>(options =>
    options.UseSqlServer(connectionString));

// === CẤU HÌNH ASP.NET IDENTITY ===
// Cấu hình Identity để sử dụng ApplicationUser và RoyalHelmetDbContext
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    options.SignIn.RequireConfirmedAccount = false) // Tạm thời tắt xác thực email
    .AddRoles<IdentityRole>() // Thêm dịch vụ Quản lý Vai trò (Roles)
    .AddEntityFrameworkStores<RoyalHelmetDbContext>(); 

builder.Services.AddHttpContextAccessor();
// === BƯỚC 4: THÊM DỊCH VỤ SESSION (CHO GIỎ HÀNG) ===
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Thời gian chờ
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Thêm dịch vụ Controllers (MVC)
builder.Services.AddControllersWithViews();
// 1. Đăng ký Service xử lý Backup/Restore
builder.Services.AddScoped<IDatabaseManagementService, DatabaseManagementService>();

// Đăng ký Auto Backup Service
builder.Services.AddHostedService<AutoBackupService>();
// Thêm dịch vụ Razor Pages 
builder.Services.AddRazorPages();
//Cấu hình dịch vụ Stripe
// 1. Đọc cấu hình Stripe từ secrets.json
StripeConfiguration.ApiKey = builder.Configuration["Stripe:SecretKey"];
// (Cấu hình Email) ===
builder.Services.AddTransient<IEmailSender, EmailSender>();


var app = builder.Build();
try
{
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        // Gọi phương thức InitializeAsync
        await RoyalHelmetShop.Data.DbInitializer.InitializeAsync(services);
    }
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "Đã xảy ra lỗi khi seed dữ liệu CSDL.");
}
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// === BƯỚC 5: KÍCH HOẠT CÁC MIDDLEWARE ===

app.UseSession(); // Kích hoạt Session (phải trước UseAuthorization)

app.UseAuthentication(); // Kích hoạt xác thực (Identity)
app.UseAuthorization(); // Kích hoạt phân quyền

// === BƯỚC 6: MAP CÁC ENDPOINTS ===

// Map các trang MVC (VD: /Home/Index)
app.MapControllerRoute(
    name: "Admin",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Map các trang Razor Page (VD: /Identity/Account/Login)
app.MapRazorPages();

app.Run();