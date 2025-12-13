using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class FinanceController : Controller
    {
        private readonly AppDbContext _db;
        public FinanceController(AppDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var revenue = await _db.Bookings
                .Where(b => b.Status == "Booked" || b.Status == "Completed")
                .SumAsync(b => (decimal?)b.TotalPrice) ?? 0;

            var cost = await _db.Expenses.SumAsync(e => (decimal?)e.Amount) ?? 0;
            ViewBag.Summary = new { Revenue = revenue, Cost = cost, Profit = revenue - cost };

            ViewBag.RecentInvoices = await _db.Invoices.OrderByDescending(i => i.IssueDate).Take(10).ToListAsync();
            ViewBag.RecentExpenses = await _db.Expenses.OrderByDescending(i => i.Date).Take(10).ToListAsync();
            return View();
        }

        // Expenses
        public async Task<IActionResult> Expenses() =>
            View(await _db.Expenses.OrderByDescending(x => x.Date).ToListAsync());

        [HttpGet] public IActionResult NewExpense() => View(new Expense());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> NewExpense(Expense m)
        {
            if (!ModelState.IsValid) return View(m);
            _db.Expenses.Add(m); await _db.SaveChangesAsync(); return RedirectToAction(nameof(Expenses));
        }

        // Invoices
        public async Task<IActionResult> Invoices() =>
            View(await _db.Invoices.OrderByDescending(x => x.IssueDate).ToListAsync());

        [HttpGet] public IActionResult NewInvoice() => View(new Invoice { Code = "INV-" + DateTime.Now.Ticks });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> NewInvoice(Invoice m)
        {
            if (!ModelState.IsValid) return View(m);
            _db.Invoices.Add(m); await _db.SaveChangesAsync(); return RedirectToAction(nameof(Invoices));
        }
    }
}
