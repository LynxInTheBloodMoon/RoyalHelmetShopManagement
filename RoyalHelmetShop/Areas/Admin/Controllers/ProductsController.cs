using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    // Kế thừa AdminBaseController để bảo mật
    public class ProductsController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;

        public ProductsController(RoyalHelmetDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Products
        // Đã cập nhật để hỗ trợ Tìm kiếm
        public async Task<IActionResult> Index(string searchString)
        {
            // 1. Lưu lại từ khóa tìm kiếm để hiển thị lại trên View
            ViewData["CurrentFilter"] = searchString;

            // 2. Chuẩn bị truy vấn (kết nối bảng Category)
            var products = _context.Products.Include(p => p.Category).AsQueryable();

            // 3. Logic tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim(); // Xóa khoảng trắng thừa
                products = products.Where(p => p.ProductName.Contains(searchString));
            }

            // 4. Sắp xếp mới nhất lên đầu và trả về View
            return View(await products.OrderByDescending(p => p.CreatedAt).ToListAsync());
        }

        // GET: Admin/Products/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null) return NotFound();
            return View(product);
        }

        // ==== CÁC HÀM DƯỚI ĐÂY CHỈ DÀNH CHO ADMIN ====

        // GET: Admin/Products/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.Status == "ACTIVE"), "CategoryId", "CategoryName");
            return View();
        }

        // POST: Admin/Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("ProductName,Description,CategoryId,Slug")] Product product)
        {
            product.Status = "ACTIVE";
            product.CreatedAt = DateTime.Now;
            ModelState.Remove("Status");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("Category");

            if (ModelState.IsValid)
            {
                _context.Add(product);
                await _context.SaveChangesAsync();
                TempData["AlertMessage"] = "Thêm mới sản phẩm thành công!";
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.Status == "ACTIVE"), "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        // GET: Admin/Products/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.Status == "ACTIVE"), "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        // POST: Admin/Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [Bind("ProductId,ProductName,Description,CategoryId,Status,CreatedAt,Slug")] Product product)
        {
            if (id != product.ProductId) return NotFound();
            ModelState.Remove("Category");
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(product);
                    await _context.SaveChangesAsync();
                    TempData["AlertMessage"] = "Cập nhật sản phẩm thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.ProductId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories.Where(c => c.Status == "ACTIVE"), "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        // GET: Admin/Products/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null) return NotFound();
            return View(product);
        }

        // POST: Admin/Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductVariants)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null) return NotFound();

            // --- LOGIC MỚI: HARD DELETE (XOÁ CỨNG) ---
            try
            {
                _context.Products.Remove(product); // Xóa cha, con sẽ tự mất (Cascade)
                await _context.SaveChangesAsync();
                TempData["AlertMessage"] = "Đã xóa vĩnh viễn sản phẩm.";
            }
            catch (Exception ex)
            {
                TempData["AlertMessage"] = "Lỗi khi xóa: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Products/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            if (status == "INACTIVE")
            {
                // Nếu chọn "Ẩn" -> Xóa cứng luôn (theo logic cũ của bạn)
                try
                {
                    _context.Products.Remove(product);
                    await _context.SaveChangesAsync();
                    TempData["AlertMessage"] = "Đã xóa vĩnh viễn sản phẩm (do chọn trạng thái Ẩn).";
                }
                catch (Exception ex)
                {
                    TempData["AlertMessage"] = "Lỗi khi xóa: " + ex.Message;
                }
            }
            else
            {
                product.Status = status;
                await _context.SaveChangesAsync();
                TempData["AlertMessage"] = "Cập nhật trạng thái thành công.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.ProductId == id);
        }
    }
}