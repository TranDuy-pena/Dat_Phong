using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ContactsController : Controller
    {
        private readonly AppDbContext _db;
        public ContactsController(AppDbContext db) => _db = db;

        public async Task<IActionResult> Index() =>
            View(await _db.ContactMessages.OrderByDescending(x => x.CreatedAt).ToListAsync());

        public async Task<IActionResult> Details(int id)
        {
            var m = await _db.ContactMessages.Include(x => x.User).SingleOrDefaultAsync(x => x.Id == id);
            if (m == null) return NotFound();
            return View(m);
        }

        // GET: Mark as read
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var m = await _db.ContactMessages.FindAsync(id);
            if (m == null) return NotFound();

            m.IsRead = true;
            await _db.SaveChangesAsync();

            TempData["Ok"] = "Đã đánh dấu liên hệ là đã đọc";
            return RedirectToAction(nameof(Index));
        }

        // POST: Mark as read (alternative)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsReadPost(int id)
        {
            var m = await _db.ContactMessages.FindAsync(id);
            if (m == null) return NotFound();

            m.IsRead = true;
            await _db.SaveChangesAsync();

            TempData["Ok"] = "Đã đánh dấu liên hệ là đã đọc";
            return RedirectToAction(nameof(Index));
        }

        // GET: Delete confirmation
        public async Task<IActionResult> Delete(int id)
        {
            var m = await _db.ContactMessages.Include(x => x.User).SingleOrDefaultAsync(x => x.Id == id);
            if (m == null) return NotFound();
            return View(m);
        }

        // POST: Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var m = await _db.ContactMessages.FindAsync(id);
            if (m == null) return NotFound();

            _db.ContactMessages.Remove(m);
            await _db.SaveChangesAsync();

            TempData["Ok"] = "Đã xóa liên hệ thành công";
            return RedirectToAction(nameof(Index));
        }

        // GET: Mark all as read
        public async Task<IActionResult> MarkAllAsRead()
        {
            var unreadMessages = await _db.ContactMessages.Where(x => !x.IsRead).ToListAsync();
            foreach (var message in unreadMessages)
            {
                message.IsRead = true;
            }
            await _db.SaveChangesAsync();

            TempData["Ok"] = $"Đã đánh dấu {unreadMessages.Count} liên hệ là đã đọc";
            return RedirectToAction(nameof(Index));
        }

        // GET: Toggle read status
        public async Task<IActionResult> ToggleRead(int id)
        {
            var m = await _db.ContactMessages.FindAsync(id);
            if (m == null) return NotFound();

            m.IsRead = !m.IsRead;
            await _db.SaveChangesAsync();

            TempData["Ok"] = m.IsRead ? "Đã đánh dấu đã đọc" : "Đã đánh dấu chưa đọc";
            return RedirectToAction(nameof(Index));
        }
    }
}