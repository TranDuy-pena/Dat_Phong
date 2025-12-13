using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebApplication4.Models;

namespace WebApplication4.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class StaffController : Controller
    {
        private readonly UserManager<User> _userMgr;
        private readonly RoleManager<IdentityRole> _roleMgr;
        public StaffController(UserManager<User> u, RoleManager<IdentityRole> r) { _userMgr = u; _roleMgr = r; }

        public IActionResult Index()
        {
            ViewBag.Roles = _roleMgr.Roles.Select(r => r.Name).ToArray();
            return View(_userMgr.Users.ToList());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(string email, string password, string role)
        {
            if (!await _roleMgr.RoleExistsAsync(role)) await _roleMgr.CreateAsync(new IdentityRole(role));
            var exists = await _userMgr.FindByEmailAsync(email);
            if (exists == null)
            {
                var u = new User { Email = email, UserName = email, FirstName = "Staff", LastName = "User", EmailConfirmed = true };
                var res = await _userMgr.CreateAsync(u, password);
                if (res.Succeeded) await _userMgr.AddToRoleAsync(u, role);
            }
            else
            {
                await _userMgr.AddToRoleAsync(exists, role);
            }
            TempData["Ok"] = "Đã thêm/Phân quyền.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetRole(string userId, string role)
        {
            var u = await _userMgr.FindByIdAsync(userId); if (u == null) return NotFound();
            var roles = await _userMgr.GetRolesAsync(u);
            await _userMgr.RemoveFromRolesAsync(u, roles);
            if (!await _roleMgr.RoleExistsAsync(role)) await _roleMgr.CreateAsync(new IdentityRole(role));
            await _userMgr.AddToRoleAsync(u, role);
            TempData["Ok"] = "Đã cập nhật quyền.";
            return RedirectToAction(nameof(Index));
        }
    }
}
