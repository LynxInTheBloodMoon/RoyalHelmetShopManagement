using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using Microsoft.AspNetCore.Http; // Thêm

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    public class BannersController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public BannersController(RoyalHelmetDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: Admin/Banners
        public async Task<IActionResult> Index()
        {
            return View(await _context.Banners.OrderBy(b => b.SortOrder).ToListAsync());
        }

        // GET: Admin/Banners/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var banner = await _context.Banners.FirstOrDefaultAsync(m => m.BannerId == id);
            if (banner == null) return NotFound();
            return View(banner);
        }

        // GET: Admin/Banners/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/Banners/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("BannerId,LinkUrl,SortOrder,ImageUrl")] Banner banner, IFormFile? imageFile)
        {
            // QUAN TRỌNG: Bỏ qua lỗi ImageUrl null vì ta sẽ xử lý thủ công
            ModelState.Remove("ImageUrl");

            if (ModelState.IsValid)
            {
                // 1. Nếu có file upload -> Lưu file
                if (imageFile != null && imageFile.Length > 0)
                {
                    banner.ImageUrl = await SaveImage(imageFile);
                }
                // 2. Nếu không có file upload và cũng không có link ảnh -> Báo lỗi
                else if (string.IsNullOrEmpty(banner.ImageUrl))
                {
                    ModelState.AddModelError("ImageUrl", "Vui lòng chọn ảnh từ máy tính hoặc nhập link ảnh online.");
                    return View(banner);
                }

                _context.Add(banner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(banner);
        }

        // GET: Admin/Banners/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var banner = await _context.Banners.FindAsync(id);
            if (banner == null) return NotFound();
            return View(banner);
        }

        // POST: Admin/Banners/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BannerId,ImageUrl,LinkUrl,SortOrder")] Banner banner, IFormFile? imageFile)
        {
            if (id != banner.BannerId) return NotFound();

            ModelState.Remove("ImageUrl");

            if (ModelState.IsValid)
            {
                try
                {
                    // Nếu có file mới -> Lưu đè
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        banner.ImageUrl = await SaveImage(imageFile);
                    }
                    // Nếu không có file mới -> Giữ nguyên ImageUrl cũ (đã bind từ form)

                    _context.Update(banner);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BannerExists(banner.BannerId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(banner);
        }

        // GET: Admin/Banners/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var banner = await _context.Banners.FirstOrDefaultAsync(m => m.BannerId == id);
            if (banner == null) return NotFound();
            return View(banner);
        }

        // POST: Admin/Banners/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var banner = await _context.Banners.FindAsync(id);
            if (banner != null)
            {
                // (Tùy chọn) Xóa file vật lý nếu muốn
                _context.Banners.Remove(banner);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool BannerExists(int id)
        {
            return _context.Banners.Any(e => e.BannerId == id);
        }

        // Hàm lưu ảnh tách riêng cho gọn
        private async Task<string> SaveImage(IFormFile imageFile)
        {
            string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "banners");
            // Tạo thư mục nếu chưa có
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(fileStream);
            }
            return "/images/banners/" + uniqueFileName;
        }
    }
}