using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Utils;
using Razor.Templating.Core;
using System.Net.Sockets;
using System.Text;
using WebApplication4.Models.Emails;
using WebApplication4.Options;

namespace WebApplication4.Services
{
    public sealed class SmtpEmailSender : IBookingEmailSender
    {
        private readonly SmtpOptions _opt;
        private readonly IRazorTemplateEngine _razor;
        private readonly ILogger<SmtpEmailSender> _logger;

        // Timeout tổng cho một lần gửi (ms)
        private const int SmtpTimeoutMs = 15000;

        public SmtpEmailSender(
            IOptions<SmtpOptions> opt,
            IRazorTemplateEngine razor,
            ILogger<SmtpEmailSender> logger)
        {
            _opt = opt.Value;
            _razor = razor;
            _logger = logger;
        }

        public async Task SendBookingConfirmationAsync(BookingEmailModel model, string toEmail, string? icsContent)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                throw new ArgumentException("Recipient email is required.", nameof(toEmail));

            var html = await _razor.RenderAsync("/Views/Emails/InvoiceEmail.cshtml", model);



            var msg = CreateBaseMessage(
                subject: $"Xác nhận đặt phòng: {model.RoomName} – {model.StartTime:dd/MM/yyyy}",
                toEmail: toEmail,
                htmlBody: html
            );

            // Đính kèm file .ics nếu có
            if (!string.IsNullOrWhiteSpace(icsContent))
            {
                var bytes = Encoding.UTF8.GetBytes(icsContent);
                var attachment = new MimePart("text", "calendar")
                {
                    Content = new MimeContent(new MemoryStream(bytes), ContentEncoding.Default),
                    ContentTransferEncoding = ContentEncoding.Base64,
                    FileName = "booking.ics"
                };
                // Bổ sung tham số method/charset cho đúng chuẩn iCal
                attachment.ContentType.Charset = "utf-8";
                attachment.ContentType.Parameters.Add("method", "REQUEST");

                var builder = new BodyBuilder { HtmlBody = html };
                builder.Attachments.Add(attachment);
                msg.Body = builder.ToMessageBody();
            }

            await SendAsyncWithRetry(msg);
        }

        public async Task SendInvoiceAsync(InvoiceEmailModel model, string toEmail)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                throw new ArgumentException("Recipient email is required.", nameof(toEmail));

            var html = await _razor.RenderAsync("/Views/Shared/Emails/Invoice.cshtml", model);

            var msg = CreateBaseMessage(
                subject: $"Hóa đơn đặt phòng: {model.RoomName} – {model.Total:n0} đ",
                toEmail: toEmail,
                htmlBody: html
            );

            await SendAsyncWithRetry(msg);
        }

        // ---------------- helpers ----------------

        private MimeMessage CreateBaseMessage(string subject, string toEmail, string htmlBody)
        {
            var msg = new MimeMessage();

            // From
            msg.From.Add(
                string.IsNullOrWhiteSpace(_opt.FromName)
                    ? MailboxAddress.Parse(_opt.FromEmail)
                    : new MailboxAddress(_opt.FromName, _opt.FromEmail)
            );

            // To + subject
            msg.To.Add(MailboxAddress.Parse(toEmail));
            msg.Subject = subject;

            // Headers hữu ích
            msg.MessageId = msg.MessageId ?? MimeUtils.GenerateMessageId("web-booking.local");
            msg.Headers.Add("X-Priority", "3"); // Normal

            // Body
            var body = new BodyBuilder { HtmlBody = htmlBody };
            msg.Body = body.ToMessageBody();

            return msg;
        }

        /// <summary>
        /// Gửi email với retry (3 lần) và fallback cổng 465 nếu 587 lỗi.
        /// </summary>
        private async Task SendAsyncWithRetry(MimeMessage msg, CancellationToken ct = default)
        {
            var attempts = 0;
            Exception? lastEx = null;

            while (attempts < 3)
            {
                attempts++;
                try
                {
                    await SendOnceAsync(msg, _opt.Host, _opt.Port, _opt.UseStartTls, ct); //_opt.UseStartTls
                    return; // success
                }
                catch (SmtpCommandException ex) { lastEx = ex; _logger.LogWarning(ex, "SMTP command failed (attempt {Attempt})", attempts); }
                catch (SmtpProtocolException ex) { lastEx = ex; _logger.LogWarning(ex, "SMTP protocol failed (attempt {Attempt})", attempts); }
                catch (SocketException ex) { lastEx = ex; _logger.LogWarning(ex, "Socket exception (attempt {Attempt})", attempts); }
                catch (IOException ex) { lastEx = ex; _logger.LogWarning(ex, "I/O exception (attempt {Attempt})", attempts); }

                // Fallback: nếu đang dùng 587/STARTTLS mà lỗi, thử 465/SSL
                if (attempts == 1 && _opt.Port == 587)
                {
                    try
                    {
                        _logger.LogInformation("Retry with SSL on connect (port 465) fallback");
                        await SendOnceAsync(msg, _opt.Host, 465, useStartTls: false, ct: ct, forceSslOnConnect: true);
                        return;
                    }
                    catch (Exception ex)
                    {
                        lastEx = ex;
                        _logger.LogWarning(ex, "Fallback 465 failed (attempt {Attempt})", attempts);
                    }
                }

                // Backoff: 1s, 2s, 4s
                var delayMs = (int)Math.Pow(2, attempts - 1) * 1000;
                await Task.Delay(delayMs, ct);
            }

            _logger.LogError(lastEx, "Failed to send email after {Attempts} attempts", attempts);
            throw new InvalidOperationException("Send email failed.", lastEx);
        }

        private async Task SendOnceAsync(
            MimeMessage msg,
            string host,
            int port,
            bool useStartTls,
            CancellationToken ct,
            bool forceSslOnConnect = false)
        {
            using var client = new MailKit.Net.Smtp.SmtpClient();

            // Ép dùng user/pass, tránh XOAUTH2
            client.AuthenticationMechanisms.Remove("XOAUTH2");

            client.Timeout = SmtpTimeoutMs;

            // Kết nối
            var secure = forceSslOnConnect
                ? SecureSocketOptions.SslOnConnect
                : (useStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto);

            await client.ConnectAsync(host, port, secure, ct);

            // Auth nếu có user
            if (!string.IsNullOrWhiteSpace(_opt.User))
            {
                var pass = new string((_opt.Pass ?? string.Empty).Where(c => !char.IsWhiteSpace(c)).ToArray());
                await client.AuthenticateAsync(_opt.User, _opt.Pass, ct);
            }

            await client.SendAsync(msg, ct);
            await client.DisconnectAsync(true, ct);
        }
    }
}
