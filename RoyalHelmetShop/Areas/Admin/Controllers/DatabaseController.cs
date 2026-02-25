using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using RoyalHelmetShop.Services;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq; 

namespace RoyalHelmetShop.Areas.Admin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DatabaseController : AdminBaseController
    {
        private readonly IDatabaseManagementService _dbService;
        private readonly IConfiguration _configuration;

        public DatabaseController(
            IDatabaseManagementService dbService,
            IConfiguration configuration)
        {
            _dbService = dbService;
            _configuration = configuration;
        }

        // GET: Liệt kê các file backup và đọc cấu hình
        public IActionResult Index()
        {
            // 1. Lấy danh sách file (Code cũ)
            var files = _dbService.GetBackupFiles()
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.CreationTime)
                .ToList();
            // Đọc từ appsettings.json, nếu không có thì lấy giá trị mặc định
            ViewBag.AutoBackupEnabled = _configuration.GetValue<bool>("BackupSettings:AutoBackupEnabled", false);
            ViewBag.BackupInterval = _configuration.GetValue<int>("BackupSettings:BackupIntervalHours", 24);
            ViewBag.BackupTime = _configuration.GetValue<string>("BackupSettings:BackupTime", "02:00");
            ViewBag.RetentionDays = _configuration.GetValue<int>("BackupSettings:RetentionDays", 30);
            // ------------------------------------------------------------------

            return View(files);
        }

        // POST: Tạo Backup thủ công ngay lập tức
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateBackup()
        {
            try
            {
                string fileName = $"ManualBackup_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                await _dbService.CreateBackupAsync(fileName);
                TempData["SuccessMessage"] = "✅ Sao lưu dữ liệu thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "❌ Lỗi sao lưu: " + ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: Restore từ file đã có trong server
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(string fileName)
        {
            try
            {
                string fullPath = Path.Combine(_dbService.GetBackupPath(), fileName);
                await _dbService.RestoreDatabaseAsync(fullPath);
                TempData["SuccessMessage"] = "✅ Phục hồi dữ liệu thành công! Hệ thống đã quay về trạng thái cũ.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "❌ Lỗi phục hồi: " + ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: Upload file .bak từ máy tính lên và Restore
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadAndRestore(IFormFile backupFile)
        {
            if (backupFile == null || !backupFile.FileName.EndsWith(".bak"))
            {
                TempData["ErrorMessage"] = "❌ Vui lòng chọn file .bak hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // Lưu file upload vào thư mục backup
                string fileName = $"Uploaded_{DateTime.Now:yyyyMMdd_HHmmss}_{backupFile.FileName}";
                string fullPath = Path.Combine(_dbService.GetBackupPath(), fileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await backupFile.CopyToAsync(stream);
                }

                // Tiến hành Restore
                await _dbService.RestoreDatabaseAsync(fullPath);
                TempData["SuccessMessage"] = "✅ Upload và phục hồi dữ liệu thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "❌ Lỗi: " + ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: Tải file backup về máy
        public IActionResult Download(string fileName)
        {
            string fullPath = Path.Combine(_dbService.GetBackupPath(), fileName);
            if (!System.IO.File.Exists(fullPath)) return NotFound();

            byte[] fileBytes = System.IO.File.ReadAllBytes(fullPath);
            return File(fileBytes, "application/octet-stream", fileName);
        }

        // POST: Cập nhật cấu hình Auto Backup
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateAutoBackupSettings(
            bool autoBackupEnabled,
            int backupInterval,
            string backupTime,
            int retentionDays)
        {
            try
            {
                // 1. Xác định đường dẫn file cấu hình
                var configPath = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");

                // 2. Đọc nội dung hiện tại
                var json = System.IO.File.ReadAllText(configPath);

                // 3. Parse chuỗi JSON sang đối tượng JObject để chỉnh sửa
                JObject jsonObj = JObject.Parse(json);

                // 4. Kiểm tra xem section "BackupSettings" đã có chưa, nếu chưa thì tạo mới
                if (jsonObj["BackupSettings"] == null)
                {
                    jsonObj["BackupSettings"] = new JObject();
                }

                // 5. Cập nhật các giá trị mới
                jsonObj["BackupSettings"]["AutoBackupEnabled"] = autoBackupEnabled;
                jsonObj["BackupSettings"]["BackupIntervalHours"] = backupInterval; // Mapping với service
                jsonObj["BackupSettings"]["BackupTime"] = backupTime;
                jsonObj["BackupSettings"]["RetentionDays"] = retentionDays;

                // 6. Ghi lại vào file (Formatting.Indented để file JSON đẹp, dễ đọc)
                string output = jsonObj.ToString(Newtonsoft.Json.Formatting.Indented);
                System.IO.File.WriteAllText(configPath, output);

                TempData["SuccessMessage"] = $"Đã cập nhật cấu hình backup tự động!\n" +
                    $"- Trạng thái: {(autoBackupEnabled ? "Bật" : "Tắt")}\n" +
                    $"- Chu kỳ: Mỗi {backupInterval} giờ\n" +
                    $"- Thời gian: {backupTime}\n" +
                    $"- Xóa backup cũ: Sau {retentionDays} ngày";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "❌ Lỗi cập nhật cấu hình: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Xóa các backup cũ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteOldBackups(int days = 30)
        {
            try
            {
                var backupPath = _dbService.GetBackupPath();
                var files = Directory.GetFiles(backupPath, "*.bak");
                int deletedCount = 0;

                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < DateTime.Now.AddDays(-days))
                    {
                        System.IO.File.Delete(file);
                        deletedCount++;
                    }
                }

                TempData["SuccessMessage"] = $"Đã xóa {deletedCount} file backup cũ hơn {days} ngày.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "❌ Lỗi: " + ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
        // POST: Xóa 1 file backup cụ thể
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string fileName)
        {
            try
            {
                // 1. Kiểm tra an toàn: File phải có đuôi .bak để tránh xóa nhầm file hệ thống
                if (string.IsNullOrEmpty(fileName) || !fileName.EndsWith(".bak"))
                {
                    TempData["ErrorMessage"] = "Tên file không hợp lệ.";
                    return RedirectToAction(nameof(Index));
                }

                // 2. Lấy đường dẫn đầy đủ
                string fullPath = Path.Combine(_dbService.GetBackupPath(), fileName);

                // 3. Kiểm tra file có tồn tại không
                if (!System.IO.File.Exists(fullPath))
                {
                    TempData["ErrorMessage"] = "File không tồn tại hoặc đã bị xóa trước đó.";
                    return RedirectToAction(nameof(Index));
                }

                // 4. Thực hiện xóa
                System.IO.File.Delete(fullPath);
                TempData["SuccessMessage"] = $"Đã xóa file backup: {fileName}";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "❌ Lỗi khi xóa file: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}