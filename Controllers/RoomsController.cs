using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Globalization;
using System.Text.Json;
using WebApplication4.Models;
using WebApplication4.Models.ViewModels;
using WebApplication4.Extensions;

namespace WebApplication4.Controllers
{
    public class RoomsController : Controller
    {
        private readonly AppDbContext _db;

        // Key lưu draft theo từng phòng
        private const string DraftKeyPrefix = "booking_draft_room_";

        // Phụ phí/giờ cho từng tiện ích
        public static readonly Dictionary<string, (string label, decimal pricePerHour)> OptionPrices
            = new()
            {
                { "micro",     ("Micro",         10000m) },
                { "projector", ("Máy chiếu",     30000m) },
                { "laptop",    ("Laptop",        40000m) },
                { "teabreak",  ("Tea break",     50000m) },
                { "staff",     ("Phục vụ riêng", 70000m) },
            };

        public RoomsController(AppDbContext db) { _db = db; }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? date, TimeSpan? start, TimeSpan? end, int? minCapacity, string? equipments)
        {
            // --- ✅ Seed dữ liệu phòng nếu chưa có ---
            if (!await _db.Rooms.AnyAsync())
            {
                var featureWifi = new RoomFeature { Name = "WiFi", IconClass = "fas fa-wifi" };
                var featureProjector = new RoomFeature { Name = "Projector", IconClass = "fas fa-video" };
                var featureMicro = new RoomFeature { Name = "Micro", IconClass = "fas fa-microphone" };
                var featureWhiteboard = new RoomFeature { Name = "Bảng trắng", IconClass = "fas fa-chalkboard" };
                var featureAircon = new RoomFeature { Name = "Điều hòa", IconClass = "fas fa-fan" };

                _db.RoomFeatures.AddRange(featureWifi, featureProjector, featureMicro, featureWhiteboard, featureAircon);
                await _db.SaveChangesAsync();

                var rooms = new List<Room>
                {
                    new Room { Name="Phòng họp nhỏ",  Location="Tầng 1", Capacity=4,  PricePerHour=90000,  ImageUrl="/img/PhongNho.jpg",      Description="Có TV, bảng trắng." },
                    new Room { Name="Phòng hội thảo", Location="Tầng 2", Capacity=8,  PricePerHour=150000, ImageUrl="/img/PhongHoiThao.jpg",  Description="Máy chiếu, bảng trắng, wifi." },
                    new Room { Name="Phòng hội nghị", Location="Tầng 3", Capacity=12, PricePerHour=250000, ImageUrl="/img/PhongHoiNghi.jpg",  Description="Micro, màn chiếu." },
                    new Room { Name="Phòng sáng tạo", Location="Tầng 4", Capacity=8,  PricePerHour=120000, ImageUrl="/img/PhongSangTao.jpg",  Description="Không gian mở, bảng viết." },
                    new Room { Name="Phòng workshop", Location="Tầng 5", Capacity=20, PricePerHour=180000, ImageUrl="/img/PhongWorkshop.jpg", Description="Máy chiếu, micro, loa." },
                    new Room { Name="Phòng đào tạo",  Location="Tầng 6", Capacity=30, PricePerHour=300000, ImageUrl="/img/PhongVip.jpg",      Description="Full tiện nghi, micro, projector." },
                };
                _db.Rooms.AddRange(rooms);
                await _db.SaveChangesAsync();

                var maps = new List<RoomFeatureMap>
                {
                    new RoomFeatureMap { RoomId=rooms[0].Id, FeatureId=featureWifi.Id },
                    new RoomFeatureMap { RoomId=rooms[0].Id, FeatureId=featureWhiteboard.Id },

                    new RoomFeatureMap { RoomId=rooms[1].Id, FeatureId=featureWifi.Id },
                    new RoomFeatureMap { RoomId=rooms[1].Id, FeatureId=featureProjector.Id },
                    new RoomFeatureMap { RoomId=rooms[1].Id, FeatureId=featureWhiteboard.Id },

                    new RoomFeatureMap { RoomId=rooms[2].Id, FeatureId=featureMicro.Id },
                    new RoomFeatureMap { RoomId=rooms[2].Id, FeatureId=featureAircon.Id },

                    new RoomFeatureMap { RoomId=rooms[3].Id, FeatureId=featureWifi.Id },
                    new RoomFeatureMap { RoomId=rooms[3].Id, FeatureId=featureWhiteboard.Id },

                    new RoomFeatureMap { RoomId=rooms[4].Id, FeatureId=featureProjector.Id },
                    new RoomFeatureMap { RoomId=rooms[4].Id, FeatureId=featureMicro.Id },
                    new RoomFeatureMap { RoomId=rooms[4].Id, FeatureId=featureAircon.Id },

                    new RoomFeatureMap { RoomId=rooms[5].Id, FeatureId=featureProjector.Id },
                    new RoomFeatureMap { RoomId=rooms[5].Id, FeatureId=featureMicro.Id },
                    new RoomFeatureMap { RoomId=rooms[5].Id, FeatureId=featureAircon.Id },
                    new RoomFeatureMap { RoomId=rooms[5].Id, FeatureId=featureWifi.Id },
                };
                _db.RoomFeatureMaps.AddRange(maps);
                await _db.SaveChangesAsync();
            }

            IQueryable<Room> qRooms = _db.Rooms
                .AsNoTracking()
                .Include(r => r.RoomFeatures)
                .ThenInclude(f => f.Feature);

            if (minCapacity.HasValue && minCapacity.Value > 0)
                qRooms = qRooms.Where(r => r.Capacity >= minCapacity.Value);

            if (!string.IsNullOrWhiteSpace(equipments))
            {
                var tokens = equipments.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var t in tokens)
                {
                    var keyword = t.ToLower();
                    qRooms = qRooms.Where(r =>
                        r.RoomFeatures != null &&
                        r.RoomFeatures.Any(f =>
                            f.Feature != null &&
                            !string.IsNullOrEmpty(f.Feature.Name) &&
                            f.Feature.Name.ToLower().Contains(keyword)
                        )
                    );
                }
            }

