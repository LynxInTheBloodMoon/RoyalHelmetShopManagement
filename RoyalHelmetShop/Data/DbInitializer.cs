using Microsoft.AspNetCore.Identity;
using RoyalHelmetShop.Models; // Đảm bảo using đúng Model ApplicationUser

namespace RoyalHelmetShop.Data
{
    public static class DbInitializer
    {
        // Phương thức chạy tự động
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            // Lấy các dịch vụ cần thiết (RoleManager, UserManager)
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // === 1. TẠO CÁC VAI TRÒ (ROLES) ===

            // Danh sách các vai trò
            string[] roleNames = { "Admin", "Employee", "Customer" };

            foreach (var roleName in roleNames)
            {
                // Kiểm tra xem vai trò đã tồn tại chưa
                var roleExist = await roleManager.RoleExistsAsync(roleName);
                if (!roleExist)
                {
                    // Nếu chưa, tạo vai trò mới
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // === 2. TẠO TÀI KHOẢN ADMIN MẶC ĐỊNH ===

            // Thông tin tài khoản Admin
            string adminEmail = "admin@royalhelmet.com";
            string adminPassword = "Admin@123"; // (Bạn nên đổi mật khẩu này sau)

            // Kiểm tra xem Admin đã tồn tại chưa
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                // Nếu chưa, tạo User mới
                var newAdminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true // Xác thực email luôn
                };

                var result = await userManager.CreateAsync(newAdminUser, adminPassword);

                if (result.Succeeded)
                {
                    // Gán vai trò "Admin" cho User vừa tạo
                    await userManager.AddToRoleAsync(newAdminUser, "Admin");
                }
            }
        }
    }
}