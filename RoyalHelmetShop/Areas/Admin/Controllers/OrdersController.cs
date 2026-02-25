using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity.UI.Services; // 1. Thêm thư viện Email
using System;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    // Kế thừa AdminBaseController để bảo mật
    public class OrdersController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly IEmailSender _emailSender; // 2. Khai báo Service

        // Inject IEmailSender vào Constructor
        public OrdersController(RoyalHelmetDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
        }

        // GET: Admin/Orders
        public async Task<IActionResult> Index(string searchEmail)
        {
            // Lưu từ khóa tìm kiếm để hiển thị lại trên View
            ViewData["CurrentFilter"] = searchEmail;

            // Lấy danh sách đơn hàng từ DB (Queryable để chưa chạy lệnh SQL ngay)
            var orders = _context.Orders.AsQueryable();

            // Nếu có từ khóa tìm kiếm -> Lọc theo Email
            if (!string.IsNullOrEmpty(searchEmail))
            {
                // Trim() để cắt khoảng trắng thừa
                searchEmail = searchEmail.Trim();
                orders = orders.Where(o => o.ReceiverEmail != null && o.ReceiverEmail.Contains(searchEmail));
            }

            // Sắp xếp đơn mới nhất lên đầu và trả về View
            return View(await orders.OrderByDescending(o => o.OrderDate).ToListAsync());
        }

        // GET: Admin/Orders/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(m => m.OrderId == id);

            if (order == null)
            {
                return NotFound();
            }

            var orderItems = await _context.OrderItems
                .Where(oi => oi.OrderId == id)
                .Include(oi => oi.Variant)
                .ThenInclude(v => v!.Product)
                .ToListAsync();

            // ==== TÍNH TOÁN HIỂN THỊ ====
            decimal subTotal = orderItems.Sum(oi => oi.LineTotal);
            decimal discountAmount = subTotal - order.TotalAmount;

            ViewBag.SubTotal = subTotal;
            ViewBag.DiscountAmount = discountAmount;

            ViewBag.OrderItems = orderItems;
            return View(order);
        }

        // POST: Admin/Orders/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int orderId, string status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
            {
                return NotFound();
            }

            // Chỉ xử lý nếu trạng thái có thay đổi
            if (!string.IsNullOrEmpty(status) && order.OrderStatus != status)
            {
                order.OrderStatus = status;
                _context.Update(order);
                await _context.SaveChangesAsync();

                // ==== BẮT ĐẦU LOGIC GỬI EMAIL TỰ ĐỘNG ====
                // Kiểm tra xem đơn hàng có email người nhận không
                if (!string.IsNullOrEmpty(order.ReceiverEmail))
                {
                    try
                    {
                        string emailSubject = "";
                        string emailBody = "";
                        bool shouldSend = false;

                        // Cấu hình nội dung email theo trạng thái mới
                        switch (status)
                        {
                            case "SHIPPED": // Đang giao hàng
                                shouldSend = true;
                                emailSubject = $"[RoyalHelmet] Đơn hàng #{order.OrderCode} đang được vận chuyển";
                                emailBody = $"Xin chào {order.ReceiverName},<br/><br/>" +
                                            $"Đơn hàng <b>{order.OrderCode}</b> của bạn đã được bàn giao cho đơn vị vận chuyển.<br/>" +
                                            $"Vui lòng chú ý điện thoại để nhận hàng.<br/><br/>" +
                                            $"Cảm ơn bạn đã mua sắm tại Royal Helmet!";
                                break;

                            case "DELIVERED": // Giao thành công
                                shouldSend = true;
                                emailSubject = $"[RoyalHelmet] Giao hàng thành công #{order.OrderCode}";
                                emailBody = $"Xin chào {order.ReceiverName},<br/><br/>" +
                                            $"Đơn hàng <b>{order.OrderCode}</b> đã được giao thành công.<br/>" +
                                            $"Hy vọng bạn hài lòng với sản phẩm.<br/><br/>" +
                                            $"Trân trọng!";
                                break;

                            case "CANCELLED": // Đã hủy
                                shouldSend = true;
                                emailSubject = $"[RoyalHelmet] Đơn hàng #{order.OrderCode} đã bị hủy";
                                emailBody = $"Xin chào {order.ReceiverName},<br/><br/>" +
                                            $"Đơn hàng <b>{order.OrderCode}</b> của bạn đã bị hủy.<br/>" +
                                            $"Nếu đây là sự nhầm lẫn, vui lòng liên hệ với chúng tôi ngay lập tức.<br/><br/>" +
                                            $"Hotline: 0903 89 14 99";
                                break;
                        }

                        // Gửi email (Bọc trong try-catch để không làm crash Admin nếu lỗi mạng)
                        if (shouldSend)
                        {
                            await _emailSender.SendEmailAsync(order.ReceiverEmail, emailSubject, emailBody);
                        }
                    }
                    catch (Exception)
                    {
                        // Có thể ghi log lỗi ở đây nếu muốn (vd: _logger.LogError...)
                        // Nhưng quan trọng là không throw exception để Admin vẫn cập nhật được trạng thái
                    }
                }
                // ==== KẾT THÚC LOGIC EMAIL ====
            }

            return RedirectToAction(nameof(Details), new { id = orderId });
        }
    }
}