            if (date.HasValue && start.HasValue && end.HasValue && start < end)
            {
                var startDt = date.Value.Date + start.Value;
                var endDt = date.Value.Date + end.Value;

                qRooms = qRooms.Where(r => !_db.Bookings.Any(b =>
                    b.RoomId == r.Id && b.Status != "Cancelled" &&
                    !(b.EndTime <= startDt || b.StartTime >= endDt)));
            }

            var roomsList = await qRooms.OrderBy(r => r.Id).Take(12).ToListAsync();
            ViewBag.Query = new { date, start, end, minCapacity, equipments };
            return View(roomsList);
        }

        [HttpGet]
        public async Task<IActionResult> Index2(DateTime? date, TimeSpan? start, TimeSpan? end, int? minCapacity, string? equipments)
        {
            var q = _db.Rooms.AsNoTracking().AsQueryable();

            if (minCapacity.HasValue && minCapacity.Value > 0)
                q = q.Where(r => r.Capacity >= minCapacity.Value);

            if (!string.IsNullOrWhiteSpace(equipments))
            {
                var tokens = equipments.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var t in tokens)
                    q = q.Where(r => (r.Description ?? "").Contains(t, StringComparison.OrdinalIgnoreCase));
            }

            if (date.HasValue && start.HasValue && end.HasValue && start < end)
            {
                var startDt = date.Value.Date + start.Value;
                var endDt = date.Value.Date + end.Value;

                q = q.Where(r => !_db.Bookings.Any(b =>
                    b.RoomId == r.Id && b.Status != "Cancelled" &&
                    !(b.EndTime <= startDt || b.StartTime >= endDt)));
            }

            var rooms = await q.OrderBy(r => r.PricePerHour).Take(12).ToListAsync();
            ViewBag.Query = new { date, start, end, minCapacity, equipments };
            return View(rooms);
        }

        // ========== HIỂN THỊ CHI TIẾT PHÒNG ==========
        // ✅ startTime/endTime nhận string để parse được cả datetime-local (yyyy-MM-ddTHH:mm) và ISO (Roundtrip)
        [HttpGet]
        public async Task<IActionResult> Details(
            int? id, string? q, DateTime? date = null,
            string? startTime = null,
            string? endTime = null,
            int? people = null,
            string? requests = null,
            string? promoCode = null
        )
        {
            Room? room = null;

            if (id.HasValue)
            {
                room = await _db.Rooms
                    .Include(r => r.RoomFeatures).ThenInclude(m => m.Feature)
                    .AsNoTracking()
                    .SingleOrDefaultAsync(r => r.Id == id.Value);
            }
            else if (!string.IsNullOrEmpty(q))
            {
                room = await _db.Rooms
                    .Include(r => r.RoomFeatures).ThenInclude(m => m.Feature)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Name == q);
            }

            if (room == null) return NotFound("Không tìm thấy phòng.");

            var draft = HttpContext.Session.GetObject<BookingDraft>(DraftKeyPrefix + room.Id);

            // ====== ✅ NEW PARSE start/end: hỗ trợ datetime-local + ISO ======
            DateTime? qsStart = null, qsEnd = null;

            // 1) parse datetime-local: yyyy-MM-ddTHH:mm
            if (!string.IsNullOrWhiteSpace(startTime) &&
                DateTime.TryParseExact(startTime, "yyyy-MM-ddTHH:mm",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var sLocal))
            {
                qsStart = sLocal;
            }
            else if (!string.IsNullOrWhiteSpace(startTime) &&
                     DateTime.TryParse(startTime, null, DateTimeStyles.RoundtripKind, out var sIso))
            {
                qsStart = sIso;
            }

            if (!string.IsNullOrWhiteSpace(endTime) &&
                DateTime.TryParseExact(endTime, "yyyy-MM-ddTHH:mm",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var eLocal))
            {
                qsEnd = eLocal;
            }
            else if (!string.IsNullOrWhiteSpace(endTime) &&
                     DateTime.TryParse(endTime, null, DateTimeStyles.RoundtripKind, out var eIso))
            {
                qsEnd = eIso;
            }
            // ====== END NEW PARSE ======

            var vm = new BookingViewModel
            {
                RoomId = room.Id,
                RoomName = room.Name,

                StartTime = qsStart
                           ?? draft?.StartTime
                           ?? (date ?? DateTime.Today).Date.AddHours(9),

                EndTime = qsEnd
                         ?? draft?.EndTime
                         ?? (date ?? DateTime.Today).Date.AddHours(10),

                NumberOfPeople = people
                                ?? draft?.NumberOfPeople
                                ?? room.Capacity,

                SpecialRequests = requests
                                 ?? draft?.SpecialRequests,

                PromoCode = promoCode
                           ?? draft?.PromoCode,

                MaxPeople = room.Capacity,
                PricePerHour = room.PricePerHour
            };

            ViewBag.Features = room.RoomFeatures.Select(x => x.Feature!.Name).ToList();
            ViewBag.Options = OptionPrices;

            if (draft != null && draft.OptionsQty != null && draft.OptionsQty.Count > 0)
            {
                var qp = new Dictionary<string, string>();
                foreach (var kv in draft.OptionsQty)
                    qp[kv.Key] = kv.Value.ToString();
                ViewBag.QueryParams = qp;
            }
            else
            {
                ViewBag.QueryParams = Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString());
            }

            ViewBag.HasDraft = (draft != null) || qsStart.HasValue || qsEnd.HasValue;

            return View(vm);
        }

        // ========== JSON lịch đặt ==========
        [HttpGet]
        public async Task<IActionResult> Calendar(int roomId, DateTime date)
        {
            var startDay = date.Date;
            var endDay = startDay.AddDays(1);

            var bookings = await _db.Bookings
                .Where(b => b.RoomId == roomId && b.Status != "Cancelled" &&
                            b.StartTime < endDay && b.EndTime > startDay)
                .OrderBy(b => b.StartTime)
                .Select(b => new
                {
                    start = b.StartTime,
                    end = b.EndTime,
                    attendees = b.NumberOfPeople,
                    status = b.Status
                })
                .ToListAsync();

            return Json(bookings);
        }

        // ========== ĐẶT PHÒNG ==========
        // ✅ BỎ [Authorize] để kịp lưu draft trước khi redirect login
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(BookingViewModel vm, Dictionary<string, int>? optionsQty)
        {
            // ✅ Nếu chưa đăng nhập: lưu draft + redirect sang Login
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                var draft = new BookingDraft
                {
                    RoomId = vm.RoomId,
                    StartTime = vm.StartTime,
                    EndTime = vm.EndTime,
                    NumberOfPeople = vm.NumberOfPeople,
                    SpecialRequests = vm.SpecialRequests,
                    PromoCode = vm.PromoCode,
                    OptionsQty = optionsQty ?? new Dictionary<string, int>()
                };

                HttpContext.Session.SetObject(DraftKeyPrefix + vm.RoomId, draft);

                var returnUrl = Url.Action("Details", "Rooms", new
                {
                    id = vm.RoomId,
                    startTime = vm.StartTime.ToString("O"),
                    endTime = vm.EndTime.ToString("O"),
                    people = vm.NumberOfPeople,
                    requests = vm.SpecialRequests
                });

                return RedirectToAction("Login", "Auth", new { returnUrl });
            }

            var room = await _db.Rooms.FindAsync(vm.RoomId);
            if (room == null) return NotFound();

            if (vm.EndTime <= vm.StartTime)
                ModelState.AddModelError(nameof(vm.EndTime), "Giờ kết thúc phải sau giờ bắt đầu.");

            // ✅ Không cho đặt thời gian đã qua
            if (vm.StartTime < DateTime.Now)
                ModelState.AddModelError(nameof(vm.StartTime), "Không thể đặt thời gian đã qua.");

            // ✅ Không cho đặt qua đêm (sang ngày hôm sau)
            if (vm.StartTime.Date != vm.EndTime.Date)
                ModelState.AddModelError(nameof(vm.EndTime), "Không thể đặt phòng qua đêm hoặc sang ngày hôm sau.");

            if (vm.NumberOfPeople > room.Capacity)
                ModelState.AddModelError(nameof(vm.NumberOfPeople), $"Vượt sức chứa (tối đa {room.Capacity}).");

            var blocked = await _db.RoomExceptions.AnyAsync(ex =>
                ex.RoomId == room.Id && ex.IsActive && ex.ExceptionDate.Date == vm.StartTime.Date);
            if (blocked) ModelState.AddModelError("", "Phòng không khả dụng vào ngày đã chọn.");

            var hasConflict = await _db.Bookings.AnyAsync(b =>
                b.RoomId == room.Id && b.Status != "Cancelled" &&
                !(b.EndTime <= vm.StartTime || b.StartTime >= vm.EndTime));
            if (hasConflict) ModelState.AddModelError("", "Khung giờ đã có người đặt.");

            // Số giờ đặt
            var hours = (decimal)(vm.EndTime - vm.StartTime).TotalHours;
            if (hours < 0) hours = 0;

            // ✅ Clean options: chỉ giữ key có qty > 0
            var cleanOptions = new Dictionary<string, int>();
            if (optionsQty != null)
            {
                foreach (var kv in optionsQty)
                {
                    var qty = Math.Max(0, kv.Value);
                    if (qty > 0) cleanOptions[kv.Key] = qty;
                }
            }

            // ✅ Tính phụ phí tiện ích/giờ + list hiển thị cho log
            decimal optionsPerHour = 0m;
            var chosenLabels = new List<string>();

            foreach (var kv in cleanOptions)
            {
                if (OptionPrices.TryGetValue(kv.Key, out var meta))
                {
                    optionsPerHour += kv.Value * meta.pricePerHour;
                    chosenLabels.Add($"{meta.label} x{kv.Value}");
                }
            }

            // Tạm tính
            var subtotal = hours * (room.PricePerHour + optionsPerHour);

            // Giảm giá
            decimal discount = 0m;
            if (!string.IsNullOrWhiteSpace(vm.PromoCode))
            {
                var now = DateTime.Now;
                var promo = await _db.PromoCodes
                    .Where(p => p.Active &&
                                now >= p.StartDate && now <= p.EndDate &&
                                p.Code.ToLower() == vm.PromoCode!.ToLower())
                    .FirstOrDefaultAsync();

                if (promo != null)
                {
                    var byPercent = subtotal * promo.DiscountPercent / 100m;
                    var cap = promo.MaxDiscount ?? byPercent;
                    discount = Math.Min(byPercent, cap);
                }
                else
                {
                    ModelState.AddModelError(nameof(vm.PromoCode), "Mã giảm giá không hợp lệ hoặc hết hạn.");
                }
            }

            var total = Math.Max(0m, subtotal - discount);

            if (!ModelState.IsValid)
            {
                vm.RoomName = room.Name;
                vm.MaxPeople = room.Capacity;
                vm.PricePerHour = room.PricePerHour;

                ViewBag.Features = await _db.RoomFeatureMaps.Where(m => m.RoomId == room.Id)
                    .Select(m => m.Feature!.Name).ToListAsync();
                ViewBag.Options = OptionPrices;

                var qp = new Dictionary<string, string>();
                foreach (var kv in cleanOptions) qp[kv.Key] = kv.Value.ToString();
                ViewBag.QueryParams = qp;

                ViewBag.HasDraft = true;

                return View("Details", vm);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            // ✅ Lưu: SpecialRequests = ghi chú khách | OptionsJson = tiện ích
            var booking = new Booking
            {
                RoomId = room.Id,
                UserId = userId,
                StartTime = vm.StartTime,
                EndTime = vm.EndTime,
                NumberOfPeople = vm.NumberOfPeople,

                SpecialRequests = vm.SpecialRequests, // ✅ ghi chú khách hàng
                OptionsJson = cleanOptions.Count > 0 ? JsonSerializer.Serialize(cleanOptions) : null, // ✅ tiện ích

                PromoCode = vm.PromoCode,
                DiscountAmount = discount,
                Subtotal = subtotal,
                TotalPrice = total,

                Status = "PendingPayment",
                PaymentDue = DateTime.Now.AddMinutes(10),
                BookingDate = DateTime.Now
            };

            _db.Bookings.Add(booking);

            // Log có thể ghi tiện ích để admin dễ xem
            var optsText = chosenLabels.Count > 0 ? string.Join(", ", chosenLabels) : "-";

            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = userId,
                Action = "CreateBooking",
                Description = $"Đặt {room.Name} {vm.StartTime:dd/MM HH:mm}-{vm.EndTime:HH:mm} | opts: {optsText} | note: {(vm.SpecialRequests ?? "-")} | promo: {vm.PromoCode ?? "-"} | subtotal: {subtotal:n0} | discount: {discount:n0} | total: {total:n0}",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "n/a",
                Timestamp = DateTime.Now
            });

            await _db.SaveChangesAsync();

            HttpContext.Session.Remove(DraftKeyPrefix + vm.RoomId);

            TempData["Ok"] = "Đặt phòng thành công! Vui lòng thanh toán trong 10 phút.";
            return RedirectToAction("My", "Bookings");
        }

        // ========== EDIT PHÒNG ==========
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var room = await _db.Rooms.FindAsync(id);
            if (room == null) return NotFound();
            return View(room);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Room model)
        {
            if (!ModelState.IsValid) return View(model);

            var room = await _db.Rooms.FindAsync(model.Id);
            if (room == null) return NotFound();

            room.Name = model.Name;
            room.Description = model.Description;
            room.Location = model.Location;
            room.Capacity = model.Capacity;
            room.PricePerHour = model.PricePerHour;
            room.IsAvailable = model.IsAvailable;
            room.ImageUrl = model.ImageUrl;

            await _db.SaveChangesAsync();
            TempData["Ok"] = "Đã cập nhật phòng.";
            return RedirectToAction("Details", new { id = room.Id });
        }

        // ========== BẢNG GIÁ ==========
        public async Task<IActionResult> Prices()
        {
            var rooms = await _db.Rooms
                .AsNoTracking()
                .OrderBy(r => r.PricePerHour)
                .ToListAsync();

            return View(rooms);
        }

        // ========== BOOKING REDIRECT ==========
        [HttpGet]
        public async Task<IActionResult> Book(int? id)
        {
            if (id == null)
            {
                var room = await _db.Rooms.OrderBy(r => r.PricePerHour).FirstOrDefaultAsync();
                if (room == null) return RedirectToAction("Index");
                return RedirectToAction(nameof(Details), new { id = room.Id });
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // ========== LỊCH TRONG KHOẢNG ==========
        [HttpGet]
        public async Task<IActionResult> CalendarRange(int roomId, DateTime start, DateTime end)
        {
            var data = await _db.Bookings
                .Where(b => b.RoomId == roomId
                            && b.Status != "Cancelled"
                            && b.EndTime > start
                            && b.StartTime < end)
                .Select(b => new
                {
                    start = b.StartTime,
                    end = b.EndTime,
                    attendees = b.NumberOfPeople,
                    status = b.Status
                })
                .ToListAsync();

            return Json(data);
        }
    }
}
