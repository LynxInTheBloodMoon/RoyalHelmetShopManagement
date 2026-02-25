using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using System; // Thêm (cho Exception)

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    public class ProductImagesController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ProductImagesController(RoyalHelmetDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // === SỬA LỖI Ở ĐÂY (Dòng 23) ===
        // Xóa 'async Task<>' vì hàm này không còn được dùng và không có 'await'
        public IActionResult Index(int? id)
        {
            // (Hàm này không còn được sử dụng
            // vì logic đã được gộp vào ProductVariants/Edit)

            // Chuyển hướng an toàn về trang Biến thể
            return RedirectToAction("Index", "ProductVariants");
        }
        // === KẾT THÚC SỬA LỖI ===

        // POST: Admin/ProductImages/Create (Đã sửa Redirect)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int variantId, IFormFile file)
        {
            if (file != null && file.Length > 0)
            {
                string fileExtension = Path.GetExtension(file.FileName);
                string uniqueFileName = Guid.NewGuid().ToString() + fileExtension;
                string uploadPath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "products");
                string filePath = Path.Combine(uploadPath, uniqueFileName);
                Directory.CreateDirectory(uploadPath);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                var productImage = new ProductImage
                {
                    VariantId = variantId,
                    ImageUrl = "/images/products/" + uniqueFileName,
                    IsCover = false
                };

                var existingImages = await _context.ProductImages.CountAsync(i => i.VariantId == variantId);
                if (existingImages == 0)
                {
                    productImage.IsCover = true;
                }

                _context.Add(productImage);
                await _context.SaveChangesAsync();
            }

            // Chuyển hướng về trang Sửa Biến thể
            return RedirectToAction("Edit", "ProductVariants", new { id = variantId });
        }


        // POST: Admin/ProductImages/Delete/5 (Đã sửa Redirect)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var productImage = await _context.ProductImages.FindAsync(id);
            if (productImage == null)
            {
                return NotFound();
            }

            var variantId = productImage.VariantId;
            _context.ProductImages.Remove(productImage);
            await _context.SaveChangesAsync();

            // Xóa file vật lý
            try
            {
                string physicalPath = Path.Combine(_webHostEnvironment.WebRootPath, productImage.ImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(physicalPath))
                {
                    System.IO.File.Delete(physicalPath);
                }
            }
            catch (Exception)
            {
                // Bỏ qua lỗi nếu xóa file thất bại
            }

            // Chuyển hướng về trang Sửa Biến thể
            return RedirectToAction("Edit", "ProductVariants", new { id = variantId });
        }
    }
}