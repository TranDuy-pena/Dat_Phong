// Areas/Admin/Controllers/InvoicesController.cs
using Microsoft.AspNetCore.Authorization; // ✅ FIX: chặn bypass admin
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using WebApplication4.Models;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // ✅ FIX: chỉ Admin mới vào được /Admin/Invoices
    public class InvoicesController : Controller
    {
        private readonly AppDbContext _context;
        public InvoicesController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate)
        {
            var q = _context.Invoices.AsQueryable();
            if (fromDate.HasValue) q = q.Where(i => i.IssueDate >= fromDate.Value.Date);
            if (toDate.HasValue) q = q.Where(i => i.IssueDate <= toDate.Value.Date);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            var list = await q.OrderByDescending(i => i.IssueDate).ToListAsync();
            return View(list);
        }

        [HttpGet]
        public IActionResult ExportExcel(DateTime? fromDate, DateTime? toDate)
        {
            var q = _context.Invoices.AsQueryable();
            if (fromDate.HasValue) q = q.Where(i => i.IssueDate >= fromDate.Value.Date);
            if (toDate.HasValue) q = q.Where(i => i.IssueDate <= toDate.Value.Date);

            var list = q.OrderByDescending(i => i.IssueDate).ToList();

            // EPPlus v8+ license set
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Danh sách hóa đơn");

            // Header
            ws.Cells["A1"].Value = "Mã hóa đơn";
            ws.Cells["B1"].Value = "Mã đặt phòng";
            ws.Cells["C1"].Value = "Số tiền";
            ws.Cells["D1"].Value = "Ngày phát hành";
            ws.Cells["E1"].Value = "Ghi chú";

            using (var r = ws.Cells["A1:E1"])
            {
                r.Style.Font.Bold = true;
                r.Style.Fill.PatternType = ExcelFillStyle.Solid;
                r.Style.Fill.BackgroundColor.SetColor(Color.LightSteelBlue);
                r.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            int row = 2;
            foreach (var inv in list)
            {
                ws.Cells[row, 1].Value = inv.Code;
                ws.Cells[row, 2].Value = inv.BookingId;
                ws.Cells[row, 3].Value = inv.Amount;
                ws.Cells[row, 3].Style.Numberformat.Format = "#,##0 \"VNĐ\"";
                ws.Cells[row, 4].Value = inv.IssueDate.ToString("dd/MM/yyyy");
                ws.Cells[row, 5].Value = inv.Note;
                row++;
            }

            ws.Cells.AutoFitColumns();

            var fileBytes = package.GetAsByteArray();
            string fileName = $"DanhSachHoaDon_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
    }
}
