using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace RoyalHelmetShop.Controllers
{
    public class HomeController : Controller
    {
        private readonly RoyalHelmetDbContext _context;

        public HomeController(RoyalHelmetDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Lấy Banners (Giữ nguyên)
            var banners = await _context.Banners.OrderBy(b => b.SortOrder).ToListAsync();

            // 2. Lấy 6 sản phẩm mới nhất
            var newProducts = await _context.Products
                                .Include(p => p.Category)
                                .Include(p => p.ProductVariants.Where(v => v.Status == "ACTIVE"))
                                    .ThenInclude(v => v.ProductImages)
                                    .Include(p => p.Reviews.Where(r => r.Status == "VISIBLE"))
                                .Where(p => p.Status == "ACTIVE")
                                .OrderByDescending(p => p.CreatedAt)
                                .Take(6)
                                .ToListAsync();

            // 3. Lấy 4 Sản phẩm Bán chạy nhất
            var topProductIds = await _context.OrderItems
                .Include(oi => oi.Order)
                .Where(oi => oi.Order.OrderStatus == "DELIVERED")
                .Include(oi => oi.Variant)
                // SỬA 2: Đảm bảo chỉ tính các biến thể ACTIVE
                .Where(oi => oi.Variant.Status == "ACTIVE")
                .GroupBy(oi => oi.Variant.ProductId)
                .Select(g => new {
                    ProductId = g.Key,
                    TotalSold = g.Sum(oi => oi.Quantity)
                })
                .OrderByDescending(x => x.TotalSold)
                .Take(4)
                .Select(x => x.ProductId)
                .ToListAsync();

            var bestSellerProducts = new List<Product>();
            foreach (var id in topProductIds)
            {
                var product = await _context.Products
                    .Where(p => p.ProductId == id)
                    .Include(p => p.Category)
                    .Include(p => p.ProductVariants.Where(v => v.Status == "ACTIVE"))
                        .ThenInclude(v => v.ProductImages)
                        .Include(p => p.Reviews.Where(r => r.Status == "VISIBLE"))
                    .FirstOrDefaultAsync();

                if (product != null)
                {
                    bestSellerProducts.Add(product);
                }
            }

            // 4. Gửi 3 danh sách này qua ViewBag
            ViewBag.Banners = banners;
            ViewBag.NewProducts = newProducts;
            ViewBag.BestSellerProducts = bestSellerProducts;

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}