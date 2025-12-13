using System.Net;
using System.Net.Mail;
using System.Text;
using WebApplication4.Models;

namespace WebApplication4.Areas.Admin.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, IWebHostEnvironment environment, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _environment = environment;
            _logger = logger;
        }

        private SmtpClient CreateSmtpClient()
        {
            return new SmtpClient
            {
                Host = _configuration["EmailSettings:Host"] ?? "smtp.gmail.com",
                Port = int.Parse(_configuration["EmailSettings:Port"] ?? "587"),
                EnableSsl = bool.Parse(_configuration["EmailSettings:EnableSsl"] ?? "true"),
                Credentials = new NetworkCredential(
                    _configuration["EmailSettings:Username"],
                    _configuration["EmailSettings:Password"]
                ),
                Timeout = 10000
            };
        }

        // ===== CORE EMAIL SENDING METHOD =====
        private async Task SendEmailAsync(string? toEmail, string subject, string body, bool isBodyHtml = false)
        {
            if (string.IsNullOrEmpty(toEmail))
            {
                _logger.LogWarning("Không thể gửi email: Email người nhận trống");
                return;
            }

            try
            {
                using var smtpClient = CreateSmtpClient();
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? _configuration["EmailSettings:Username"];
                var displayName = _configuration["EmailSettings:DisplayName"] ?? "Hotel Booking System";

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail!, displayName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = isBodyHtml,
                    BodyEncoding = Encoding.UTF8,
                    SubjectEncoding = Encoding.UTF8
                };

                mailMessage.To.Add(toEmail);

                // CC cho admin nếu cần
                var adminEmail = _configuration["EmailSettings:AdminEmail"];
                if (!string.IsNullOrEmpty(adminEmail))
                {
                    mailMessage.CC.Add(adminEmail);
                }

                await smtpClient.SendMailAsync(mailMessage);
                _logger.LogInformation($"Đã gửi email thành công đến {toEmail}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email đến {toEmail}");
                throw;
            }
        }

        // ===== BOOKING RELATED EMAILS =====

        public async Task SendBookingApprovedEmailAsync(Booking booking, Invoice invoice)
        {
            try
            {
                var subject = $"Xác nhận đặt phòng #{booking.Id}";
                var body = BuildBookingApprovedEmailBody(booking, invoice);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email xác nhận booking #{booking.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email xác nhận booking #{booking.Id}");
                throw;
            }
        }

        public async Task SendBookingCancelledEmailAsync(Booking booking, string? reason)
        {
            try
            {
                var subject = $"Thông báo hủy đặt phòng #{booking.Id}";
                var body = BuildBookingCancelledEmailBody(booking, reason);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email hủy booking #{booking.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email hủy booking #{booking.Id}");
                throw;
            }
        }

        public async Task SendReminderEmailAsync(Booking booking)
        {
            try
            {
                var subject = $"Nhắc nhở đặt phòng #{booking.Id}";
                var body = BuildReminderEmailBody(booking);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email nhắc nhở booking #{booking.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email nhắc nhở booking #{booking.Id}");
                throw;
            }
        }

        public async Task SendPaymentReminderEmailAsync(Booking booking, Invoice invoice)
        {
            try
            {
                var subject = $"Nhắc nhở thanh toán hóa đơn #{invoice.Code}";
                var body = BuildPaymentReminderEmailBody(booking, invoice);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email nhắc nhở thanh toán #{invoice.Code}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email nhắc nhở thanh toán #{invoice.Code}");
                throw;
            }
        }

        public async Task SendBookingCompletedEmailAsync(Booking booking)
        {
            try
            {
                var subject = $"Hoàn thành đặt phòng #{booking.Id}";
                var body = BuildBookingCompletedEmailBody(booking);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email hoàn thành booking #{booking.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email hoàn thành booking #{booking.Id}");
                throw;
            }
        }

        public async Task SendConfirmationEmailAsync(Booking booking, string confirmationLink)
        {
            try
            {
                var subject = $"Xác nhận đặt phòng #{booking.Id}";
                var body = BuildConfirmationEmailBody(booking, confirmationLink);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email xác nhận link booking #{booking.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email xác nhận link booking #{booking.Id}");
                throw;
            }
        }

        // ===== NEW METHODS =====

        public async Task SendCustomEmailAsync(Booking booking, string subject, string message)
        {
            try
            {
                var body = BuildCustomEmailBody(booking, subject, message);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email tùy chỉnh booking #{booking.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email tùy chỉnh booking #{booking.Id}");
                throw;
            }
        }

        public async Task SendCheckInEmailAsync(Booking booking)
        {
            try
            {
                var subject = $"Thông báo check-in thành công #{booking.Id}";
                var body = BuildCheckInEmailBody(booking);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email check-in booking #{booking.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email check-in booking #{booking.Id}");
                throw;
            }
        }

        public async Task SendCheckOutEmailAsync(Booking booking)
        {
            try
            {
                var subject = $"Cảm ơn và hẹn gặp lại #{booking.Id}";
                var body = BuildCheckOutEmailBody(booking);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email check-out booking #{booking.Id}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email check-out booking #{booking.Id}");
                throw;
            }
        }

        public async Task SendInvoicePaidEmailAsync(Booking booking, Invoice invoice)
        {
            try
            {
                var subject = $"Xác nhận thanh toán hóa đơn #{invoice.Code}";
                var body = BuildInvoicePaidEmailBody(booking, invoice);
                await SendEmailAsync(booking.User?.Email, subject, body, true);
                _logger.LogInformation($"Đã gửi email xác nhận thanh toán #{invoice.Code}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi gửi email xác nhận thanh toán #{invoice.Code}");
                throw;
            }
        }

        public async Task SendBulkEmailAsync(List<Booking> bookings, string subject, string message)
        {
            try
            {
                var tasks = new List<Task>();
                foreach (var booking in bookings)
                {
                    if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                    {
                        var body = BuildBulkEmailBody(booking, subject, message);
                        tasks.Add(SendEmailAsync(booking.User.Email, subject, body, true));
                    }
                }

                await Task.WhenAll(tasks);
                _logger.LogInformation($"Đã gửi email hàng loạt đến {tasks.Count} khách hàng");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi email hàng loạt");
                throw;
            }
        }

        // ===== EMAIL BODY BUILDERS =====

        private string BuildBookingApprovedEmailBody(Booking booking, Invoice invoice)
        {
            var sb = new StringBuilder();

            if (_environment.IsDevelopment())
            {
                // Simple template for development
                sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
                sb.AppendLine();
                sb.AppendLine($"Đặt phòng #{booking.Id} của bạn đã được xác nhận.");
                sb.AppendLine($"Phòng: {booking.Room?.Name}");
                sb.AppendLine($"Thời gian: {booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}");
                sb.AppendLine($"Số người: {booking.NumberOfPeople}");
                sb.AppendLine($"Tổng tiền: {booking.TotalPrice:N0} VNĐ");
                sb.AppendLine($"Mã hóa đơn: {invoice.Code}");
                sb.AppendLine($"Ngày hết hạn thanh toán: {invoice.DueDate:dd/MM/yyyy}");
                sb.AppendLine();
                sb.AppendLine("Cảm ơn bạn đã sử dụng dịch vụ!");
                sb.AppendLine("Hotel Booking System");
            }
            else
            {
                // HTML template for production
                sb.AppendLine($@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: #4CAF50; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background: #f9f9f9; }}
        .footer {{ padding: 20px; text-align: center; color: #666; }}
        .booking-info {{ background: white; padding: 15px; margin: 10px 0; border-left: 4px solid #4CAF50; }}
        .invoice-info {{ background: white; padding: 15px; margin: 10px 0; border-left: 4px solid #2196F3; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>ĐẶT PHÒNG THÀNH CÔNG</h1>
        </div>
        <div class='content'>
            <p>Xin chào <strong>{booking.User?.FirstName} {booking.User?.LastName}</strong>,</p>
            <p>Đặt phòng của bạn đã được xác nhận thành công. Dưới đây là thông tin chi tiết:</p>
            
            <div class='booking-info'>
                <h3>Thông tin đặt phòng</h3>
                <p><strong>Mã booking:</strong> #{booking.Id}</p>
                <p><strong>Phòng:</strong> {booking.Room?.Name}</p>
                <p><strong>Thời gian:</strong> {booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}</p>
                <p><strong>Số người:</strong> {booking.NumberOfPeople}</p>
                <p><strong>Tổng tiền:</strong> {booking.TotalPrice:N0} VNĐ</p>
            </div>

            <div class='invoice-info'>
                <h3>Thông tin hóa đơn</h3>
                <p><strong>Mã hóa đơn:</strong> {invoice.Code}</p>
                <p><strong>Số tiền:</strong> {invoice.Amount:N0} VNĐ</p>
                <p><strong>Ngày phát hành:</strong> {invoice.IssueDate:dd/MM/yyyy}</p>
                <p><strong>Hạn thanh toán:</strong> {invoice.DueDate:dd/MM/yyyy}</p>
            </div>

            <p>Vui lòng thanh toán hóa đơn trước ngày hết hạn.</p>
            <p>Nếu có bất kỳ câu hỏi nào, vui lòng liên hệ với chúng tôi.</p>
        </div>
        <div class='footer'>
            <p>Trân trọng,<br><strong>Hotel Booking System</strong></p>
        </div>
    </div>
</body>
</html>");
            }

            return sb.ToString();
        }

        private string BuildBookingCancelledEmailBody(Booking booking, string? reason)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine($"Đặt phòng #{booking.Id} của bạn đã bị hủy.");
            sb.AppendLine($"Phòng: {booking.Room?.Name}");
            sb.AppendLine($"Thời gian: {booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}");
            sb.AppendLine($"Số người: {booking.NumberOfPeople}");

            if (!string.IsNullOrEmpty(reason))
            {
                sb.AppendLine($"Lý do: {reason}");
            }

            sb.AppendLine();
            sb.AppendLine("Chúng tôi rất tiếc vì sự bất tiện này.");
            sb.AppendLine("Mọi thắc mắc xin liên hệ với chúng tôi.");
            sb.AppendLine();
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildReminderEmailBody(Booking booking)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine($"Đây là lời nhắc cho đặt phòng sắp tới của bạn:");
            sb.AppendLine($"Mã booking: #{booking.Id}");
            sb.AppendLine($"Phòng: {booking.Room?.Name}");
            sb.AppendLine($"Thời gian: {booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}");
            sb.AppendLine($"Số người: {booking.NumberOfPeople}");
            sb.AppendLine();
            sb.AppendLine("Chúng tôi mong được đón tiếp bạn!");
            sb.AppendLine();
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildPaymentReminderEmailBody(Booking booking, Invoice invoice)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine($"Hóa đơn #{invoice.Code} của bạn sắp đến hạn thanh toán:");
            sb.AppendLine($"Số tiền: {invoice.Amount:N0} VNĐ");
            sb.AppendLine($"Hạn thanh toán: {invoice.DueDate:dd/MM/yyyy}");
            sb.AppendLine();
            sb.AppendLine("Vui lòng thanh toán trước ngày hết hạn để tránh bị hủy booking.");
            sb.AppendLine();
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildBookingCompletedEmailBody(Booking booking)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine($"Đặt phòng #{booking.Id} của bạn đã hoàn thành.");
            sb.AppendLine($"Cảm ơn bạn đã sử dụng dịch vụ của chúng tôi!");

            if (booking.Rating.HasValue)
            {
                sb.AppendLine($"Đánh giá của bạn: {booking.Rating} sao");
            }

            if (!string.IsNullOrEmpty(booking.Review))
            {
                sb.AppendLine($"Nhận xét: {booking.Review}");
            }

            sb.AppendLine();
            sb.AppendLine("Chúng tôi mong được phục vụ bạn trong những lần tiếp theo!");
            sb.AppendLine();
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildConfirmationEmailBody(Booking booking, string confirmationLink)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine($"Vui lòng xác nhận đặt phòng #{booking.Id} bằng cách nhấp vào link dưới đây:");
            sb.AppendLine(confirmationLink);
            sb.AppendLine();
            sb.AppendLine($"Thông tin đặt phòng:");
            sb.AppendLine($"Phòng: {booking.Room?.Name}");
            sb.AppendLine($"Thời gian: {booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}");
            sb.AppendLine($"Số người: {booking.NumberOfPeople}");
            sb.AppendLine($"Tổng tiền: {booking.TotalPrice:N0} VNĐ");
            sb.AppendLine();
            sb.AppendLine("Link có hiệu lực trong 24 giờ.");
            sb.AppendLine();
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildCustomEmailBody(Booking booking, string subject, string message)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine(message);
            sb.AppendLine();
            sb.AppendLine($"Thông tin booking của bạn:");
            sb.AppendLine($"Mã: #{booking.Id}");
            sb.AppendLine($"Phòng: {booking.Room?.Name}");
            sb.AppendLine($"Thời gian: {booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}");
            sb.AppendLine();
            sb.AppendLine("Trân trọng,");
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildCheckInEmailBody(Booking booking)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine($"Chúc mừng! Bạn đã check-in thành công.");
            sb.AppendLine($"Mã booking: #{booking.Id}");
            sb.AppendLine($"Phòng: {booking.Room?.Name}");
            sb.AppendLine($"Thời gian check-in: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine();
            sb.AppendLine("Chúc bạn có những trải nghiệm tuyệt vời!");
            sb.AppendLine();
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildCheckOutEmailBody(Booking booking)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine($"Cảm ơn bạn đã sử dụng dịch vụ của chúng tôi!");
            sb.AppendLine($"Mã booking: #{booking.Id}");
            sb.AppendLine($"Phòng: {booking.Room?.Name}");
            sb.AppendLine($"Thời gian check-out: {DateTime.Now:dd/MM/yyyy HH:mm}");

            if (booking.Rating.HasValue || !string.IsNullOrEmpty(booking.Review))
            {
                sb.AppendLine();
                sb.AppendLine("Cảm ơn bạn đã đánh giá dịch vụ của chúng tôi!");
            }

            sb.AppendLine();
            sb.AppendLine("Hẹn gặp lại bạn trong những lần sau!");
            sb.AppendLine();
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildInvoicePaidEmailBody(Booking booking, Invoice invoice)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine($"Cảm ơn bạn đã thanh toán hóa đơn!");
            sb.AppendLine($"Mã hóa đơn: {invoice.Code}");
            sb.AppendLine($"Số tiền: {invoice.Amount:N0} VNĐ");
            sb.AppendLine($"Phương thức: {invoice.PaymentMethod}");
            sb.AppendLine($"Ngày thanh toán: {invoice.PaidDate:dd/MM/yyyy HH:mm}");
            sb.AppendLine();
            sb.AppendLine("Thông tin booking:");
            sb.AppendLine($"Mã: #{booking.Id}");
            sb.AppendLine($"Phòng: {booking.Room?.Name}");
            sb.AppendLine($"Thời gian: {booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}");
            sb.AppendLine();
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        private string BuildBulkEmailBody(Booking booking, string subject, string message)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Kính gửi {booking.User?.FirstName} {booking.User?.LastName},");
            sb.AppendLine();
            sb.AppendLine(message);
            sb.AppendLine();
            sb.AppendLine("Thông tin booking của bạn:");
            sb.AppendLine($"Mã: #{booking.Id}");
            sb.AppendLine($"Phòng: {booking.Room?.Name}");
            sb.AppendLine($"Thời gian: {booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}");
            sb.AppendLine($"Trạng thái: {booking.Status}");
            sb.AppendLine();
            sb.AppendLine("Trân trọng,");
            sb.AppendLine("Hotel Booking System");

            return sb.ToString();
        }

        // ===== UTILITY METHODS =====

        public async Task<bool> TestEmailConnectionAsync()
        {
            try
            {
                using var client = CreateSmtpClient();
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? _configuration["EmailSettings:Username"];

                var testMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail!),
                    Subject = "Test Email Connection",
                    Body = "This is a test email from Hotel Booking System",
                    IsBodyHtml = false
                };

                testMessage.To.Add(fromEmail!); // Send to self for testing

                await client.SendMailAsync(testMessage);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi kết nối email");
                return false;
            }
        }

        public string GetEmailSettingsInfo()
        {
            var host = _configuration["EmailSettings:Host"];
            var port = _configuration["EmailSettings:Port"];
            var username = _configuration["EmailSettings:Username"];
            var fromEmail = _configuration["EmailSettings:FromEmail"];

            return $"Host: {host}, Port: {port}, Username: {username}, From: {fromEmail}";
        }
    }
}