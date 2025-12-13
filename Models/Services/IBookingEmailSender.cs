using System.Threading.Tasks;
using WebApplication4.Models.Emails;

namespace WebApplication4.Services
{
    public interface IBookingEmailSender
    {
        Task SendBookingConfirmationAsync(BookingEmailModel model, string toEmail, string icsContent);
        Task SendInvoiceAsync(InvoiceEmailModel model, string toEmail);
    }
}
