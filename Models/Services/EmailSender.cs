using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using WebApplication4.Options;

namespace WebApplication4.Services
{
    // SMTP config model

    // Email service interface
    public interface IEmailSender
    {
        Task SendAsync(string to, string subject, string htmlBody);
    }

    // Email sender class
    public class EmailSender : IEmailSender
    {
        private readonly SmtpOptions _opt;

        public EmailSender(IOptions<SmtpOptions> options)
        {
            _opt = options.Value;
        }

        public async Task SendAsync(string to, string subject, string htmlBody)
        {
            // ✅ VALIDATION — tránh lỗi null (root cause)
            if (string.IsNullOrWhiteSpace(_opt.FromEmail))
                throw new InvalidOperationException("SMTP FromEmail is not configured.");

            if (string.IsNullOrWhiteSpace(_opt.User))
                throw new InvalidOperationException("SMTP User is not configured.");

            if (string.IsNullOrWhiteSpace(_opt.Pass))
                throw new InvalidOperationException("SMTP Password is not configured.");

            if (string.IsNullOrWhiteSpace(to))
                throw new ArgumentException("Recipient email 'to' is required.", nameof(to));

            // ✅ chuẩn bị SMTP client
            using var client = new SmtpClient(_opt.Host, _opt.Port)
            {
                EnableSsl = _opt.EnableSsl,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_opt.User, _opt.Pass)
            };

            // ✅ Mail content
            using var mail = new MailMessage
            {
                From = new MailAddress(_opt.FromEmail, _opt.FromName),
                Subject = subject ?? "",
                Body = htmlBody ?? "",
                IsBodyHtml = true
            };

            // ✅ Người nhận
            mail.To.Add(new MailAddress(to));

            // ✅ Gửi
            await client.SendMailAsync(mail);
        }
    }
}
