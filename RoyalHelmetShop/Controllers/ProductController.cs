using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace RoyalHelmetShop.Controllers
{
    public class ProductController : Controller
    {
        private readonly RoyalHelmetDbContext _context;

        public ProductController(RoyalHelmetDbContext context)
        {
            _context = context;
        }

        // GET: /san-pham/mu-fullface-demo
        [Route("san-pham/{slug}")]
        public async Task<IActionResult> Details(string slug)
        {
            if (string.IsNullOrEmpty(slug))
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                // 1. Chỉ Include các biến thể ACTIVE
                .Include(p => p.ProductVariants.Where(v => v.Status == "ACTIVE"))
                    .ThenInclude(v => v.ProductImages)

                // 2. ==== THÊM MỚI: INCLUDE REVIEWS ====
                .Include(p => p.Reviews.Where(r => r.Status == "VISIBLE")) // Chỉ lấy đánh giá được hiện
                    .ThenInclude(r => r.User) // Lấy tên người đánh giá
                .Include(p => p.Reviews.Where(r => r.Status == "VISIBLE"))
                    .ThenInclude(r => r.ReviewImages) // Lấy ảnh đánh giá
                                                      // ===================================

                .FirstOrDefaultAsync(p => p.Slug == slug && p.Status == "ACTIVE");

            if (product == null)
            {
                return RedirectToAction("Index", "Home");
            }

            // Lấy 4 sản phẩm liên quan
            var relatedProducts = await _context.Products
                .Where(p => p.CategoryId == product.CategoryId && p.ProductId != product.ProductId && p.Status == "ACTIVE")
                .Include(p => p.ProductVariants.Where(v => v.Status == "ACTIVE"))
                    .ThenInclude(v => v.ProductImages)
                .Take(4)
                .ToListAsync();

            ViewBag.RelatedProducts = relatedProducts;

            return View(product);
        }

        // GET: /Product/Index (Hoặc /Product)
        public async Task<IActionResult> Index()
        {
            ViewData["CurrentCategory"] = "Tất cả sản phẩm";
            ViewBag.Categories = await _context.Categories
                                            .Where(c => c.Status == "ACTIVE")
                                            .ToListAsync();

            var products = await _context.Products
                .Where(p => p.Status == "ACTIVE")
                .Include(p => p.Category)
                // Chỉ Include các biến thể ACTIVE
                .Include(p => p.ProductVariants.Where(v => v.Status == "ACTIVE"))
                    .ThenInclude(v => v.ProductImages)
                // Include Review để nếu sau này muốn hiện sao ở trang danh sách thì có dữ liệu
                .Include(p => p.Reviews.Where(r => r.Status == "VISIBLE"))
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(products);
        }

        // GET: /danh-muc/mu-fullface
        [Route("danh-muc/{slug}")]
        public async Task<IActionResult> Category(string slug)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Slug == slug);
            if (category == null)
            {
                return RedirectToAction("Index");
            }

            ViewData["CurrentCategory"] = category.CategoryName;
            ViewBag.Categories = await _context.Categories
                                            .Where(c => c.Status == "ACTIVE")
                                            .ToListAsync();

            var products = await _context.Products
                .Where(p => p.CategoryId == category.CategoryId && p.Status == "ACTIVE")
                .Include(p => p.Category)
                // Chỉ Include các biến thể ACTIVE
                .Include(p => p.ProductVariants.Where(v => v.Status == "ACTIVE"))
                    .ThenInclude(v => v.ProductImages)
                .Include(p => p.Reviews.Where(r => r.Status == "VISIBLE"))
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View("Index", products);
        }

        // GET: /Product/Search?query=...
        [HttpGet]
        public async Task<IActionResult> Search(string query)
        {
            ViewBag.Categories = await _context.Categories
                                            .Where(c => c.Status == "ACTIVE")
                                            .ToListAsync();

            if (string.IsNullOrEmpty(query))
            {
                ViewData["CurrentCategory"] = "Tất cả sản phẩm";
                var allProducts = await _context.Products
                    .Where(p => p.Status == "ACTIVE")
                    .Include(p => p.Category)
                    .Include(p => p.ProductVariants.Where(v => v.Status == "ACTIVE")).ThenInclude(v => v.ProductImages)
                    .Include(p => p.Reviews.Where(r => r.Status == "VISIBLE"))
                    .OrderByDescending(p => p.CreatedAt)
                    .ToListAsync();

                return View("Index", allProducts);
            }

            ViewData["CurrentCategory"] = $"Kết quả tìm kiếm cho: \"{query}\"";

            var products = await _context.Products
                .Where(p => p.Status == "ACTIVE" &&
                            (p.ProductName.Contains(query) || (p.Description != null && p.Description.Contains(query))))
                .Include(p => p.Category)
                // Chỉ Include các biến thể ACTIVE
                .Include(p => p.ProductVariants.Where(v => v.Status == "ACTIVE"))
                    .ThenInclude(v => v.ProductImages)
                .Include(p => p.Reviews.Where(r => r.Status == "VISIBLE"))
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View("Index", products);
        }
    }
}