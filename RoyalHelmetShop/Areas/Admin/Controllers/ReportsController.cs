using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;

        public ReportsController(RoyalHelmetDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Reports
        public IActionResult Index()
        {
            return View();
        }

        // POST: Báo cáo Doanh thu
        [HttpPost]
        public async Task<IActionResult> RevenueReport(DateTime startDate, DateTime endDate)
        {
            endDate = endDate.Date.AddDays(1).AddTicks(-1);

            var orders = await _context.Orders
                .Where(o => o.OrderStatus == "DELIVERED" && o.OrderDate >= startDate && o.OrderDate <= endDate)
                .OrderBy(o => o.OrderDate)
                .ToListAsync();

            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.TotalRevenue = orders.Sum(o => o.TotalAmount);

            // ==== THÊM MỚI: CHUẨN BỊ DỮ LIỆU BIỂU ĐỒ ====
            // Gom nhóm theo Ngày để vẽ biểu đồ diễn biến
            var chartData = orders
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new
                {
                    Date = g.Key.ToString("dd/MM"),
                    Revenue = g.Sum(o => o.TotalAmount)
                })
                .ToList();

            ViewBag.ChartLabels = chartData.Select(x => x.Date).ToList();
            ViewBag.ChartValues = chartData.Select(x => x.Revenue).ToList();
            // ============================================

            return View("RevenueReport", orders);
        }
        // POST: Báo cáo Tồn kho (Sắp xếp theo số lượng tăng dần)
        [HttpPost]
        public async Task<IActionResult> InventoryReport()
        {
            // Lấy tất cả biến thể, kèm theo tên sản phẩm cha
            var variants = await _context.ProductVariants
                .Include(v => v.Product)
                .Include(v => v.ProductImages)
                .OrderBy(v => v.StockQuantity) // Sắp xếp: Ít hàng nhất lên đầu (Cần nhập gấp)
                .ToListAsync();

            return View("InventoryReport", variants);
        }
    }
}