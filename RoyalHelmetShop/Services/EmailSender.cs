using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Configuration;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.Threading.Tasks;

namespace RoyalHelmetShop.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly string _sendGridKey;

        public EmailSender(IConfiguration configuration)
        {
            // SỬA LỖI Ở ĐÂY: Thêm '?? string.Empty' để tránh cảnh báo null
            _sendGridKey = configuration["SendGrid:ApiKey"] ?? string.Empty;

            if (string.IsNullOrEmpty(_sendGridKey))
            {
                throw new InvalidOperationException("SendGrid API key (SendGrid:ApiKey) không được cấu hình trong User Secrets.");
            }
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var client = new SendGridClient(_sendGridKey);

            // QUAN TRỌNG: Thay thế email này bằng email bạn đã xác thực ở SendGrid
            var from = new EmailAddress("tnbh.contact@gmail.com", "Royal Helmet Shop");

            var to = new EmailAddress(email);
            var msg = MailHelper.CreateSingleEmail(from, to, subject, "", htmlMessage);

            try
            {
                await client.SendEmailAsync(msg);
            }
            catch (Exception)
            {
                // (Bỏ qua lỗi trong môi trường test)
            }
        }
    }
}