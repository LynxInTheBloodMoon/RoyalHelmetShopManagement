namespace RoyalHelmetShop.Models
{
    public class BackupSettings
    {
        public bool AutoBackupEnabled { get; set; }
        public int BackupIntervalHours { get; set; } = 24;
        public int RetentionDays { get; set; } = 30;
        public TimeSpan BackupTime { get; set; } = new TimeSpan(2, 0, 0); // 2:00 AM
    }
}