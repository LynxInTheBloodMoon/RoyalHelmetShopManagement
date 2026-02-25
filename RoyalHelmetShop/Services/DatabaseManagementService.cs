using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Services
{
    public interface IDatabaseManagementService
    {
        Task CreateBackupAsync(string backupFileName);
        Task RestoreDatabaseAsync(string backupFilePath);
        string GetBackupPath();
        List<string> GetBackupFiles();
    }

    public class DatabaseManagementService : IDatabaseManagementService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<DatabaseManagementService> _logger;
        private readonly string _backupFolder;
        private readonly string _connectionString;
        private readonly string _dbName = "RoyalHelmet"; // Tên Database của bạn

        public DatabaseManagementService(IConfiguration configuration, ILogger<DatabaseManagementService> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _connectionString = _configuration.GetConnectionString("DefaultConnection")
                                ?? throw new Exception("Connection string not found");

            // Lưu backup tại thư mục /DatabaseBackups trong root dự án
            _backupFolder = Path.Combine(Directory.GetCurrentDirectory(), "DatabaseBackups");
            if (!Directory.Exists(_backupFolder))
            {
                Directory.CreateDirectory(_backupFolder);
            }
        }

        public string GetBackupPath() => _backupFolder;

        public List<string> GetBackupFiles()
        {
            if (!Directory.Exists(_backupFolder)) return new List<string>();
            return new List<string>(Directory.GetFiles(_backupFolder, "*.bak"));
        }

        public async Task CreateBackupAsync(string backupFileName)
        {
            string filePath = Path.Combine(_backupFolder, backupFileName);
            // Lệnh SQL Backup
            string query = $"BACKUP DATABASE [{_dbName}] TO DISK='{filePath}' WITH FORMAT, MEDIANAME='DbBackups', NAME='Full Backup of {_dbName}';";

            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var command = new SqlCommand(query, connection))
                {
                    await command.ExecuteNonQueryAsync();
                }
            }
            _logger.LogInformation($"Database backup created at {filePath}");
        }

        public async Task RestoreDatabaseAsync(string backupFilePath)
        {
            // Để Restore, ta phải kết nối vào database 'master' chứ không phải 'RoyalHelmet'
            // vì không thể xóa/ghi đè database đang được sử dụng.
            var builder = new SqlConnectionStringBuilder(_connectionString);
            builder.InitialCatalog = "master"; // Chuyển sang master
            string masterConnectionString = builder.ConnectionString;

            using (var connection = new SqlConnection(masterConnectionString))
            {
                await connection.OpenAsync();

                // 1. Đá tất cả user ra khỏi DB và chuyển sang chế độ SINGLE_USER
                string step1 = $"ALTER DATABASE [{_dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE";
                using (var cmd = new SqlCommand(step1, connection)) await cmd.ExecuteNonQueryAsync();

                // 2. Thực hiện Restore
                string step2 = $"RESTORE DATABASE [{_dbName}] FROM DISK='{backupFilePath}' WITH REPLACE";
                using (var cmd = new SqlCommand(step2, connection)) await cmd.ExecuteNonQueryAsync();

                // 3. Trả lại chế độ MULTI_USER
                string step3 = $"ALTER DATABASE [{_dbName}] SET MULTI_USER";
                using (var cmd = new SqlCommand(step3, connection)) await cmd.ExecuteNonQueryAsync();
            }
            _logger.LogInformation($"Database restored from {backupFilePath}");
        }
    }
}