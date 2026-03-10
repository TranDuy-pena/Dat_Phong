using Microsoft.AspNetCore.Authorization; // ✅ FIX: chặn bypass admin
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using WebApplication4.Areas.Admin.Services;
using WebApplication4.Models;
using WebApplication4.Services;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // ✅ FIX: chỉ Admin mới vào được /Admin/Orders
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly EmailService _emailService;
        private readonly ExcelExportService _excelExportService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(AppDbContext context, EmailService emailService,
            ILogger<OrdersController> logger, ExcelExportService excelExportService)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
            _excelExportService = excelExportService;
            ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
        }

        // ===== INDEX - Hiển thị danh sách booking =====
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? status, int? roomId, string? search)
        {
            try
            {
                var query = _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .Include(b => b.Invoices)
                    .AsQueryable();

                // Lọc theo ngày
                if (fromDate.HasValue)
                    query = query.Where(b => b.StartTime.Date >= fromDate.Value.Date);

                if (toDate.HasValue)
                    query = query.Where(b => b.StartTime.Date <= toDate.Value.Date);

                // Lọc theo trạng thái
                if (!string.IsNullOrEmpty(status) && status != "All")
                    query = query.Where(b => b.Status == status);

                // Lọc theo phòng
                if (roomId.HasValue && roomId > 0)
                    query = query.Where(b => b.RoomId == roomId);

                // Tìm kiếm
                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(b =>
                        b.Id.ToString().Contains(search) ||
                        (b.User != null && b.User.Email.Contains(search)) ||
                        (b.User != null && (b.User.FirstName + " " + b.User.LastName).Contains(search)) ||
                        (b.Room != null && b.Room.Name.Contains(search))
                    );
                }

                // Lấy dữ liệu
                var bookings = await query
                    .OrderByDescending(b => b.StartTime)
                    .ToListAsync();

                // ViewBag data
                ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
                ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
                ViewBag.Status = status;
                ViewBag.RoomId = roomId;
                ViewBag.Search = search;
                ViewBag.Rooms = await _context.Rooms.ToListAsync();

                // Thống kê nhanh
                ViewBag.TotalBookings = await _context.Bookings.CountAsync();
                ViewBag.PendingBookings = await _context.Bookings.CountAsync(b => b.Status == "Pending");
                ViewBag.ConfirmedBookings = await _context.Bookings.CountAsync(b => b.Status == "Confirmed");
                ViewBag.TotalRevenue = await _context.Bookings
                    .Where(b => b.Status == "Completed" || b.Status == "Confirmed")
                    .SumAsync(b => b.TotalPrice);

                return View(bookings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách booking");
                TempData["Error"] = "Có lỗi xảy ra khi tải dữ liệu";
                return View(new List<Booking>());
            }
        }

        // ===== DETAILS - Chi tiết booking =====
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                TempData["Error"] = "Không tìm thấy booking";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .Include(b => b.Invoices)
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                // Lấy invoices liên quan
                var invoices = await _context.Invoices
                    .Where(i => i.BookingId == id)
                    .ToListAsync();
                ViewBag.Invoices = invoices;

                // Lấy lịch sử hoạt động
                var activities = await GetBookingActivitiesAsync(id.Value);
                ViewBag.Activities = activities;

                return View(booking);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải chi tiết booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi tải chi tiết booking";
                return RedirectToAction(nameof(Index));
            }
        }

        // ===== EDIT - Chỉnh sửa booking =====
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                TempData["Error"] = "Không tìm thấy booking";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                ViewBag.Rooms = await _context.Rooms.ToListAsync();
                return View(booking);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải form chỉnh sửa booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi tải form chỉnh sửa";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,StartTime,EndTime,RoomId,TotalPrice,Status,Note,NumberOfPeople,SpecialRequests")] Booking booking)
        {
            if (id != booking.Id)
            {
                TempData["Error"] = "ID không khớp";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var existingBooking = await _context.Bookings.FindAsync(id);
                if (existingBooking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                // Kiểm tra phòng trống
                var isRoomAvailable = !await _context.Bookings
                    .AnyAsync(b => b.RoomId == booking.RoomId &&
                                  b.Id != booking.Id &&
                                  b.StartTime < booking.EndTime &&
                                  b.EndTime > booking.StartTime &&
                                  b.Status != "Cancelled");

                if (!isRoomAvailable)
                {
                    ModelState.AddModelError("", "Phòng đã được đặt trong khoảng thời gian này!");
                    ViewBag.Rooms = await _context.Rooms.ToListAsync();
                    return View(booking);
                }

                // Ghi log thay đổi
                var changes = GetBookingChanges(existingBooking, booking);

                // Cập nhật thông tin
                existingBooking.StartTime = booking.StartTime;
                existingBooking.EndTime = booking.EndTime;
                existingBooking.RoomId = booking.RoomId;
                existingBooking.TotalPrice = booking.TotalPrice;
                existingBooking.Status = booking.Status;
                existingBooking.Note = booking.Note;
                existingBooking.NumberOfPeople = booking.NumberOfPeople;
                existingBooking.SpecialRequests = booking.SpecialRequests;
                existingBooking.UpdatedAt = DateTime.Now;

                _context.Update(existingBooking);

                // Lưu lịch sử thay đổi
                if (!string.IsNullOrEmpty(changes))
                {
                    await SaveBookingActivityAsync(id, "Cập nhật", changes);
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Cập nhật booking thành công!";
                return RedirectToAction(nameof(Details), new { id = booking.Id });
            }
            catch (DbUpdateConcurrencyException ex)
            {
                if (!await BookingExists(booking.Id))
                {
                    TempData["Error"] = "Booking không tồn tại";
                    return RedirectToAction(nameof(Index));
                }
                _logger.LogError(ex, "Lỗi concurency khi cập nhật booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi cập nhật";
                return View(booking);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi cập nhật booking";
                ViewBag.Rooms = await _context.Rooms.ToListAsync();
                return View(booking);
            }
        }

        // ===== APPROVE - Duyệt booking =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                if (booking.IsApproved)
                {
                    TempData["Warning"] = "Booking này đã được duyệt trước đó!";
                    return RedirectToAction(nameof(Index));
                }

                // Cập nhật booking
                booking.IsApproved = true;
                booking.ConfirmedAt = DateTime.Now;
                booking.Status = "Confirmed";
                booking.UpdatedAt = DateTime.Now;

                _context.Bookings.Update(booking);

                // Tạo hóa đơn
                var invoice = new Invoice
                {
                    Code = "INV-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    BookingId = booking.Id,
                    Amount = booking.TotalPrice,
                    IssueDate = DateTime.Today,
                    DueDate = DateTime.Today.AddDays(7),
                    Status = "Pending",
                    Note = "Tạo tự động khi duyệt booking"
                };
                _context.Invoices.Add(invoice);

                // Lưu lịch sử
                await SaveBookingActivityAsync(id, "Duyệt booking", "Booking đã được duyệt và tạo hóa đơn");

                await _context.SaveChangesAsync();

                // Gửi email thông báo
                if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                {
                    await _emailService.SendBookingApprovedEmailAsync(booking, invoice);
                }

                TempData["Success"] = "Đã duyệt booking và gửi email thông báo!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi duyệt booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi duyệt booking";
                return RedirectToAction(nameof(Index));
            }
        }

        // ===== CANCEL - Hủy booking =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? reason)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                if (booking.Status == "Cancelled")
                {
                    TempData["Warning"] = "Booking này đã bị hủy trước đó!";
                    return RedirectToAction(nameof(Index));
                }

                // Cập nhật trạng thái
                booking.Status = "Cancelled";
                booking.IsApproved = false;
                booking.CancelledAt = DateTime.Now;
                booking.Note = $"Hủy bởi admin. Lý do: {reason ?? "Không có lý do"}";
                booking.UpdatedAt = DateTime.Now;

                _context.Bookings.Update(booking);

                // Lưu lịch sử
                await SaveBookingActivityAsync(id, "Hủy booking", $"Lý do: {reason}");

                await _context.SaveChangesAsync();

                // Gửi email thông báo hủy
                if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                {
                    await _emailService.SendBookingCancelledEmailAsync(booking, reason);
                }

                TempData["Success"] = "Đã hủy booking thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi hủy booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi hủy booking";
                return RedirectToAction(nameof(Index));
            }
        }

        // ===== DELETE - Xóa booking =====
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                TempData["Error"] = "Không tìm thấy booking";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                return View(booking);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải form xóa booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi tải form xóa";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var booking = await _context.Bookings
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                // Kiểm tra và xóa invoices liên quan
                bool hasInvoices = await _context.Invoices
                    .AnyAsync(i => i.BookingId == id);

                if (hasInvoices)
                {
                    var invoicesToDelete = await _context.Invoices
                        .Where(i => i.BookingId == id)
                        .ToListAsync();
                    _context.Invoices.RemoveRange(invoicesToDelete);
                }

                // Xóa booking
                _context.Bookings.Remove(booking);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Đã xóa booking thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi xóa booking";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ===== QUICK ACTIONS - Thao tác nhanh =====
        [HttpPost]
        [ValidateAntiForgeryToken] // ✅ FIX CSRF
        public async Task<IActionResult> QuickAction(int id, string action)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (booking == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy booking" });
                }

                string message = "";
                switch (action)
                {
                    case "mark-completed":
                        booking.Status = "Completed";
                        booking.UpdatedAt = DateTime.Now;
                        message = "Đã đánh dấu hoàn thành";
                        await SaveBookingActivityAsync(id, "Hoàn thành", "Booking đã được đánh dấu hoàn thành");
                        break;

                    case "mark-processing":
                        booking.Status = "Processing";
                        booking.UpdatedAt = DateTime.Now;
                        message = "Đã đánh dấu đang xử lý";
                        await SaveBookingActivityAsync(id, "Xử lý", "Booking đã được chuyển sang trạng thái đang xử lý");
                        break;

                    case "send-reminder":
                        if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                        {
                            await _emailService.SendReminderEmailAsync(booking);
                            message = "Đã gửi email nhắc nhở";
                            await SaveBookingActivityAsync(id, "Nhắc nhở", "Đã gửi email nhắc nhở cho khách hàng");
                        }
                        else
                        {
                            return Json(new { success = false, message = "Không thể gửi email" });
                        }
                        break;

                    case "resend-confirmation":
                        if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                        {
                            var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.BookingId == id);
                            if (invoice != null)
                            {
                                await _emailService.SendBookingApprovedEmailAsync(booking, invoice);
                                message = "Đã gửi lại email xác nhận";
                                await SaveBookingActivityAsync(id, "Gửi lại email", "Đã gửi lại email xác nhận cho khách hàng");
                            }
                        }
                        break;

                    default:
                        return Json(new { success = false, message = "Thao tác không hợp lệ" });
                }

                if (action != "send-reminder" && action != "resend-confirmation")
                {
                    _context.Bookings.Update(booking);
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thực hiện quick action {Action} cho booking #{BookingId}", action, id);
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        // ===== CALENDAR DATA - Dữ liệu cho lịch =====
        [HttpGet]
        public async Task<IActionResult> GetCalendarData()
        {
            try
            {
                var events = await _context.Bookings
                    .Where(b => b.IsApproved && b.Status != "Cancelled")
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .Select(b => new
                    {
                        title = (b.Room != null ? b.Room.Name : "No Room") + " - " + (b.User != null ? b.User.LastName + " " + b.User.FirstName : "No User"),
                        start = b.StartTime,
                        end = b.EndTime,
                        id = b.Id,
                        color = b.Status == "Confirmed" ? "#28a745" :
                               b.Status == "Completed" ? "#17a2b8" :
                               b.Status == "Processing" ? "#ffc107" : "#6c757d",
                        textColor = "#ffffff",
                        status = b.Status
                    })
                    .ToListAsync();

                return Json(events);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy dữ liệu calendar");
                return Json(new List<object>());
            }
        }

        // ===== CHECK-IN / CHECK-OUT =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(int id)
        {
            try
            {
                var booking = await _context.Bookings.FindAsync(id);
                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                if (booking.Status != "Confirmed")
                {
                    TempData["Error"] = "Chỉ có thể check-in booking đã được xác nhận";
                    return RedirectToAction(nameof(Details), new { id });
                }

                booking.ActualCheckIn = DateTime.Now;
                booking.Status = "CheckedIn";
                booking.UpdatedAt = DateTime.Now;

                _context.Bookings.Update(booking);

                // Lưu lịch sử và gửi email
                await SaveBookingActivityAsync(id, "Check-in", "Khách hàng đã check-in");
                await _emailService.SendCheckInEmailAsync(booking);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Đã check-in thành công!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi check-in booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi check-in";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckOut(int id, int? rating, string? review)
        {
            try
            {
                var booking = await _context.Bookings.FindAsync(id);
                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                booking.ActualCheckOut = DateTime.Now;
                booking.Status = "Completed";
                booking.Rating = rating;
                booking.Review = review;
                booking.UpdatedAt = DateTime.Now;

                _context.Bookings.Update(booking);

                // Lưu lịch sử và gửi email
                await SaveBookingActivityAsync(id, "Check-out", "Khách hàng đã check-out");
                await _emailService.SendCheckOutEmailAsync(booking);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Đã check-out thành công!";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi check-out booking #{BookingId}", id);
                TempData["Error"] = "Có lỗi xảy ra khi check-out";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ===== TẠO HÓA ĐƠN THỦ CÔNG =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateManualInvoice(int bookingId, decimal amount, string? note)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .FirstOrDefaultAsync(b => b.Id == bookingId);

                if (booking == null)
                {
                    TempData["Error"] = "Không tìm thấy booking";
                    return RedirectToAction(nameof(Index));
                }

                var invoice = new Invoice
                {
                    Code = "INV-MAN-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    BookingId = bookingId,
                    Amount = amount,
                    IssueDate = DateTime.Today,
                    DueDate = DateTime.Today.AddDays(7),
                    Status = "Pending",
                    Note = note ?? "Hóa đơn được tạo thủ công"
                };

                _context.Invoices.Add(invoice);

                // Lưu lịch sử
                await SaveBookingActivityAsync(bookingId, "Tạo hóa đơn", $"Hóa đơn thủ công: {invoice.Code} - {amount:N0} VNĐ");

                await _context.SaveChangesAsync();

                TempData["Success"] = $"Đã tạo hóa đơn {invoice.Code} thành công!";
                return RedirectToAction(nameof(Details), new { id = bookingId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo hóa đơn thủ công cho booking #{BookingId}", bookingId);
                TempData["Error"] = "Có lỗi xảy ra khi tạo hóa đơn";
                return RedirectToAction(nameof(Details), new { id = bookingId });
            }
        }

        // ===== XUẤT EXCEL =====
        public async Task<IActionResult> ExportBookingsToExcel(DateTime? fromDate, DateTime? toDate, string? status, int? roomId)
        {
            try
            {
                var fileContents = await _excelExportService.ExportBookingsToExcelAsync(fromDate, toDate, status, roomId);
                var fileName = $"Bookings_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                TempData["Success"] = $"Đã xuất file Excel với dữ liệu bookings!";
                return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xuất Excel bookings");
                TempData["Error"] = "Có lỗi xảy ra khi xuất file Excel";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> ExportInvoicesToExcel(DateTime? fromDate, DateTime? toDate, string? status)
        {
            try
            {
                var fileContents = await _excelExportService.ExportInvoicesToExcelAsync(fromDate, toDate, status);
                var fileName = $"Invoices_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                TempData["Success"] = $"Đã xuất file Excel với dữ liệu hóa đơn!";
                return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xuất Excel invoices");
                TempData["Error"] = "Có lỗi xảy ra khi xuất file Excel";
                return RedirectToAction(nameof(Index));
            }
        }

        // ===== THỐNG KÊ & BÁO CÁO =====
        public async Task<IActionResult> Statistics()
        {
            try
            {
                var today = DateTime.Today;
                var startOfMonth = new DateTime(today.Year, today.Month, 1);
                var startOfYear = new DateTime(today.Year, 1, 1);

                var stats = new
                {
                    TotalBookings = await _context.Bookings.CountAsync(),
                    TodayBookings = await _context.Bookings.CountAsync(b => b.BookingDate.Date == today),
                    MonthlyBookings = await _context.Bookings.CountAsync(b => b.BookingDate >= startOfMonth),
                    YearlyBookings = await _context.Bookings.CountAsync(b => b.BookingDate >= startOfYear),
                    PendingBookings = await _context.Bookings.CountAsync(b => b.Status == "Pending"),
                    ConfirmedBookings = await _context.Bookings.CountAsync(b => b.Status == "Confirmed"),
                    CompletedBookings = await _context.Bookings.CountAsync(b => b.Status == "Completed"),
                    CancelledBookings = await _context.Bookings.CountAsync(b => b.Status == "Cancelled"),
                    TotalRevenue = await _context.Bookings
                        .Where(b => b.Status == "Completed" || b.Status == "Confirmed")
                        .SumAsync(b => b.TotalPrice)
                };

                // Thống kê theo phòng
                var roomStats = await _context.Bookings
                    .Include(b => b.Room)
                    .Where(b => b.Status == "Completed" || b.Status == "Confirmed")
                    .GroupBy(b => b.RoomId)
                    .Select(g => new
                    {
                        RoomName = g.First().Room != null ? g.First().Room.Name : "Unknown",
                        BookingCount = g.Count(),
                        TotalRevenue = g.Sum(b => b.TotalPrice)
                    })
                    .ToListAsync();

                // Thống kê theo tháng
                var monthlyStats = await _context.Bookings
                    .Where(b => b.BookingDate.Year == today.Year)
                    .GroupBy(b => new { b.BookingDate.Year, b.BookingDate.Month })
                    .Select(g => new
                    {
                        Month = g.Key.Month,
                        Year = g.Key.Year,
                        BookingCount = g.Count(),
                        Revenue = g.Sum(b => b.TotalPrice)
                    })
                    .OrderBy(g => g.Year).ThenBy(g => g.Month)
                    .ToListAsync();

                ViewBag.RoomStats = roomStats;
                ViewBag.MonthlyStats = monthlyStats;
                return View(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải thống kê");
                TempData["Error"] = "Có lỗi xảy ra khi tải thống kê";
                return View();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken] // ✅ FIX CSRF
        public async Task<IActionResult> ExportStatisticsToExcel(DateTime fromDate, DateTime toDate)
        {
            try
            {
                var fileContents = await _excelExportService.ExportStatisticsToExcelAsync(fromDate, toDate);
                var fileName = $"Statistics_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                TempData["Success"] = $"Đã xuất file Excel thống kê!";
                return File(fileContents, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xuất Excel thống kê");
                TempData["Error"] = "Có lỗi xảy ra khi xuất file Excel";
                return RedirectToAction(nameof(Statistics));
            }
        }

        // ===== GỬI EMAIL HÀNG LOẠT =====
        [HttpPost]
        [ValidateAntiForgeryToken] // ✅ FIX CSRF
        public async Task<IActionResult> SendBulkEmail(string[] bookingIds, string subject, string message)
        {
            try
            {
                var bookings = await _context.Bookings
                    .Include(b => b.User)
                    .Where(b => bookingIds.Contains(b.Id.ToString()))
                    .ToListAsync();

                var sentCount = 0;
                foreach (var booking in bookings)
                {
                    if (booking.User != null && !string.IsNullOrEmpty(booking.User.Email))
                    {
                        await _emailService.SendCustomEmailAsync(booking, subject, message);

                        // Lưu lịch sử
                        await SaveBookingActivityAsync(booking.Id, "Email hàng loạt", $"Đã gửi email: {subject}");

                        sentCount++;
                    }
                }

                return Json(new { success = true, message = $"Đã gửi email đến {sentCount} khách hàng" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi email hàng loạt");
                return Json(new { success = false, message = "Có lỗi xảy ra khi gửi email" });
            }
        }

        // ===== API CHO AJAX =====
        [HttpGet]
        public async Task<IActionResult> GetBookingInfo(int id)
        {
            try
            {
                var booking = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .Select(b => new
                    {
                        b.Id,
                        b.StartTime,
                        b.EndTime,
                        b.TotalPrice,
                        b.Status,
                        UserName = b.User != null ? b.User.FirstName + " " + b.User.LastName : "N/A",
                        UserEmail = b.User != null ? b.User.Email : "N/A",
                        RoomName = b.Room != null ? b.Room.Name : "N/A",
                        b.NumberOfPeople,
                        b.SpecialRequests,
                        b.IsApproved,
                        b.ConfirmedAt,
                        Invoices = b.Invoices.Select(i => new { i.Code, i.Amount, i.Status })
                    })
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (booking == null)
                    return Json(new { success = false, message = "Không tìm thấy booking" });

                return Json(new { success = true, data = booking });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông tin booking #{BookingId}", id);
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        // ===== DASHBOARD =====
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var today = DateTime.Today;
                var recentBookings = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .OrderByDescending(b => b.BookingDate)
                    .Take(10)
                    .ToListAsync();

                var upcomingBookings = await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Room)
                    .Where(b => b.StartTime >= today && b.Status == "Confirmed")
                    .OrderBy(b => b.StartTime)
                    .Take(5)
                    .ToListAsync();

                ViewBag.RecentBookings = recentBookings;
                ViewBag.UpcomingBookings = upcomingBookings;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải dashboard");
                TempData["Error"] = "Có lỗi xảy ra khi tải dashboard";
                return View();
            }
        }

        // ===== UTILITY METHODS =====
        private async Task<bool> BookingExists(int id)
        {
            return await _context.Bookings.AnyAsync(e => e.Id == id);
        }

        private string GetBookingChanges(Booking oldBooking, Booking newBooking)
        {
            var changes = new List<string>();

            if (oldBooking.StartTime != newBooking.StartTime)
                changes.Add($"Thời gian bắt đầu: {oldBooking.StartTime:dd/MM/yyyy HH:mm} → {newBooking.StartTime:dd/MM/yyyy HH:mm}");

            if (oldBooking.EndTime != newBooking.EndTime)
                changes.Add($"Thời gian kết thúc: {oldBooking.EndTime:HH:mm} → {newBooking.EndTime:HH:mm}");

            if (oldBooking.RoomId != newBooking.RoomId)
                changes.Add($"Phòng: {oldBooking.RoomId} → {newBooking.RoomId}");

            if (oldBooking.TotalPrice != newBooking.TotalPrice)
                changes.Add($"Tổng tiền: {oldBooking.TotalPrice:N0} → {newBooking.TotalPrice:N0}");

            if (oldBooking.Status != newBooking.Status)
                changes.Add($"Trạng thái: {oldBooking.Status} → {newBooking.Status}");

            if (oldBooking.NumberOfPeople != newBooking.NumberOfPeople)
                changes.Add($"Số người: {oldBooking.NumberOfPeople} → {newBooking.NumberOfPeople}");

            return string.Join("; ", changes);
        }

        private async Task SaveBookingActivityAsync(int bookingId, string action, string description)
        {
            // Trong thực tế, bạn có thể tạo bảng BookingActivity để lưu lịch sử
            _logger.LogInformation("Booking #{BookingId} - {Action}: {Description}", bookingId, action, description);
            await Task.CompletedTask;
        }

        private async Task<List<string>> GetBookingActivitiesAsync(int bookingId)
        {
            // Trong thực tế, bạn sẽ query từ bảng BookingActivity
            var activities = new List<string>
            {
                $"{DateTime.Now:dd/MM/yyyy HH:mm} - Booking được tạo",
                $"{DateTime.Now.AddMinutes(-30):dd/MM/yyyy HH:mm} - Đã gửi email xác nhận"
            };

            return await Task.FromResult(activities);
        }
    }
}
