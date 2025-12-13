using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class PromotionsController : Controller
    {
        private readonly AppDbContext _db;
        public PromotionsController(AppDbContext db) => _db = db;

        public async Task<IActionResult> Index() =>
            View(await _db.PromoCodes.OrderByDescending(x => x.Id).ToListAsync());

        [HttpGet] public IActionResult New() => View(new PromoCode());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> New(PromoCode m)
        {
            if (!ModelState.IsValid) return View(m);
            _db.PromoCodes.Add(m); await _db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
        }

        [HttpGet] public async Task<IActionResult> Edit(int id) { var m = await _db.PromoCodes.FindAsync(id); if (m == null) return NotFound(); return View(m); }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PromoCode m)
        {
            if (!ModelState.IsValid) return View(m);
            _db.PromoCodes.Update(m); await _db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
        }
    }
}
