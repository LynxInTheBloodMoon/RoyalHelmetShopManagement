using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Services
{
    public class AutoBackupService : BackgroundService
    {
        private readonly ILogger<AutoBackupService> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;

        public AutoBackupService(
            ILogger<AutoBackupService> logger,
            IServiceProvider serviceProvider,
            IConfiguration configuration)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🤖 Auto Backup Service đã khởi động và đang theo dõi thời gian...");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // 1. Đọc lại cấu hình mỗi lần lặp (để nhận diện thay đổi ngay lập tức)
                    // Lưu ý: IConfiguration trong .NET Core tự động reload khi file json thay đổi
                    bool isEnabled = _configuration.GetValue<bool>("BackupSettings:AutoBackupEnabled", false);
                    string backupTimeStr = _configuration.GetValue<string>("BackupSettings:BackupTime", "02:00");

                    if (isEnabled)
                    {
                        var now = DateTime.Now;

                        // Parse giờ cài đặt
                        if (TimeSpan.TryParse(backupTimeStr, out TimeSpan targetTime))
                        {
                            // 2. So sánh: Nếu Giờ và Phút hiện tại trùng với Giờ cài đặt
                            // (Thêm điều kiện Second < 60 để đảm bảo chỉ chạy 1 lần trong phút đó)
                            if (now.Hour == targetTime.Hours && now.Minute == targetTime.Minutes)
                            {
                                await DoBackupAsync();

                                // Quan trọng: Chờ 60 giây để tránh backup lặp lại nhiều lần trong cùng 1 phút
                                await Task.Delay(60000, stoppingToken);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Lỗi trong vòng lặp kiểm tra Backup");
                }

                // 3. Ngủ 30 giây rồi kiểm tra tiếp
                // Không ngủ quá lâu để tránh bỏ lỡ thời khắc backup
                await Task.Delay(30000, stoppingToken);
            }
        }

        private async Task DoBackupAsync()
        {
            _logger.LogInformation("🔄 Đang thực hiện Auto Backup theo lịch trình...");

            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var dbService = scope.ServiceProvider.GetRequiredService<IDatabaseManagementService>();

                    // Tạo tên file
                    string fileName = $"AutoBackup_{DateTime.Now:yyyyMMdd_HHmmss}.bak";

                    // Gọi hàm backup
                    await dbService.CreateBackupAsync(fileName);

                    _logger.LogInformation($"✅ Auto Backup thành công: {fileName}");

                    // Dọn dẹp cũ
                    int retentionDays = _configuration.GetValue<int>("BackupSettings:RetentionDays", 30);
                    await CleanOldBackups(dbService, retentionDays);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Lỗi khi thực hiện Auto Backup");
            }
        }

        private Task CleanOldBackups(IDatabaseManagementService dbService, int days)
        {
            try
            {
                var backupPath = dbService.GetBackupPath();
                var files = Directory.GetFiles(backupPath, "AutoBackup_*.bak"); // Chỉ xóa file auto

                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < DateTime.Now.AddDays(-days))
                    {
                        File.Delete(file);
                    }
                }
            }
            catch { /* Bỏ qua lỗi dọn dẹp để không ảnh hưởng luồng chính */ }

            return Task.CompletedTask;
        }
    }
}