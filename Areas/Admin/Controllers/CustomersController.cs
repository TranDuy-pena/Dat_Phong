using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;
using WebApplication4.Models.ViewModels;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CustomersController : Controller
    {
        private readonly AppDbContext _db;
        public CustomersController(AppDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var items = await _db.Users
                .Select(u => new CustomerBrief
                {
                    Id = u.Id,
                    Email = u.Email!,
                    Name = (u.FirstName + " " + u.LastName).Trim(),
                    Orders = u.Bookings!.Count(),
                    Spent = u.Bookings!.Where(b => b.Status == "Booked" || b.Status == "Completed").Sum(b => b.TotalPrice)
                }).OrderByDescending(x => x.Spent).ToListAsync();
            return View(items);
        }

        public async Task<IActionResult> Details(string id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            var orders = await _db.Bookings.Include(b => b.Room)
                .Where(b => b.UserId == id).OrderByDescending(b => b.BookingDate).ToListAsync();

            var spent = orders.Where(b => b.Status == "Booked" || b.Status == "Completed").Sum(b => b.TotalPrice);
            ViewBag.Summary = new { Orders = orders.Count, Spent = spent };
            return View((user, orders));
        }
    }
}
