using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.ViewComponents
{
    public class CartWidgetViewComponent : ViewComponent
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        // private readonly IHttpContextAccessor _httpContextAccessor; // <-- ĐÃ XÓA

        // SỬA HÀM CONSTRUCTOR: Xóa IHttpContextAccessor
        public CartWidgetViewComponent(RoyalHelmetDbContext context,
                                       UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            int cartItemCount = 0;
            Cart? cart = await GetCartAsync();

            if (cart != null)
            {
                cartItemCount = await _context.CartItems
                    .Where(ci => ci.CartId == cart.CartId)
                    .SumAsync(ci => ci.Quantity);
            }

            return View(cartItemCount);
        }

        // Hàm helper (tương tự CartController)
        private async Task<Cart?> GetCartAsync()
        {
            // SỬA: Dùng 'this.HttpContext' (thông qua 'ViewComponent.HttpContext')
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = _userManager.GetUserId(UserClaimsPrincipal); // Dùng UserClaimsPrincipal trong ViewComponent
                return await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            }
            else
            {
                var sessionId = this.HttpContext.Session.GetString("CartSessionId");
                if (sessionId != null)
                {
                    return await _context.Carts.FirstOrDefaultAsync(c => c.SessionId == sessionId);
                }
                return null;
            }
        }
    }
}