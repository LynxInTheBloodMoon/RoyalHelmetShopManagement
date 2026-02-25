using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System;
using System.Collections.Generic; // Thêm
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    public class HomeController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(RoyalHelmetDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            // 1. KPI Cards
            decimal totalRevenue = await _context.Orders
                .Where(o => o.OrderStatus == "DELIVERED")
                .SumAsync(o => o.TotalAmount);

            int totalOrders = await _context.Orders.CountAsync();
            int pendingOrders = await _context.Orders.CountAsync(o => o.OrderStatus == "PENDING");

            // Đếm khách hàng
            var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Customer");
            int totalCustomers = 0;
            if (customerRole != null)
            {
                totalCustomers = await _context.UserRoles.CountAsync(ur => ur.RoleId == customerRole.Id);
            }

            // 2. Recent Orders
            var recentOrders = await _context.Orders
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            // 3. Chart: Doanh thu 7 ngày (Daily)
            var chartLabels = new List<string>();
            var chartData = new List<decimal>();
            var today = DateTime.Today;

            // Lấy dữ liệu thô từ DB trước (để tránh lỗi translate DateTime bên SQL)
            var rawData7Days = await _context.Orders
                .Where(o => o.OrderStatus == "DELIVERED" && o.OrderDate >= today.AddDays(-6))
                .Select(o => new { o.OrderDate, o.TotalAmount })
                .ToListAsync();

            for (int i = 6; i >= 0; i--)
            {
                var date = today.AddDays(-i);
                chartLabels.Add(date.ToString("dd/MM"));

                // Tính tổng trong bộ nhớ (Memory)
                var total = rawData7Days
                    .Where(o => o.OrderDate.Date == date)
                    .Sum(o => o.TotalAmount);

                chartData.Add(total);
            }

            // 4. Chart: Doanh thu theo Tháng (Monthly)
            var rawDataYear = await _context.Orders
                .Where(o => o.OrderStatus == "DELIVERED" && o.OrderDate.Year == DateTime.Now.Year)
                .Select(o => new { o.OrderDate.Month, o.TotalAmount }) // Chỉ lấy tháng và tiền
                .ToListAsync();

            var monthlyLabels = new List<string>();
            var monthlyValues = new List<decimal>();

            for (int i = 1; i <= 12; i++)
            {
                monthlyLabels.Add("T" + i);
                var monthTotal = rawDataYear.Where(o => o.Month == i).Sum(o => o.TotalAmount);
                monthlyValues.Add(monthTotal);
            }

            // 5. Chart: Top 5 Sản phẩm
            var topProducts = await _context.OrderItems
                .Include(oi => oi.Order)
                .Where(oi => oi.Order.OrderStatus == "DELIVERED")
                .GroupBy(oi => oi.SnapshotProductName)
                .Select(g => new { Name = g.Key, Revenue = g.Sum(oi => oi.LineTotal) })
                .OrderByDescending(x => x.Revenue)
                .Take(5)
                .ToListAsync();

            var topProductLabels = topProducts.Select(x => x.Name ?? "Unknown").ToList();
            var topProductValues = topProducts.Select(x => x.Revenue).ToList();

            // ==== THÊM MỚI: BIỂU ĐỒ DOANH THU THEO QUÝ (Quarterly) ====
            // Sử dụng lại rawDataYear (dữ liệu cả năm) để tính toán, đỡ phải query lại DB
            var quarterlyLabels = new List<string> { "Quý 1", "Quý 2", "Quý 3", "Quý 4" };
            var quarterlyValues = new List<decimal>();

            // Quý 1: Tháng 1,2,3
            quarterlyValues.Add(rawDataYear.Where(o => o.Month >= 1 && o.Month <= 3).Sum(o => o.TotalAmount));
            // Quý 2: Tháng 4,5,6
            quarterlyValues.Add(rawDataYear.Where(o => o.Month >= 4 && o.Month <= 6).Sum(o => o.TotalAmount));
            // Quý 3: Tháng 7,8,9
            quarterlyValues.Add(rawDataYear.Where(o => o.Month >= 7 && o.Month <= 9).Sum(o => o.TotalAmount));
            // Quý 4: Tháng 10,11,12
            quarterlyValues.Add(rawDataYear.Where(o => o.Month >= 10 && o.Month <= 12).Sum(o => o.TotalAmount));

            var lowStockItems = await _context.ProductVariants
    .Include(v => v.Product)
    .Where(v => v.StockQuantity < 10 && v.StockQuantity > 0 && v.Status == "ACTIVE") // Chỉ lấy hàng đang bán
    .OrderBy(v => v.StockQuantity)
    .Take(5)
    .ToListAsync();

            // ==== THÊM MỚI 2: Thống kê tỷ lệ trạng thái đơn hàng ====
            var statusStats = await _context.Orders
                .GroupBy(o => o.OrderStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            var statusLabels = statusStats.Select(s => s.Status).ToList();
            var statusData = statusStats.Select(s => s.Count).ToList();
            // ==== ĐÓNG GÓI MODEL ====
            var viewModel = new DashboardViewModel
            {
                TotalRevenue = totalRevenue,
                TotalOrders = totalOrders,
                PendingOrders = pendingOrders,
                TotalCustomers = totalCustomers,
                RecentOrders = recentOrders,
                ChartLabels = chartLabels,
                ChartData = chartData,
                MonthlyRevenueLabels = monthlyLabels,
                MonthlyRevenueData = monthlyValues,
                TopProductsLabels = topProductLabels,
                TopProductsData = topProductValues,
                // Dữ liệu mới
                QuarterlyLabels = quarterlyLabels,
                QuarterlyData = quarterlyValues,
                LowStockItems = lowStockItems,
                OrderStatusLabels = statusLabels,
                OrderStatusData = statusData

            };

            return View(viewModel);
        }
    }
}