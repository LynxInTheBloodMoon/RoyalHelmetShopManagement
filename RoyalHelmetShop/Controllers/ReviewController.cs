using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RoyalHelmetShop.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Controllers
{
    [Authorize]
    public class ReviewController : Controller
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ReviewController(RoyalHelmetDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet]
        public IActionResult Create(int productId, string orderCode)
        {
            var product = _context.Products.Find(productId);
            if (product == null) return NotFound();

            // Lấy ảnh đại diện để hiển thị
            var coverImg = _context.ProductVariants
                .Where(v => v.ProductId == productId)
                .SelectMany(v => v.ProductImages)
                .FirstOrDefault(i => i.IsCover)?.ImageUrl;

            var model = new ReviewViewModel
            {
                ProductId = productId,
                ProductName = product.ProductName,
                ProductImage = coverImg ?? "/images/placeholder.jpg",
                OrderCode = orderCode,
                Rating = 5 // Mặc định 5 sao
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Challenge(); // Nếu không tìm thấy user, bắt đăng nhập lại
                }
                var review = new Review
                {
                    ProductID = model.ProductId,
                    UserID = user.Id,
                    Rating = model.Rating,
                    Comment = model.Comment,
                    CreatedAt = DateTime.Now,
                    Status = "VISIBLE"
                };

                _context.Reviews.Add(review);
                await _context.SaveChangesAsync();

                if (model.ReviewImages != null && model.ReviewImages.Count > 0)
                {
                    string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "reviews");
                    if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);

                    foreach (var file in model.ReviewImages)
                    {
                        if (file.Length > 0)
                        {
                            string fileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                            string filePath = Path.Combine(uploadFolder, fileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            var reviewImage = new ReviewImage
                            {
                                ReviewID = review.ReviewID,
                                ImageURL = "/images/reviews/" + fileName
                            };
                            _context.ReviewImages.Add(reviewImage);
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "Đánh giá thành công!";
                // Quay lại trang chi tiết đơn hàng (hoặc trang sản phẩm)
                if (!string.IsNullOrEmpty(model.OrderCode))
                {
                    // Giả sử bạn muốn quay lại trang chi tiết đơn hàng
                    // Cần tìm ID đơn hàng dựa trên OrderCode để redirect đúng
                    var order = _context.Orders.FirstOrDefault(o => o.OrderCode == model.OrderCode);
                    if (order != null) return RedirectToAction("Details", "Checkout", new { id = order.OrderId });
                }

                return RedirectToAction("Details", "Product", new { id = model.ProductId });
            }
            return View(model);
        }
    }
}