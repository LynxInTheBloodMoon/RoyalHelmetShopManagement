using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Areas.Identity.Pages.Account.Manage
{
    public class MyOrdersModel : PageModel
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MyOrdersModel(
            RoyalHelmetDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Tạo một list để chứa các đơn hàng
        public List<Order> Orders { get; set; } = new List<Order>();

        //[TempData]
        public string? StatusMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Không thể tải người dùng với ID '{_userManager.GetUserId(User)}'.");
            }

            // Lấy tất cả đơn hàng của UserID này
            Orders = await _context.Orders
                .Where(o => o.UserId == user.Id)
                .OrderByDescending(o => o.OrderDate) // Sắp xếp mới nhất lên đầu
                .ToListAsync();

            StatusMessage = "Đây là danh sách các đơn hàng của bạn.";
            return Page();
        }
    }
}