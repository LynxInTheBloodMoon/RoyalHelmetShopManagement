using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http; // Cần cho Session
using System;

namespace RoyalHelmetShop.Controllers
{
    public class CartController : Controller
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CartController(RoyalHelmetDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // POST: /Cart/AddToCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int variantId, int quantity)
        {
            var variant = await _context.ProductVariants.FindAsync(variantId);
            if (variant == null || variant.Status != "ACTIVE")
            {
                return Json(new { success = false, message = "Sản phẩm này không còn tồn tại hoặc đã ngừng kinh doanh." });
            }

            // Lấy hoặc tạo giỏ hàng (Hỗ trợ cả Guest và User)
            var cart = await GetOrCreateCartAsync();
            if (cart == null)
            {
                return Json(new { success = false, message = "Không thể tạo giỏ hàng." });
            }

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.CartId == cart.CartId && ci.VariantId == variantId);

            if (cartItem != null)
            {
                cartItem.Quantity += quantity;
            }
            else
            {
                cartItem = new CartItem
                {
                    CartId = cart.CartId,
                    VariantId = variantId,
                    Quantity = quantity
                };
                _context.CartItems.Add(cartItem);
            }

            try
            {
                await _context.SaveChangesAsync();
                int newCartCount = await GetCartItemCountAsync(cart.CartId);
                return Json(new { success = true, message = "Thêm sản phẩm thành công!", newCount = newCartCount });
            }
            catch (DbUpdateException ex)
            {
                return Json(new { success = false, message = ex.InnerException?.Message ?? ex.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: /Cart/Index
        public async Task<IActionResult> Index()
        {
            var cart = await GetOrCreateCartAsync();
            List<CartItem> cartItems = new List<CartItem>();
            decimal totalAmount = 0;

            if (cart != null)
            {
                cartItems = await _context.CartItems
                    .Where(ci => ci.CartId == cart.CartId)
                    .Include(ci => ci.Variant).ThenInclude(v => v!.Product)
                    .Include(ci => ci.Variant).ThenInclude(v => v!.ProductImages)
                    .ToListAsync();

                totalAmount = cartItems.Sum(ci => ci.Quantity * ci.Variant!.Price);
            }

            ViewBag.TotalAmount = totalAmount;
            return View(cartItems);
        }

        // POST: /Cart/UpdateQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int newQuantity)
        {
            if (newQuantity <= 0) return await RemoveFromCart(cartItemId);

            var cartItem = await _context.CartItems.Include(ci => ci.Variant).FirstOrDefaultAsync(ci => ci.CartItemId == cartItemId);
            if (cartItem != null)
            {
                if (newQuantity > cartItem.Variant!.StockQuantity)
                {
                    TempData["ErrorMessage"] = "Sản phẩm không đủ số lượng trong kho.";
                }
                else
                {
                    cartItem.Quantity = newQuantity;
                    _context.Update(cartItem);
                    await _context.SaveChangesAsync();
                }
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/RemoveFromCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromCart(int cartItemId)
        {
            var cartItem = await _context.CartItems.FindAsync(cartItemId);
            if (cartItem != null)
            {
                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // --- HÀM HELPER LẤY GIỎ HÀNG CHO GUEST HOẶC USER ---
        private async Task<Cart> GetOrCreateCartAsync()
        {
            Cart? cart = null;
            string? userId = null;

            // 1. Nếu đã đăng nhập -> Tìm theo UserId
            if (User.Identity?.IsAuthenticated == true)
            {
                userId = _userManager.GetUserId(User);
                cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            }
            // 2. Nếu chưa đăng nhập -> Tìm theo SessionId (Cookie)
            else
            {
                var sessionId = HttpContext.Session.GetString("CartSessionId");
                if (!string.IsNullOrEmpty(sessionId))
                {
                    cart = await _context.Carts.FirstOrDefaultAsync(c => c.SessionId == sessionId);
                }
            }

            // 3. Nếu chưa có giỏ -> Tạo mới
            if (cart == null)
            {
                cart = new Cart { CreatedAt = DateTime.Now };

                if (userId != null)
                {
                    cart.UserId = userId; // Gán cho User
                }
                else
                {
                    // Tạo Session ID mới cho khách vãng lai
                    var sessionId = Guid.NewGuid().ToString();
                    HttpContext.Session.SetString("CartSessionId", sessionId);
                    cart.SessionId = sessionId;
                }

                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }
            return cart;
        }

        private async Task<int> GetCartItemCountAsync(int cartId)
        {
            return await _context.CartItems
                .Where(ci => ci.CartId == cartId)
                .SumAsync(ci => ci.Quantity);
        }
    }
}