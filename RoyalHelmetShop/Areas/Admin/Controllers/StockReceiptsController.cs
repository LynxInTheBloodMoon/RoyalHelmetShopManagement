using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Areas.Admin.Models;
using RoyalHelmetShop.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StockReceiptsController : AdminBaseController
    {
        private readonly RoyalHelmetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StockReceiptsController(RoyalHelmetDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Admin/StockReceipts (Lịch sử nhập kho)
        public async Task<IActionResult> Index()
        {
            var receipts = await _context.StockReceipts
                .Include(s => s.User)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();
            return View(receipts);
        }

        // GET: Admin/StockReceipts/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var receipt = await _context.StockReceipts
                .Include(s => s.User)
                .Include(s => s.StockReceiptDetails)
                    .ThenInclude(d => d.Variant)
                        .ThenInclude(v => v.Product)
                        .AsSplitQuery()
                .FirstOrDefaultAsync(m => m.ReceiptId == id);

            if (receipt == null) return NotFound();

            return View(receipt);
        }

        // GET: Admin/StockReceipts/Create
        public async Task<IActionResult> Create()
        {
            // Lấy danh sách biến thể để hiển thị trong Dropdown
            var variants = await _context.ProductVariants
                .Include(v => v.Product)
                .Where(v => v.Status == "ACTIVE")
                .Select(v => new
                {
                    v.VariantId,
                    DisplayText = $"{v.Product.ProductName} ({v.Color} - {v.Size}) - Tồn: {v.StockQuantity}"
                })
                .ToListAsync();

            ViewBag.VariantList = variants;
            return View();
        }

        // POST: Admin/StockReceipts/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StockReceiptViewModel model)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (model.Items == null || !model.Items.Any())
            {
                TempData["ErrorMessage"] = "Vui lòng nhập ít nhất một sản phẩm.";
                return await Create(); // Gọi lại hàm GET để nạp lại dữ liệu View
            }

            // 2. BẮT ĐẦU GIAO DỊCH (TRANSACTION)
            // Dùng transaction để đảm bảo: Phải tạo được Phiếu + Chi tiết + Cập nhật kho thành công CÙNG LÚC.
            // Nếu 1 bước lỗi -> Hoàn tác tất cả.
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var user = await _userManager.GetUserAsync(User);

                // --- BƯỚC A: Tạo Header Phiếu Nhập ---
                var receipt = new StockReceipt
                {
                    UserId = user?.Id,
                    Note = model.Note,
                    CreatedAt = DateTime.Now
                };
                _context.StockReceipts.Add(receipt);
                await _context.SaveChangesAsync(); // Lưu ngay để lấy ReceiptId

                // --- BƯỚC B: Xử lý từng dòng chi tiết (Items) ---
                foreach (var item in model.Items)
                {
                    if (item.Quantity <= 0) continue; // Bỏ qua nếu số lượng nhập <= 0

                    // Lấy thông tin Variant kèm Product để lưu Snapshot
                    var variant = await _context.ProductVariants
                        .Include(v => v.Product)
                        .FirstOrDefaultAsync(v => v.VariantId == item.VariantId);

                    if (variant != null)
                    {
                        // Tạo chi tiết phiếu
                        var detail = new StockReceiptDetail
                        {
                            ReceiptId = receipt.ReceiptId,
                            VariantId = item.VariantId,
                            Quantity = item.Quantity,
                            ImportPrice = item.ImportPrice,
                            SnapshotProductName = variant.Product?.ProductName ?? "Sản phẩm không xác định",
                            SnapshotSku = variant.Sku
                        };
                        _context.StockReceiptDetails.Add(detail);

                        // --- BƯỚC C: Cập nhật Tồn kho (Cộng dồn) ---
                        variant.StockQuantity += item.Quantity;
                        _context.ProductVariants.Update(variant);
                    }
                }

                await _context.SaveChangesAsync();

                // Xác nhận giao dịch hoàn tất
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Nhập kho thành công! Số lượng tồn kho đã được cập nhật.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                // Có lỗi -> Hoàn tác mọi thay đổi database trong khối try
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Lỗi khi nhập kho: " + ex.Message;
                return await Create(); // Trả về form để nhập lại
            }
        }
        // GET: Admin/StockReceipts/Print/5
        public async Task<IActionResult> Print(int? id)
        {
            if (id == null) return NotFound();

            var receipt = await _context.StockReceipts
                .Include(s => s.User)
                .Include(s => s.StockReceiptDetails)
                    .ThenInclude(d => d.Variant)
                        .ThenInclude(v => v.Product)
                        .AsSplitQuery()
                .FirstOrDefaultAsync(m => m.ReceiptId == id);

            if (receipt == null) return NotFound();

            return View(receipt);
        }
    }
}