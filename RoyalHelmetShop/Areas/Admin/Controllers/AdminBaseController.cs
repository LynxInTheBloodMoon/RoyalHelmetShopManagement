using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    // Cấu hình chung cho TẤT CẢ các Controller trong khu vực Admin
    [Area("Admin")] // 1. Báo cho .NET biết Controller này thuộc Area "Admin"
    [Authorize(Roles = "Admin,Employee")] // 2. Bắt buộc phải đăng nhập với vai trò Admin HOẶC Employee
    public class AdminBaseController : Controller
    {

    }
}