using Microsoft.AspNetCore.Authorization; // ✅ FIX: chặn bypass admin
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication4.Services;
using WebApplication4.ViewModels;
using System.Threading.Tasks;
using System.Linq;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // ✅ FIX: chỉ Admin mới vào được /Admin/Rooms
    public class RoomsController : Controller
    {
        private readonly IRoomService _roomService;

        public RoomsController(IRoomService roomService)
        {
            _roomService = roomService;
        }

        // ==================== INDEX ====================
        public async Task<IActionResult> Index()
        {
            var rooms = await _roomService.GetAllRoomsAsync();
            return View(rooms);
        }

        // ==================== DETAILS ====================
        public async Task<IActionResult> Details(int id)
        {
            var room = await _roomService.GetRoomWithEquipmentAsync(id);
            if (room == null) return NotFound();
            return View(room);
        }

        // ==================== CREATE ====================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new AddRoomWithEquipmentVM();
            model.EquipmentList.Add(new EquipmentVM());
            await LoadDropdownData();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AddRoomWithEquipmentVM model)
        {
            if (ModelState.IsValid)
            {
                var result = await _roomService.AddRoomWithEquipmentAsync(model);
                if (result)
                {
                    TempData["SuccessMessage"] = "Thêm phòng thành công!";
                    return RedirectToAction("Index");
                }
                ModelState.AddModelError("", "Thêm phòng thất bại!");
            }
            await LoadDropdownData();
            return View(model);
        }

        // ==================== EDIT ====================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var room = await _roomService.GetRoomWithEquipmentAsync(id);
            if (room == null) return NotFound();

            var model = new AddRoomWithEquipmentVM
            {
                Name = room.Name,
                Description = room.Description,
                Capacity = room.Capacity,
                PricePerHour = room.PricePerHour,
                Location = room.Location,
                ImageUrl = room.ImageUrl,
                IsAvailable = room.IsAvailable,
                EquipmentList = room.Equipment.Select(e => new EquipmentVM
                {
                    Name = e.Name,
                    Description = e.Description,
                    SerialNumber = e.SerialNumber,
                    PurchaseDate = e.PurchaseDate,
                    IsOperational = e.IsOperational,
                    Status = e.Status
                }).ToList(),
                SelectedFeatureIds = room.RoomFeatures.Select(rf => rf.FeatureId).ToList()
            };

            await LoadDropdownData();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AddRoomWithEquipmentVM model)
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdownData();
                return View(model);
            }

            var result = await _roomService.UpdateRoomWithEquipmentAsync(id, model);
            if (result)
            {
                TempData["SuccessMessage"] = "Cập nhật phòng thành công!";
                return RedirectToAction("Index");
            }

            TempData["ErrorMessage"] = "Cập nhật thất bại!";
            await LoadDropdownData();
            return View(model);
        }

        // ==================== DELETE ====================
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var room = await _roomService.GetRoomWithEquipmentAsync(id);
            if (room == null) return NotFound();
            return View(room);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await _roomService.DeleteRoomAsync(id);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result ? "Xóa phòng thành công!" : "Xóa thất bại!";
            return RedirectToAction("Index");
        }

        // ==================== PRIVATE ====================
        private async Task LoadDropdownData()
        {
            var features = await _roomService.GetAllFeaturesAsync();
            ViewBag.Features = new SelectList(features, "Id", "Name");
        }
    }
}
