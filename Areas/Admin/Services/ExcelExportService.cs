using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using System.Linq;
using WebApplication4.Models;

namespace WebApplication4.Services
{
    public class ExcelExportService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ExcelExportService> _logger;

        public ExcelExportService(AppDbContext context, ILogger<ExcelExportService> logger)
        {
            _context = context;
            _logger = logger;

            // ✅ Version 5.x không cần set license
        }

        public async Task<byte[]> ExportBookingsToExcelAsync(DateTime? fromDate, DateTime? toDate, string? status, int? roomId)
        {
            try
            {
                var query = _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .AsQueryable();

                if (fromDate.HasValue)
                    query = query.Where(b => b.StartTime >= fromDate.Value);

                if (toDate.HasValue)
                    query = query.Where(b => b.StartTime <= toDate.Value.AddDays(1));

                if (!string.IsNullOrEmpty(status) && status != "All")
                    query = query.Where(b => b.Status == status);

                if (roomId.HasValue && roomId > 0)
                    query = query.Where(b => b.RoomId == roomId);

                var bookings = await query
                    .OrderByDescending(b => b.StartTime)
                    .ToListAsync();

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Bookings");

                // Tiêu đề
                worksheet.Cells[1, 1].Value = "DANH SÁCH ĐƠN ĐẶT PHÒNG";
                worksheet.Cells[1, 1, 1, 8].Merge = true;
                worksheet.Cells[1, 1].Style.Font.Bold = true;
                worksheet.Cells[1, 1].Style.Font.Size = 16;
                worksheet.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                // Headers
                var headers = new string[] { "Mã Booking", "Khách hàng", "Email", "Phòng", "Thời gian", "Số người", "Tổng tiền", "Trạng thái" };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[3, i + 1].Value = headers[i];
                    worksheet.Cells[3, i + 1].Style.Font.Bold = true;
                }

                // Dữ liệu
                int row = 4;
                foreach (var booking in bookings)
                {
                    worksheet.Cells[row, 1].Value = booking.Id;
                    worksheet.Cells[row, 2].Value = $"{booking.User?.LastName} {booking.User?.FirstName}";
                    worksheet.Cells[row, 3].Value = booking.User?.Email;
                    worksheet.Cells[row, 4].Value = booking.Room?.Name;
                    worksheet.Cells[row, 5].Value = $"{booking.StartTime:dd/MM/yyyy HH:mm} - {booking.EndTime:HH:mm}";
                    worksheet.Cells[row, 6].Value = booking.NumberOfPeople;
                    worksheet.Cells[row, 7].Value = booking.TotalPrice;
                    worksheet.Cells[row, 8].Value = GetStatusText(booking.Status);

                    worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0";
                    row++;
                }

                // Auto-fit columns
                for (int i = 1; i <= headers.Length; i++)
                {
                    worksheet.Column(i).AutoFit();
                }

                return package.GetAsByteArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xuất file Excel bookings");
                throw;
            }
        }

        public async Task<byte[]> ExportInvoicesToExcelAsync(DateTime? fromDate, DateTime? toDate, string? status)
        {
            try
            {
                var query = _context.Invoices
                    .Include(i => i.Booking)
                    .ThenInclude(b => b.User)
                    .AsQueryable();

                if (fromDate.HasValue)
                    query = query.Where(i => i.IssueDate >= fromDate.Value);

                if (toDate.HasValue)
                    query = query.Where(i => i.IssueDate <= toDate.Value.AddDays(1));

                if (!string.IsNullOrEmpty(status) && status != "All")
                    query = query.Where(i => i.Status == status);

                var invoices = await query
                    .OrderByDescending(i => i.IssueDate)
                    .ToListAsync();

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Invoices");

                worksheet.Cells[1, 1].Value = "DANH SÁCH HÓA ĐƠN";
                worksheet.Cells[1, 1, 1, 7].Merge = true;
                worksheet.Cells[1, 1].Style.Font.Bold = true;
                worksheet.Cells[1, 1].Style.Font.Size = 16;

                var headers = new string[] { "Mã HĐ", "Mã Booking", "Khách hàng", "Số tiền", "Ngày phát hành", "Hạn thanh toán", "Trạng thái" };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[3, i + 1].Value = headers[i];
                    worksheet.Cells[3, i + 1].Style.Font.Bold = true;
                }

                int row = 4;
                foreach (var invoice in invoices)
                {
                    worksheet.Cells[row, 1].Value = invoice.Code;
                    worksheet.Cells[row, 2].Value = invoice.BookingId;
                    worksheet.Cells[row, 3].Value = $"{invoice.Booking?.User?.LastName} {invoice.Booking?.User?.FirstName}";
                    worksheet.Cells[row, 4].Value = invoice.Amount;
                    worksheet.Cells[row, 5].Value = invoice.IssueDate.ToString("dd/MM/yyyy");
                    worksheet.Cells[row, 6].Value = invoice.DueDate?.ToString("dd/MM/yyyy") ?? "";
                    worksheet.Cells[row, 7].Value = GetInvoiceStatusText(invoice.Status);

                    worksheet.Cells[row, 4].Style.Numberformat.Format = "#,##0";
                    row++;
                }

                for (int i = 1; i <= headers.Length; i++)
                {
                    worksheet.Column(i).AutoFit();
                }

                return package.GetAsByteArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xuất file Excel invoices");
                throw;
            }
        }

        public async Task<byte[]> ExportStatisticsToExcelAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var bookings = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .Where(b => b.BookingDate >= fromDate && b.BookingDate <= toDate)
                    .ToListAsync();

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Thống kê");

                worksheet.Cells[1, 1].Value = "BÁO CÁO THỐNG KÊ";
                worksheet.Cells[1, 1, 1, 2].Merge = true;
                worksheet.Cells[1, 1].Style.Font.Bold = true;

                var totalBookings = bookings.Count;
                var totalRevenue = bookings.Where(b => b.Status != "Cancelled").Sum(b => b.TotalPrice);

                worksheet.Cells[3, 1].Value = "Khoảng thời gian:";
                worksheet.Cells[3, 2].Value = $"{fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy}";

                worksheet.Cells[4, 1].Value = "Tổng số booking:";
                worksheet.Cells[4, 2].Value = totalBookings;

                worksheet.Cells[5, 1].Value = "Tổng doanh thu:";
                worksheet.Cells[5, 2].Value = totalRevenue;
                worksheet.Cells[5, 2].Style.Numberformat.Format = "#,##0";

                worksheet.Column(1).AutoFit();
                worksheet.Column(2).AutoFit();

                return package.GetAsByteArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xuất file Excel thống kê");
                throw;
            }
        }

        private string GetStatusText(string status)
        {
            return status switch
            {
                "Pending" => "Chờ duyệt",
                "Confirmed" => "Đã xác nhận",
                "Completed" => "Hoàn thành",
                "Cancelled" => "Đã hủy",
                _ => status
            };
        }

        private string GetInvoiceStatusText(string status)
        {
            return status switch
            {
                "Pending" => "Chờ thanh toán",
                "Paid" => "Đã thanh toán",
                "Cancelled" => "Đã hủy",
                _ => status
            };
        }
    }
}