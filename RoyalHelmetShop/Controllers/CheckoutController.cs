using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Stripe;
using Stripe.Checkout;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Http;

namespace RoyalHelmetShop.Controllers
{
    // GỠ BỎ [Authorize] Ở LỚP ĐỂ CHO PHÉP KHÁCH VÃNG LAI TRUY CẬP
    public class CheckoutController : Controller
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly IEmailSender _emailSender;

        public CheckoutController(RoyalHelmetDbContext context,
                                UserManager<ApplicationUser> userManager,
                                IConfiguration configuration,
                                IEmailSender emailSender)
        {
            _context = context;
            _userManager = userManager;
            _configuration = configuration;
            _emailSender = emailSender;
        }

        // ============================================================
        // HÀM HELPER: LẤY GIỎ HÀNG (USER ĐĂNG NHẬP HOẶC KHÁCH VÃNG LAI)
        // ============================================================
        private async Task<Cart?> GetCartAsync()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = _userManager.GetUserId(User);
                return await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            }
            else
            {
                var sessionId = HttpContext.Session.GetString("CartSessionId");
                if (!string.IsNullOrEmpty(sessionId))
                {
                    return await _context.Carts.FirstOrDefaultAsync(c => c.SessionId == sessionId);
                }
            }
            return null;
        }

        // ============================================================
        // GET: /Checkout/Index - TRANG THANH TOÁN
        // ============================================================
        public async Task<IActionResult> Index()
        {
            // Lấy giỏ hàng (hỗ trợ cả User và Guest)
            var cart = await GetCartAsync();
            if (cart == null) return RedirectToAction("Index", "Cart");

            var cartItems = await GetCartItemsWithDetailsAsync(cart.CartId);
            if (!cartItems.Any()) return RedirectToAction("Index", "Cart");

            var (subTotal, discountAmount, totalAmount) = await RecalculateTotals(cartItems);

            var viewModel = new CheckoutViewModel
            {
                CartItems = cartItems,
                SubTotalAmount = subTotal,
                DiscountAmount = discountAmount,
                TotalAmount = totalAmount,
                AppliedPromoCode = HttpContext.Session.GetString("AppliedPromoCode")
            };

            // Nếu User đăng nhập -> Điền sẵn thông tin từ địa chỉ mặc định
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                var defaultAddress = await _context.CustomerAddresses
                    .FirstOrDefaultAsync(a => a.UserId == user.Id && a.IsDefaultShipping);

                viewModel.ReceiverEmail = user.Email;

                if (defaultAddress != null)
                {
                    viewModel.ReceiverName = defaultAddress.ReceiverName;
                    viewModel.ReceiverPhoneNumber = defaultAddress.ReceiverPhoneNumber;
                    viewModel.ShippingAddress = defaultAddress.FullAddress;
                }
            }
            // Nếu khách vãng lai -> Form để trống, họ tự điền

            return View(viewModel);
        }

        // ============================================================
        // POST: /Checkout/PlaceOrder - ĐẶT HÀNG
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(CheckoutViewModel viewModel, string paymentMethod)
        {
            // Lấy giỏ hàng (hỗ trợ cả Guest)
            var cart = await GetCartAsync();
            if (cart == null) return RedirectToAction("Index", "Cart");

            var cartItems = await GetCartItemsWithDetailsAsync(cart.CartId);

            if (!ModelState.IsValid || !cartItems.Any())
            {
                var (subTotal, discountAmount, totalAmount) = await RecalculateTotals(cartItems);
                viewModel.CartItems = cartItems;
                viewModel.SubTotalAmount = subTotal;
                viewModel.DiscountAmount = discountAmount;
                viewModel.TotalAmount = totalAmount;
                viewModel.AppliedPromoCode = HttpContext.Session.GetString("AppliedPromoCode");
                return View("Index", viewModel);
            }

            var (subTotalFinal, discountAmountFinal, finalTotal) = await RecalculateTotals(cartItems);
            var user = await _userManager.GetUserAsync(User);

            // Tạo đơn hàng (UserId có thể NULL nếu là Guest)
            var order = new Order
            {
                UserId = user?.Id, // NULL nếu khách vãng lai
                OrderCode = $"RH-{DateTime.Now.Ticks}",
                OrderDate = DateTime.Now,
                ReceiverName = viewModel.ReceiverName,
                ReceiverPhoneNumber = viewModel.ReceiverPhoneNumber,
                ReceiverEmail = viewModel.ReceiverEmail,
                ShippingAddress = viewModel.ShippingAddress,
                Notes = viewModel.Notes,
                TotalAmount = finalTotal,
                OrderStatus = "PENDING"
            };

            if (paymentMethod == "COD")
            {
                order.OrderStatus = "PENDING";
            }
            else if (paymentMethod == "Stripe")
            {
                order.OrderStatus = "PENDING_PAYMENT";
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // XỬ LÝ THANH TOÁN COD
            if (paymentMethod == "COD")
            {
                bool codSuccess = await CompleteOrderProcessing(order, cartItems);

                if (codSuccess)
                {
                    HttpContext.Session.Remove("AppliedPromoCode");

                    // Gửi email xác nhận (cho cả User và Guest)
                    if (!string.IsNullOrEmpty(order.ReceiverEmail))
                    {
                        var emailSubject = $"Xác nhận Đơn hàng #{order.OrderCode}";
                        var emailBody = $"Cảm ơn bạn đã đặt hàng. Đơn hàng của bạn (Thanh toán COD) trị giá {order.TotalAmount.ToString("N0")} VNĐ đang được xử lý.";
                        await _emailSender.SendEmailAsync(order.ReceiverEmail, emailSubject, emailBody);
                    }

                    return RedirectToAction("OrderSuccess");
                }
                else
                {
                    TempData["ErrorMessage"] = "Một số sản phẩm không đủ hàng.";
                    return RedirectToAction("Index", "Cart");
                }
            }
            // XỬ LÝ THANH TOÁN STRIPE
            else if (paymentMethod == "Stripe")
            {
                var baseUrl = _configuration["BaseUrl"] ?? "https://localhost:7055";

                var lineItems = new List<SessionLineItemOptions>();
                foreach (var item in cartItems)
                {
                    lineItems.Add(new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmount = (long)item.Variant!.Price, // ĐÃ SỬA: Bỏ *100 vì VNĐ
                            Currency = "vnd",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = item.Variant!.Product.ProductName,
                            },
                        },
                        Quantity = item.Quantity,
                    });
                }

                var options = new SessionCreateOptions
                {
                    PaymentMethodTypes = new List<string> { "card" },
                    LineItems = lineItems,
                    Mode = "payment",
                    SuccessUrl = $"{baseUrl}/Checkout/PaymentSuccess?orderCode={order.OrderCode}",
                    CancelUrl = $"{baseUrl}/Checkout/PaymentCancel?orderCode={order.OrderCode}",
                };

                // Áp dụng giảm giá nếu có
                if (discountAmountFinal > 0)
                {
                    var couponService = new CouponService();
                    var coupon = await couponService.CreateAsync(new CouponCreateOptions
                    {
                        AmountOff = (long)discountAmountFinal, // ĐÃ SỬA: Bỏ *100 vì VNĐ
                        Currency = "vnd",
                        Duration = "once"
                    });

                    options.Discounts = new List<SessionDiscountOptions>
                    {
                        new SessionDiscountOptions { Coupon = coupon.Id }
                    };
                }

                var service = new SessionService();
                Session session = await service.CreateAsync(options);

                Response.Headers["Location"] = session.Url;
                return new StatusCodeResult(303);
            }

            return RedirectToAction("Index", "Home");
        }

        // ============================================================
        // GET: /Checkout/PaymentSuccess - THANH TOÁN STRIPE THÀNH CÔNG
        // ============================================================
        public async Task<IActionResult> PaymentSuccess(string orderCode)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderCode == orderCode);
            if (order == null || order.OrderStatus != "PENDING_PAYMENT")
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng hoặc đơn hàng đã xử lý.";
                return RedirectToAction("Index", "Home");
            }

            // Tìm giỏ hàng dựa vào User hoặc Session
            Cart? cart = null;
            if (!string.IsNullOrEmpty(order.UserId))
            {
                cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == order.UserId);
            }
            else
            {
                var sessionId = HttpContext.Session.GetString("CartSessionId");
                if (!string.IsNullOrEmpty(sessionId))
                {
                    cart = await _context.Carts.FirstOrDefaultAsync(c => c.SessionId == sessionId);
                }
            }

            if (cart == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy giỏ hàng sau khi thanh toán.";
                return RedirectToAction("Index", "Home");
            }

            var cartItems = await GetCartItemsWithDetailsAsync(cart.CartId);

            bool success = await CompleteOrderProcessing(order, cartItems, "PAID");

            if (success)
            {
                HttpContext.Session.Remove("AppliedPromoCode");

                // Gửi email xác nhận thanh toán (cho cả User và Guest)
                if (!string.IsNullOrEmpty(order.ReceiverEmail))
                {
                    var emailSubject = $"Đã thanh toán Đơn hàng #{order.OrderCode}";
                    var emailBody = $"Cảm ơn bạn đã đặt hàng. Đơn hàng trị giá {order.TotalAmount.ToString("N0")} VNĐ của bạn đã được thanh toán thành công qua Stripe.";
                    await _emailSender.SendEmailAsync(order.ReceiverEmail, emailSubject, emailBody);
                }

                return RedirectToAction("OrderSuccess");
            }
            else
            {
                TempData["ErrorMessage"] = "Lỗi khi xử lý đơn hàng sau thanh toán (hết hàng). Vui lòng liên hệ Admin.";
                return RedirectToAction("Index", "Cart");
            }
        }

        // ============================================================
        // GET: /Checkout/PaymentCancel - HỦY THANH TOÁN STRIPE
        // ============================================================
        public async Task<IActionResult> PaymentCancel(string orderCode)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderCode == orderCode);
            if (order != null && order.OrderStatus == "PENDING_PAYMENT")
            {
                // Tùy chọn: Xóa đơn hàng hoặc để Admin xử lý
                // _context.Orders.Remove(order);
                // await _context.SaveChangesAsync();
            }
            TempData["ErrorMessage"] = "Thanh toán đã bị hủy. Giỏ hàng của bạn vẫn còn nguyên.";
            return RedirectToAction("Index", "Cart");
        }

        // ============================================================
        // GET: /Checkout/OrderSuccess - TRANG ĐẶT HÀNG THÀNH CÔNG
        // ============================================================
        public IActionResult OrderSuccess()
        {
            return View();
        }

        // ============================================================
        // POST: /Checkout/ApplyPromoCode - ÁP DỤNG MÃ GIẢM GIÁ
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyPromoCode(CheckoutViewModel viewModel, string promoCode)
        {
            var cart = await GetCartAsync();
            if (cart == null) return RedirectToAction("Index", "Cart");

            var cartItems = await GetCartItemsWithDetailsAsync(cart.CartId);
            var subTotal = cartItems.Sum(ci => ci.Quantity * ci.Variant!.Price);
            var promo = await ValidatePromoCode(promoCode, subTotal);

            if (promo.IsValid)
            {
                HttpContext.Session.SetString("AppliedPromoCode", promoCode);
                TempData["SuccessMessage"] = "Áp dụng mã giảm giá thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = promo.ErrorMessage;
            }

            var (subTotalNew, discountAmountNew, totalAmountNew) = await RecalculateTotals(cartItems);
            viewModel.CartItems = cartItems;
            viewModel.SubTotalAmount = subTotalNew;
            viewModel.DiscountAmount = discountAmountNew;
            viewModel.TotalAmount = totalAmountNew;
            viewModel.AppliedPromoCode = HttpContext.Session.GetString("AppliedPromoCode");

            return View("Index", viewModel);
        }

        // ============================================================
        // POST: /Checkout/RemovePromoCode - XÓA MÃ GIẢM GIÁ
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePromoCode(CheckoutViewModel viewModel)
        {
            HttpContext.Session.Remove("AppliedPromoCode");
            TempData["SuccessMessage"] = "Đã xóa mã giảm giá.";

            var cart = await GetCartAsync();
            if (cart == null) return RedirectToAction("Index", "Cart");

            var cartItems = await GetCartItemsWithDetailsAsync(cart.CartId);
            var (subTotalNew, discountAmountNew, totalAmountNew) = await RecalculateTotals(cartItems);

            viewModel.CartItems = cartItems;
            viewModel.SubTotalAmount = subTotalNew;
            viewModel.DiscountAmount = discountAmountNew;
            viewModel.TotalAmount = totalAmountNew;
            viewModel.AppliedPromoCode = null;

            return View("Index", viewModel);
        }

        // ============================================================
        // GET: /Checkout/Details - XEM CHI TIẾT ĐƠN HÀNG (CHỈ USER)
        // ============================================================
        [Authorize]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Variant!)
                        .ThenInclude(v => v.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null) return NotFound();
            if (order.UserId != user.Id) return Forbid();

            decimal subTotal = order.OrderItems.Sum(oi => oi.LineTotal);
            decimal discountAmount = subTotal - order.TotalAmount;
            ViewBag.SubTotal = subTotal;
            ViewBag.DiscountAmount = discountAmount;

            return View(order);
        }

        // ============================================================
        // HÀM HELPER: VALIDATE MÃ GIẢM GIÁ
        // ============================================================
        private async Task<(bool IsValid, decimal DiscountAmount, string? ErrorMessage)> ValidatePromoCode(string promoCode, decimal subTotal)
        {
            var promo = await _context.Promotions.FirstOrDefaultAsync(p => p.PromoCode == promoCode);
            if (promo == null) return (false, 0, "Mã giảm giá không tồn tại.");
            if (promo.StartDate > DateTime.Now) return (false, 0, "Mã giảm giá chưa đến ngày bắt đầu.");
            if (promo.EndDate < DateTime.Now) return (false, 0, "Mã giảm giá đã hết hạn.");

            decimal discountAmount = 0;
            if (promo.PromotionType == "PERCENTAGE")
            {
                discountAmount = subTotal * (promo.Value / 100);
            }
            else if (promo.PromotionType == "FIXED_AMOUNT")
            {
                discountAmount = promo.Value;
                if (discountAmount > subTotal) discountAmount = subTotal;
            }
            return (true, discountAmount, null);
        }

        // ============================================================
        // HÀM HELPER: TÍNH LẠI TỔNG TIỀN (BAO GỒM GIẢM GIÁ)
        // ============================================================
        private async Task<(decimal SubTotal, decimal DiscountAmount, decimal TotalAmount)> RecalculateTotals(List<CartItem> cartItems)
        {
            var subTotal = cartItems.Sum(ci => ci.Quantity * ci.Variant!.Price);
            decimal discountAmount = 0;
            string? appliedCode = HttpContext.Session.GetString("AppliedPromoCode");

            if (!string.IsNullOrEmpty(appliedCode))
            {
                var promo = await ValidatePromoCode(appliedCode, subTotal);
                if (promo.IsValid)
                {
                    discountAmount = promo.DiscountAmount;
                }
            }
            return (subTotal, discountAmount, subTotal - discountAmount);
        }

        // ============================================================
        // HÀM HELPER: LẤY CART ITEMS KÈM CHI TIẾT VARIANT/PRODUCT
        // ============================================================
        private async Task<List<CartItem>> GetCartItemsWithDetailsAsync(int cartId)
        {
            return await _context.CartItems
                .Where(ci => ci.CartId == cartId)
                .Include(ci => ci.Variant)
                    .ThenInclude(v => v!.Product)
                .Include(ci => ci.Variant)
                    .ThenInclude(v => v!.ProductImages)
                .ToListAsync();
        }

        // ============================================================
        // HÀM HELPER: XỬ LÝ HOÀN TẤT ĐƠN HÀNG (LƯU SNAPSHOT, TRỪ KHO, XÓA GIỎ)
        // ============================================================
        private async Task<bool> CompleteOrderProcessing(Order order, List<CartItem> cartItems, string newStatus = "PENDING")
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. Kiểm tra tồn kho
                foreach (var item in cartItems)
                {
                    if (item.Variant == null) continue;

                    if (item.Quantity > item.Variant.StockQuantity)
                    {
                        await transaction.RollbackAsync();
                        return false;
                    }
                }

                // 2. Lưu OrderItems (KÈM SNAPSHOT)
                foreach (var item in cartItems)
                {
                    if (item.Variant == null) continue;

                    // Lấy ảnh đại diện an toàn
                    string snapshotImg = "/images/placeholder.jpg";
                    if (item.Variant.ProductImages != null && item.Variant.ProductImages.Any())
                    {
                        var cover = item.Variant.ProductImages.FirstOrDefault(p => p.IsCover);
                        snapshotImg = cover?.ImageUrl ?? item.Variant.ProductImages.First().ImageUrl;
                    }

                    // Lấy tên sản phẩm an toàn
                    string productName = item.Variant.Product?.ProductName ?? "Sản phẩm (Lỗi tên)";

                    var orderItem = new OrderItem
                    {
                        OrderId = order.OrderId,
                        VariantId = item.VariantId,
                        Quantity = item.Quantity,
                        UnitPrice = item.Variant.Price,
                        LineTotal = item.Quantity * item.Variant.Price,
                        SnapshotProductName = productName,
                        SnapshotColor = item.Variant.Color,
                        SnapshotSize = item.Variant.Size,
                        SnapshotImage = snapshotImg
                    };
                    _context.OrderItems.Add(orderItem);

                    // 3. Trừ Tồn Kho
                    var variant = item.Variant;
                    variant.StockQuantity -= item.Quantity;
                    _context.ProductVariants.Update(variant);
                }

                // 4. Xóa Giỏ hàng
                _context.CartItems.RemoveRange(cartItems);

                // 5. Cập nhật trạng thái đơn
                order.OrderStatus = newStatus;
                _context.Orders.Update(order);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return false;
            }
        }
    }
}