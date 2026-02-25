using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    public class ReviewsController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;

        public ReviewsController(RoyalHelmetDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Reviews
        public async Task<IActionResult> Index(string statusFilter, string searchString)
        {
            // Lưu lại các giá trị lọc để hiển thị lại trên View
            ViewData["CurrentStatus"] = statusFilter;
            ViewData["CurrentFilter"] = searchString;

            var reviews = _context.Reviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .AsQueryable();

            // 1. Lọc theo trạng thái (Hiện/Ẩn)
            if (!string.IsNullOrEmpty(statusFilter))
            {
                reviews = reviews.Where(r => r.Status == statusFilter);
            }

            // 2. Tìm kiếm theo Tên sản phẩm (MỚI)
            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                reviews = reviews.Where(r => r.Product.ProductName.Contains(searchString));
            }

            // Sắp xếp mới nhất lên đầu
            return View(await reviews.OrderByDescending(r => r.CreatedAt).ToListAsync());
        }

        // GET: Admin/Reviews/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var review = await _context.Reviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .Include(r => r.ReviewImages)
                .FirstOrDefaultAsync(m => m.ReviewID == id);

            if (review == null) return NotFound();

            return View(review);
        }

        // POST: Admin/Reviews/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null) return NotFound();

            // Đảo trạng thái: VISIBLE <-> HIDDEN
            review.Status = review.Status == "VISIBLE" ? "HIDDEN" : "VISIBLE";

            _context.Update(review);
            await _context.SaveChangesAsync();

            TempData["AlertMessage"] = $"Đã thay đổi trạng thái đánh giá thành: {review.Status}";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Reviews/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review != null)
            {
                _context.Reviews.Remove(review);
                await _context.SaveChangesAsync();
                TempData["AlertMessage"] = "Đã xóa đánh giá vĩnh viễn.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}