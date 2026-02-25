using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    public class ProductVariantsController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;
        private static readonly Random _random = new Random();

        public ProductVariantsController(RoyalHelmetDbContext context)
        {
            _context = context;
        }

        // GET: Admin/ProductVariants
        // Đã cập nhật: Hỗ trợ lọc theo Sản phẩm (Dropdown) và Tìm kiếm (Tên/SKU)
        public async Task<IActionResult> Index(int? productId, string searchSku)
        {
            // 1. Lưu lại các giá trị lọc để View hiển thị lại
            ViewData["CurrentProductId"] = productId;
            ViewData["CurrentSku"] = searchSku;

            // 2. Khởi tạo truy vấn
            var query = _context.ProductVariants
                            .Include(p => p.Product)
                            .AsQueryable();

            // 3. Lọc theo Dropdown Sản phẩm (nếu có chọn)
            if (productId.HasValue && productId > 0)
            {
                query = query.Where(v => v.ProductId == productId);
            }

            // 4. Tìm kiếm theo Tên sản phẩm HOẶC SKU (nếu có nhập)
            if (!string.IsNullOrEmpty(searchSku))
            {
                string keyword = searchSku.Trim();
                query = query.Where(v => v.Sku.Contains(keyword) ||
                                         v.Product.ProductName.Contains(keyword));
            }

            // 5. Sắp xếp: Ưu tiên hiển thị hàng sắp hết (Stock thấp) lên đầu để Admin chú ý
            query = query.OrderBy(v => v.StockQuantity)
                         .ThenBy(v => v.Product.ProductName);

            // 6. Chuẩn bị dữ liệu cho Dropdown
            var productList = await _context.Products
                                    .OrderBy(p => p.ProductName)
                                    .ToListAsync();
            ViewData["ProductIdFilter"] = new SelectList(productList, "ProductId", "ProductName", productId);

            return View(await query.ToListAsync());
        }

        // GET: Admin/ProductVariants/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var productVariant = await _context.ProductVariants
                .Include(p => p.Product)        // Đã có: Lấy thông tin sản phẩm cha
                .Include(v => v.ProductImages)  // <--- THÊM DÒNG NÀY: Để lấy danh sách ảnh
                .FirstOrDefaultAsync(m => m.VariantId == id);

            if (productVariant == null) return NotFound();

            return View(productVariant);
        }

        // Hàm Create (GET)
        public IActionResult Create()
        {
            ViewData["ProductId"] = new SelectList(_context.Products, "ProductId", "ProductName");
            return View();
        }

        // POST: Admin/ProductVariants/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("ProductId,Price,ListPrice,Color,Size")] ProductVariant productVariant)
        {
            // 1. Cấu hình mặc định
            productVariant.Status = "ACTIVE";
            productVariant.StockQuantity = 0; // <--- QUAN TRỌNG: Mặc định là 0. Phải nhập kho mới có hàng.

            // 2. Tự động sinh SKU
            var product = await _context.Products.FindAsync(productVariant.ProductId);
            if (product == null || string.IsNullOrEmpty(product.Slug))
            {
                ModelState.AddModelError("ProductId", "Không tìm thấy sản phẩm cha.");
            }
            else
            {
                string newSku;
                do
                {
                    string randomNumber = _random.Next(10, 100).ToString();
                    newSku = $"{product.Slug}-{randomNumber}";
                }
                while (await _context.ProductVariants.AnyAsync(v => v.Sku == newSku));
                productVariant.Sku = newSku;
            }

            // 3. Dọn dẹp Validation
            ModelState.Remove("Product");
            ModelState.Remove("SKU");
            ModelState.Remove("Status");
            ModelState.Remove("CartItems");
            ModelState.Remove("OrderItems");
            ModelState.Remove("ProductImages");
            ModelState.Remove("StockQuantity"); 

            if (ModelState.IsValid)
            {
                _context.Add(productVariant);
                await _context.SaveChangesAsync();

                TempData["AlertMessage"] = "Tạo biến thể thành công! Số lượng tồn kho hiện tại là 0. Vui lòng vào chức năng 'Quản lý Nhập kho' để nhập hàng.";
                return RedirectToAction(nameof(Edit), new { id = productVariant.VariantId });
            }

            ViewData["ProductId"] = new SelectList(_context.Products, "ProductId", "ProductName", productVariant.ProductId);
            return View(productVariant);
        }

        // Hàm Edit (GET)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var productVariant = await _context.ProductVariants
                .Include(v => v.ProductImages)
                .FirstOrDefaultAsync(v => v.VariantId == id);

            if (productVariant == null) return NotFound();

            ViewData["ProductId"] = new SelectList(_context.Products, "ProductId", "ProductName", productVariant.ProductId);
            return View(productVariant);
        }

        // (Hàm Edit (POST))
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("VariantId,ProductId,SKU,Price,ListPrice,Color,Size,StockQuantity")] ProductVariant productVariantFromForm)
        {
            if (id != productVariantFromForm.VariantId) return NotFound();

            var existingVariant = await _context.ProductVariants
                .Include(v => v.ProductImages)
                .FirstOrDefaultAsync(v => v.VariantId == id);

            if (existingVariant == null) return NotFound();

            existingVariant.Sku = productVariantFromForm.Sku ?? existingVariant.Sku;
            existingVariant.ProductId = productVariantFromForm.ProductId;
            existingVariant.Price = productVariantFromForm.Price;
            existingVariant.ListPrice = productVariantFromForm.ListPrice;
            existingVariant.Color = productVariantFromForm.Color;
            existingVariant.Size = productVariantFromForm.Size;
            existingVariant.StockQuantity = productVariantFromForm.StockQuantity;

            ModelState.Remove("SKU");
            ModelState.Remove("Product");
            ModelState.Remove("CartItems");
            ModelState.Remove("OrderItems");
            ModelState.Remove("ProductImages");
            ModelState.Remove("Status");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(existingVariant);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductVariantExists(existingVariant.VariantId)) return NotFound();
                    else throw;
                }

                TempData["AlertMessage"] = "Cập nhật thông tin biến thể thành công!";
                return RedirectToAction(nameof(Index));
            }

            ViewData["ProductId"] = new SelectList(_context.Products, "ProductId", "ProductName", existingVariant.ProductId);
            return View(existingVariant);
        }

        // POST: Admin/ProductVariants/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var productVariant = await _context.ProductVariants.FindAsync(id);
            if (productVariant == null) return NotFound();

            if (status == "INACTIVE")
            {
                try
                {
                    _context.ProductVariants.Remove(productVariant);
                    await _context.SaveChangesAsync();
                    TempData["AlertMessage"] = "Đã xóa vĩnh viễn biến thể.";
                }
                catch (Exception ex)
                {
                    TempData["AlertMessage"] = "Lỗi khi xóa: " + ex.Message;
                }
            }
            else
            {
                productVariant.Status = "ACTIVE";
                _context.Update(productVariant);
                await _context.SaveChangesAsync();
                TempData["AlertMessage"] = "Đã chuyển sang trạng thái 'ACTIVE'.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/ProductVariants/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var productVariant = await _context.ProductVariants
                .Include(p => p.Product)
                .FirstOrDefaultAsync(m => m.VariantId == id);
            if (productVariant == null) return NotFound();
            return View(productVariant);
        }

        // POST: Admin/ProductVariants/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var productVariant = await _context.ProductVariants.FindAsync(id);
            if (productVariant != null)
            {
                try
                {
                    _context.ProductVariants.Remove(productVariant);
                    await _context.SaveChangesAsync();
                    TempData["AlertMessage"] = "Đã xóa vĩnh viễn biến thể.";
                }
                catch (Exception ex)
                {
                    TempData["AlertMessage"] = "Lỗi khi xóa: " + ex.Message;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ProductVariantExists(int id)
        {
            return _context.ProductVariants.Any(e => e.VariantId == id);
        }
    }
}