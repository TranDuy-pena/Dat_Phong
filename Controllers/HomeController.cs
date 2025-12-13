using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;
using WebApplication4.Models.ViewModels;

namespace WebApplication4.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        public HomeController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // ViewModel mặc định cho form tìm nhanh
            var vm = new HomeSearchVM
            {
                Date = DateTime.Today,
                // [THAY ĐỔI] Gán StartTime và EndTime là null để trống theo mặc định
                StartTime = null,
                EndTime = null,
                MinCapacity = 4
            };

            // Gợi ý một số phòng nổi bật (trả về qua ViewBag để không đổi @model của view)
            ViewBag.FeaturedRooms = await _db.Rooms.AsNoTracking()
                .OrderBy(r => r.PricePerHour)
                .Take(6)
                .ToListAsync();
            try
            {
                ViewBag.AllFeatures = await _db.RoomFeatures.AsNoTracking()
                                            .OrderBy(f => f.Name)
                                            .Select(f => f.Name) // Chỉ cần lấy tên
                                            .ToListAsync() ?? new List<string?>();
            }
            catch (Exception)
            {
                // Xử lý nếu _db.RoomFeatures không tồn tại hoặc có lỗi
                ViewBag.AllFeatures = new List<string?>();
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult QuickSearch(HomeSearchVM vm)
        {
            // [THAY ĐỔI] Loại bỏ lỗi "required" (bắt buộc) khỏi ModelState
            // để chúng có thể là null mà không làm `ModelState.IsValid` bị false.
            ModelState.Remove(nameof(vm.StartTime));
            ModelState.Remove(nameof(vm.EndTime));

            // [THAY ĐỔI] Chỉ kiểm tra logic thời gian NẾU cả hai đều có giá trị
            bool timeLogicError = false;
            if (vm.StartTime.HasValue && vm.EndTime.HasValue && (vm.StartTime.Value >= vm.EndTime.Value))
            {
                timeLogicError = true;
                ModelState.AddModelError(nameof(vm.EndTime), "Giờ kết thúc phải sau giờ bắt đầu");
            }

            // [THAY ĐỔI] Sử dụng biến timeLogicError trong điều kiện if
            if (!ModelState.IsValid || timeLogicError)
            {
                // Trả lại Index với VM hiện tại (nếu bạn muốn vẫn hiển thị FeaturedRooms khi lỗi,
                // có thể nạp lại từ DbContext và gán ViewBag.FeaturedRooms trước khi return View)
                return View("Index", vm);
            }

            // Chuyển sang Rooms/Index với query string để Rooms lọc dữ liệu
            // Nếu StartTime/EndTime là null, .ToString() sẽ trả về null và không được thêm vào query string
            return RedirectToAction("Index", "Rooms", new
            {
                date = vm.Date?.ToString("yyyy-MM-dd"),
                start = vm.StartTime?.ToString(), // Sẽ là null nếu vm.StartTime là null
                end = vm.EndTime?.ToString(),     // Sẽ là null nếu vm.EndTime là null
                minCapacity = vm.MinCapacity,
                equipments = vm.EquipmentsCsv
            });
        }

        // ========== Optional: AboutUs & Contact như đã yêu cầu ==========
        [HttpGet]
        public IActionResult AboutUs() => View();

        [HttpGet]
        public IActionResult Contact() => View(new ContactMessage());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(ContactMessage model)
        {
            if (!ModelState.IsValid) return View(model);

            // Nếu người dùng đang đăng nhập, lưu kèm UserId
            var userId = User?.Identity?.IsAuthenticated == true
                ? User.Claims.FirstOrDefault(c => c.Type.Contains("nameidentifier"))?.Value
                : null;
            model.UserId = userId;

            _db.ContactMessages.Add(model);
            await _db.SaveChangesAsync();
            TempData["Ok"] = "Cảm ơn bạn! Chúng tôi đã nhận được liên hệ.";
            return RedirectToAction(nameof(Contact));
        }
        // ===============================================================
    }
}