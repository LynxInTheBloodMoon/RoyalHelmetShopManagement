using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    // Cho phép cả Admin và Employee xem danh sách
    public class CategoriesController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;

        public CategoriesController(RoyalHelmetDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Categories
        // Đã cập nhật hỗ trợ Tìm kiếm
        public async Task<IActionResult> Index(string searchString)
        {
            // 1. Lưu từ khóa để hiển thị lại trên View
            ViewData["CurrentFilter"] = searchString;

            // 2. Chuẩn bị truy vấn
            var categories = _context.Categories.Include(c => c.ParentCategory).AsQueryable();

            // 3. Logic tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                categories = categories.Where(c => c.CategoryName.Contains(searchString));
            }

            // 4. Sắp xếp: Danh mục cha lên trước, sau đó đến tên
            return View(await categories
                .OrderBy(c => c.ParentCategoryId)
                .ThenBy(c => c.CategoryName)
                .ToListAsync());
        }

        // GET: Admin/Categories/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories
                .Include(c => c.ParentCategory)
                .FirstOrDefaultAsync(m => m.CategoryId == id);
            if (category == null) return NotFound();
            return View(category);
        }

        // ==== CÁC HÀM DƯỚI ĐÂY CHỈ DÀNH CHO ADMIN ====

        // GET: Admin/Categories/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            // Hiển thị Dropdown chọn Danh mục cha (Chỉ lấy danh mục ACTIVE)
            ViewData["ParentCategoryId"] = new SelectList(_context.Categories.Where(c => c.Status == "ACTIVE"), "CategoryId", "CategoryName");
            return View();
        }

        // POST: Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("CategoryName,Slug,ParentCategoryId")] Category category)
        {
            category.Status = "ACTIVE";
            ModelState.Remove("Status");
            // ModelState.Remove("ParentCategory"); // Nếu cần

            if (ModelState.IsValid)
            {
                _context.Add(category);
                await _context.SaveChangesAsync();
                TempData["AlertMessage"] = "Thêm danh mục thành công.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["ParentCategoryId"] = new SelectList(_context.Categories.Where(c => c.Status == "ACTIVE"), "CategoryId", "CategoryName", category.ParentCategoryId);
            return View(category);
        }

        // GET: Admin/Categories/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            // SỬA: Loại bỏ chính nó khỏi danh sách cha (để tránh vòng lặp vô tận: A là cha của A)
            var availableParents = _context.Categories
                                    .Where(c => c.Status == "ACTIVE" && c.CategoryId != id);

            ViewData["ParentCategoryId"] = new SelectList(availableParents, "CategoryId", "CategoryName", category.ParentCategoryId);
            return View(category);
        }

        // POST: Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [Bind("CategoryId,CategoryName,Slug,Status,ParentCategoryId")] Category category)
        {
            if (id != category.CategoryId) return NotFound();
            ModelState.Remove("Status"); // Status được quản lý riêng hoặc binding từ form

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(category);
                    await _context.SaveChangesAsync();
                    TempData["AlertMessage"] = "Cập nhật danh mục thành công.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CategoryExists(category.CategoryId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            var availableParents = _context.Categories.Where(c => c.Status == "ACTIVE" && c.CategoryId != id);
            ViewData["ParentCategoryId"] = new SelectList(availableParents, "CategoryId", "CategoryName", category.ParentCategoryId);
            return View(category);
        }

        // GET: Admin/Categories/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories
                .Include(c => c.ParentCategory)
                .FirstOrDefaultAsync(m => m.CategoryId == id);
            if (category == null) return NotFound();
            return View(category);
        }

        // POST: Admin/Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            // --- LOGIC XÓA AN TOÀN (Soft Delete vs Hard Delete) ---
            // 1. Kiểm tra xem có sản phẩm con nào không
            bool hasProducts = await _context.Products.AnyAsync(p => p.CategoryId == id);

            // 2. Kiểm tra xem có danh mục con nào không
            bool hasSubCategories = await _context.Categories.AnyAsync(c => c.ParentCategoryId == id);

            if (hasProducts || hasSubCategories)
            {
                // Nếu có liên kết -> Chuyển sang INACTIVE (Xóa mềm) để bảo toàn dữ liệu
                category.Status = "INACTIVE";
                _context.Update(category);
                TempData["AlertMessage"] = "Không thể xóa vĩnh viễn (vì có sản phẩm/danh mục con). Đã chuyển trạng thái sang 'Ẩn'.";
            }
            else
            {
                // Nếu rỗng -> Xóa cứng
                _context.Categories.Remove(category);
                TempData["AlertMessage"] = "Đã xóa danh mục thành công.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // === THÊM MỚI HÀM UPDATESTATUS (Cho Dropdown trên Index) ===
        // Hàm này giúp bạn đổi trạng thái nhanh ngay tại danh sách
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            // Nếu chuyển sang INACTIVE
            if (status == "INACTIVE")
            {
                // Có thể thêm logic ẩn luôn tất cả sản phẩm con nếu muốn
                // Hiện tại chỉ ẩn danh mục cha
            }

            category.Status = status;
            await _context.SaveChangesAsync();
            TempData["AlertMessage"] = "Cập nhật trạng thái danh mục thành công.";
            return RedirectToAction(nameof(Index));
        }

        private bool CategoryExists(int id)
        {
            return _context.Categories.Any(e => e.CategoryId == id);
        }
    }
}