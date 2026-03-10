using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using System.Text.Json;
using System.Linq; // ✅ cần cho OrderBy
using WebApplication4.Models;
using WebApplication4.Models.Emails;
using WebApplication4.Models.ViewModels;
using WebApplication4.Services;

namespace WebApplication4.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IBookingEmailSender _email;
        private readonly ILogger<BookingsController> _logger;
        private readonly UserManager<User> _userManager;

        // Status constants (đỡ sai chính tả)
        private const string STATUS_PENDING_PAYMENT = "PendingPayment";
        private const string STATUS_BOOKED = "Booked";
        private const string STATUS_CANCELLED = "Cancelled";

        public BookingsController(
            AppDbContext db,
            IBookingEmailSender email,
            ILogger<BookingsController> logger,
            UserManager<User> userManager)
        {
            _db = db;
            _email = email;
            _logger = logger;
            _userManager = userManager;
        }

        private string GetUserId()
            => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        // Helper: lấy email của user hiện tại
        private async Task<string?> GetCurrentUserEmailAsync()
        {
            var claimEmail = User.FindFirstValue(ClaimTypes.Email);
            if (!string.IsNullOrWhiteSpace(claimEmail)) return claimEmail;

            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(uid)) return null;

            var u = await _userManager.FindByIdAsync(uid);
            return u?.Email;
        }

        // Helper: parse OptionsJson an toàn
        private static Dictionary<string, int> SafeParseOptionsJson(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new Dictionary<string, int>();

            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, int>>(json)
                       ?? new Dictionary<string, int>();
            }
            catch
            {
                return new Dictionary<string, int>();
            }
        }

        // ================== DANH SÁCH ĐƠN CỦA TÔI ==================
        [HttpGet]
        public async Task<IActionResult> My()
        {
            var uid = GetUserId();
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();

            // Auto-cancel nếu quá hạn 10 phút mà chưa thanh toán
            var now = DateTime.Now;
            var expired = await _db.Bookings
                .Where(x => x.UserId == uid
                         && x.Status == STATUS_PENDING_PAYMENT
                         && x.PaymentDue != null
                         && x.PaymentDue < now)
                .ToListAsync();

            if (expired.Count > 0)
            {
                expired.ForEach(b => b.Status = STATUS_CANCELLED);
                await _db.SaveChangesAsync();
                TempData["Error"] = "Một số đơn đã quá hạn thanh toán và bị hủy.";
            }

            var list = await _db.Bookings
                .AsNoTracking()
                .Include(x => x.Room)
                .Where(x => x.UserId == uid)
                .OrderByDescending(x => x.BookingDate)
                .ToListAsync();

            return View(list);
        }

        // ================== TRANG THANH TOÁN ==================
        [HttpGet]
        public async Task<IActionResult> Pay(int id)
        {
            var uid = GetUserId();
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();

            var b = await _db.Bookings
                .Include(x => x.Room)
                .SingleOrDefaultAsync(x => x.Id == id && x.UserId == uid);

            if (b == null) return NotFound();

            if (b.Status == STATUS_CANCELLED)
            {
                TempData["Error"] = "Đơn đã hủy.";
                return RedirectToAction(nameof(My));
            }

            if (b.Status == STATUS_BOOKED)
            {
                TempData["Ok"] = "Đơn đã thanh toán.";
                return RedirectToAction(nameof(My));
            }

            // đảm bảo có hạn thanh toán
            if (b.PaymentDue == null)
            {
                b.PaymentDue = b.BookingDate.AddMinutes(10);
                await _db.SaveChangesAsync();
            }

            // nếu quá hạn thì hủy luôn
            if (b.PaymentDue < DateTime.Now)
            {
                b.Status = STATUS_CANCELLED;
                await _db.SaveChangesAsync();
                TempData["Error"] = "Quá hạn 10 phút. Đơn đã bị hủy.";
                return RedirectToAction(nameof(My));
            }

            return View(b);
        }

        // ================== XÁC NHẬN ĐÃ CHUYỂN KHOẢN ==================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPaid(int id)
        {
            var uid = GetUserId();
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();

            var b = await _db.Bookings
                .Include(x => x.Room)
                .SingleOrDefaultAsync(x => x.Id == id && x.UserId == uid);

            if (b == null) return NotFound();

            if (b.Status == STATUS_PENDING_PAYMENT && (b.PaymentDue == null || b.PaymentDue >= DateTime.Now))
            {
                b.Status = STATUS_BOOKED;

                // Tạo invoice đơn giản trong DB
                var inv = new Invoice
                {
                    Code = $"INV-{DateTime.Now:yyyyMMdd}-{b.Id}",
                    BookingId = b.Id,
                    Amount = b.TotalPrice,
                    IssueDate = DateTime.Today,
                    Note = $"Thanh toán đơn hàng #{b.Id}"
                };

                _db.Invoices.Add(inv);
                await _db.SaveChangesAsync();

                var toEmail = await GetCurrentUserEmailAsync();

                try
                {
                    if (string.IsNullOrWhiteSpace(toEmail))
                        throw new InvalidOperationException("Không tìm thấy email người nhận (account).");

                    var manageUrl = Url.Action(nameof(My), "Bookings", new { id = b.Id }, Request.Scheme) ?? "#";
                    var user = await _userManager.FindByIdAsync(uid);

                    // ===== build invoice items (phòng + tiện ích) =====
                    var hours = Math.Max(0, (b.EndTime - b.StartTime).TotalHours);
                    var hoursDec = (decimal)hours;

                    var roomPricePerHour = b.Room?.PricePerHour ?? 0m;
                    var baseRoomTotal = hoursDec * roomPricePerHour;

                    // parse options json
                    var optDict = new Dictionary<string, int>();
                    if (!string.IsNullOrWhiteSpace(b.OptionsJson))
                    {
                        optDict = JsonSerializer.Deserialize<Dictionary<string, int>>(b.OptionsJson!)
                                  ?? new Dictionary<string, int>();
                    }

                    var items = new List<InvoiceEmailItem>();
                    int stt = 1;

                    // Dòng đặt phòng
                    items.Add(new InvoiceEmailItem
                    {
                        Stt = stt++,
                        SoLuong = 1,
                        MoTa = $"Đặt phòng: {b.Room?.Name}\n{b.StartTime:dd/MM/yyyy HH:mm} – {b.EndTime:HH:mm}",
                        DonGia = baseRoomTotal,
                        ThanhTien = baseRoomTotal
                    });

                    // Dòng tiện ích (tính theo giờ)
                    // DonGia = (giá/giờ × số giờ), ThanhTien = DonGia × số lượng
                    foreach (var kv in optDict.OrderBy(x => x.Key))
                    {
                        var code = kv.Key;
                        var qty = Math.Max(0, kv.Value);
                        if (qty <= 0) continue;

                        if (RoomsController.OptionPrices.TryGetValue(code, out var meta))
                        {
                            var unit = meta.pricePerHour * hoursDec;   // giá cho 1 “cái” trong toàn bộ thời lượng
                            var amount = unit * qty;

                            items.Add(new InvoiceEmailItem
                            {
                                Stt = stt++,
                                SoLuong = qty,
                                MoTa = $"Tiện ích: {meta.label}\n({meta.pricePerHour:n0} đ/giờ × {hours:0.##} giờ)",
                                DonGia = unit,
                                ThanhTien = amount
                            });
                        }
                        else
                        {
                            // fallback nếu không có meta
                            items.Add(new InvoiceEmailItem
                            {
                                Stt = stt++,
                                SoLuong = qty,
                                MoTa = $"Tiện ích: {code}\n(Theo giờ × {hours:0.##} giờ)",
                                DonGia = 0m,
                                ThanhTien = 0m
                            });
                        }
                    }

                    var invoiceModel = new InvoiceEmailModel
                    {
                        RoomName = b.Room?.Name ?? string.Empty,
                        Building = b.Room?.Location ?? string.Empty,
                        StartTime = b.StartTime,
                        EndTime = b.EndTime,
                        CustomerName = (user?.FirstName + " " + user?.LastName).Trim(),
                        CustomerEmail = toEmail,

                        BookingCode = $"BK-{b.Id}",
                        InvoiceCode = inv.Code,          // ✅ INV-...
                        IssueDate = inv.IssueDate,       // ✅ ngày lập
                        StatusText = "Đã thanh toán",

                        Subtotal = b.Subtotal,
                        Discount = b.DiscountAmount,
                        Total = b.TotalPrice,
                        ManageUrl = manageUrl,

                        Items = items                    // ✅ gán Items vào email model
                    };

                    await _email.SendInvoiceAsync(invoiceModel, toEmail);
                    TempData["Ok"] = "Thanh toán đã xác nhận. Hóa đơn đã được gửi qua email.";
                }
                catch (Exception ex)
                {
                    // ✅ FIX: không lộ message nội bộ cho user (Information Disclosure)
                    _logger.LogError(ex, "Send invoice failed for booking {Id}", b.Id);
                    TempData["Error"] = "Gửi email thất bại. Vui lòng thử lại sau hoặc liên hệ quản trị.";
                }
            }
            else
            {
                TempData["Error"] = "Không thể xác nhận (đơn đã hủy hoặc quá hạn).";
            }

            return RedirectToAction(nameof(My));
        }

        // ================== HỦY ĐƠN ==================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var uid = GetUserId();
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();

            var b = await _db.Bookings
                .Include(x => x.Room)
                .SingleOrDefaultAsync(x => x.Id == id && x.UserId == uid);

            if (b == null) return NotFound();

            if (b.Status == STATUS_CANCELLED)
            {
                TempData["Error"] = "Đơn này đã hủy trước đó.";
                return RedirectToAction(nameof(My));
            }

            if (DateTime.Now >= b.StartTime)
            {
                TempData["Error"] = "Không thể hủy vì đã đến/qua thời gian bắt đầu.";
                return RedirectToAction(nameof(My));
            }

            b.Status = STATUS_CANCELLED;
            await _db.SaveChangesAsync();

            TempData["Ok"] = $"Đã hủy đặt phòng {b.Room?.Name}.";
            return RedirectToAction(nameof(My));
        }

        // ================== XÓA ĐƠN ==================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var uid = GetUserId();
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();

            var b = await _db.Bookings
                .SingleOrDefaultAsync(x => x.Id == id && x.UserId == uid);

            if (b == null) return NotFound();

            var canDelete = b.Status == STATUS_CANCELLED || b.EndTime <= DateTime.Now;
            if (!canDelete)
            {
                TempData["Error"] = "Chỉ có thể xóa đơn đã hủy hoặc đã kết thúc.";
                return RedirectToAction(nameof(My));
            }

            _db.Bookings.Remove(b);
            await _db.SaveChangesAsync();

            TempData["Ok"] = "Đã xóa đơn đặt phòng.";
            return RedirectToAction(nameof(My));
        }

        // ================== EDIT (GET) ==================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var uid = GetUserId();
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();

            var b = await _db.Bookings
                .Include(x => x.Room)
                .SingleOrDefaultAsync(x => x.Id == id && x.UserId == uid);

            if (b == null) return NotFound();

            // ✅ Chỉ cho chỉnh sửa khi CHƯA thanh toán
            if (b.Status != "PendingPayment")
            {
                TempData["Error"] = "Không thể chỉnh sửa vì đơn đã thanh toán hoặc đã bị hủy.";
                return RedirectToAction(nameof(My));
            }

            if (DateTime.Now >= b.StartTime)
            {
                TempData["Error"] = "Không thể chỉnh sửa vì đã đến/qua giờ bắt đầu.";
                return RedirectToAction(nameof(My));
            }

            var vm = new BookingEditVM
            {
                Id = b.Id,
                RoomId = b.RoomId,
                RoomName = b.Room?.Name ?? "",
                RoomLocation = b.Room?.Location,
                Capacity = b.Room?.Capacity ?? 0,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                NumberOfPeople = b.NumberOfPeople,
                PricePerHour = b.Room?.PricePerHour ?? 0m,
                CurrentTotal = b.TotalPrice,
                SpecialRequests = b.SpecialRequests
            };

            // ✅ Prefill tiện ích đã lưu
            var optionsQty = SafeParseOptionsJson(b.OptionsJson);

            var chosenLabels = new List<string>();
            foreach (var kv in optionsQty)
            {
                if (kv.Value <= 0) continue;

                if (RoomsController.OptionPrices.TryGetValue(kv.Key, out var meta))
                    chosenLabels.Add($"{meta.label} x{kv.Value}");
                else
                    chosenLabels.Add($"{kv.Key} x{kv.Value}");
            }

            ViewBag.Options = RoomsController.OptionPrices;
            ViewBag.OptionsQty = optionsQty;
            ViewBag.ChosenLabels = chosenLabels;

            return View(vm);
        }

        // ================== EDIT (POST) ==================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(BookingEditVM vm, Dictionary<string, int>? optionsQty)
        {
            var uid = GetUserId();
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();

            var b = await _db.Bookings
                .Include(x => x.Room)
                .SingleOrDefaultAsync(x => x.Id == vm.Id && x.UserId == uid);

            if (b == null) return NotFound();

            if (b.Status != "PendingPayment")
            {
                TempData["Error"] = "Không thể chỉnh sửa vì đơn đã thanh toán hoặc đã bị hủy.";
                return RedirectToAction(nameof(My));
            }

            if (DateTime.Now >= b.StartTime)
            {
                TempData["Error"] = "Không thể chỉnh sửa vì đã đến/qua giờ bắt đầu.";
                return RedirectToAction(nameof(My));
            }

            // ===== Validate cơ bản =====
            var capacity = b.Room?.Capacity ?? 0;
            if (vm.NumberOfPeople <= 0)
                ModelState.AddModelError(nameof(vm.NumberOfPeople), "Số người phải >= 1.");

            if (capacity > 0 && vm.NumberOfPeople > capacity)
                ModelState.AddModelError(nameof(vm.NumberOfPeople), $"Vượt sức chứa (tối đa {capacity}).");

            if (!ModelState.IsValid)
            {
                ViewBag.Options = RoomsController.OptionPrices;
                ViewBag.OptionsQty = optionsQty ?? new Dictionary<string, int>();
                ViewBag.ChosenLabels = new List<string>();
                return View(vm);
            }

            // ✅ Ghi chú khách hàng & số người
            b.SpecialRequests = vm.SpecialRequests;
            b.NumberOfPeople = vm.NumberOfPeople;

            // ✅ Làm sạch optionsQty + tính optionsPerHour
            var cleanOptions = new Dictionary<string, int>();
            decimal optionsPerHour = 0m;

            if (optionsQty != null)
            {
                foreach (var kv in optionsQty)
                {
                    var code = (kv.Key ?? "").Trim();
                    var qty = Math.Max(0, kv.Value);
                    if (qty == 0) continue;

                    cleanOptions[code] = qty;

                    if (RoomsController.OptionPrices.TryGetValue(code, out var meta))
                        optionsPerHour += qty * meta.pricePerHour;
                }
            }

            b.OptionsJson = cleanOptions.Count == 0 ? null : JsonSerializer.Serialize(cleanOptions);

            var hours = Math.Max(0, (b.EndTime - b.StartTime).TotalHours);
            var roomPrice = b.Room?.PricePerHour ?? 0m;

            b.Subtotal = (decimal)hours * (roomPrice + optionsPerHour);

            var discount = b.DiscountAmount;
            b.TotalPrice = Math.Max(0m, b.Subtotal - discount);

            await _db.SaveChangesAsync();

            TempData["Ok"] = "Đã cập nhật đơn. Tiện ích lưu riêng, ghi chú là ghi chú của khách.";
            return RedirectToAction(nameof(My));
        }
    }
}
