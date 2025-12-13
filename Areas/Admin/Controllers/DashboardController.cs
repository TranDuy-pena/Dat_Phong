using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;
using WebApplication4.Models.ViewModels;
using System.Globalization;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _db;
        public DashboardController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Index(string period = "day")
        {
            // counters
            var counters = new
            {
                Rooms = await _db.Rooms.CountAsync(),
                Users = await _db.Users.CountAsync(),
                Orders = await _db.Bookings.CountAsync(),
                Pending = await _db.Bookings.CountAsync(x => x.Status == "PendingPayment" || x.Status == "Processing")
            };
            ViewBag.Counters = counters;

            // revenue series (Booked/Completed)
            IQueryable<Booking> q = _db.Bookings.Where(b => b.Status == "Booked" || b.Status == "Completed");

            List<RevenuePoint> data;
            var vi = new CultureInfo("vi-VN");

            if (period.Equals("month", StringComparison.OrdinalIgnoreCase))
            {
                var y = DateTime.Today.Year;
                data = await q.Where(b => b.StartTime.Year == y)
                    .GroupBy(b => b.StartTime.Month)
                    .Select(g => new RevenuePoint { Label = g.Key.ToString("00"), Sum = g.Sum(x => x.TotalPrice) })
                    .ToListAsync();
                ViewBag.Label = $"Doanh thu theo tháng ({y})";
            }
            else if (period.Equals("year", StringComparison.OrdinalIgnoreCase))
            {
                data = await q.GroupBy(b => b.StartTime.Year)
                    .Select(g => new RevenuePoint { Label = g.Key.ToString(), Sum = g.Sum(x => x.TotalPrice) })
                    .OrderBy(x => x.Label).ToListAsync();
                ViewBag.Label = "Doanh thu theo năm";
            }
            else
            {
                var start = DateTime.Today.AddDays(-6);
                var points = await q.Where(b => b.StartTime.Date >= start)
                    .GroupBy(b => b.StartTime.Date)
                    .Select(g => new { Day = g.Key, Sum = g.Sum(x => x.TotalPrice) })
                    .ToListAsync();

                data = Enumerable.Range(0, 7).Select(i => {
                    var d = start.AddDays(i).Date;
                    var found = points.FirstOrDefault(x => x.Day == d);
                    return new RevenuePoint { Label = d.ToString("dd/MM", vi), Sum = found?.Sum ?? 0 };
                }).ToList();
                ViewBag.Label = "Doanh thu 7 ngày";
            }

            ViewBag.Series = data;
            var recent = await _db.Bookings.Include(b => b.Room).Include(b => b.User)
                            .OrderByDescending(b => b.BookingDate).Take(10).ToListAsync();
            return View(recent);
        }
    }
}
