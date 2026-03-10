using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;
using WebApplication4.Models;

namespace WebApplication4.Controllers
{
    public class RegisterVM
    {
        [Required, EmailAddress] public string Email { get; set; } = default!;
        [Required] public string FirstName { get; set; } = default!;
        [Required] public string LastName { get; set; } = default!;
        [Required, DataType(DataType.Password), MinLength(6)] public string Password { get; set; } = default!;
    }

    public class LoginVM
    {
        [Required, EmailAddress] public string Email { get; set; } = default!;
        [Required, DataType(DataType.Password)] public string Password { get; set; } = default!;
        public bool Remember { get; set; }
    }

    public class AuthController : Controller
    {
        private readonly UserManager<User> _userMgr;
        private readonly SignInManager<User> _signInMgr;

        public AuthController(UserManager<User> userMgr, SignInManager<User> signInMgr)
        {
            _userMgr = userMgr;
            _signInMgr = signInMgr;
        }

        // ===== REGISTER =====
        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new RegisterVM());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVM vm, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid) return View(vm);

            var user = new User
            {
                UserName = vm.Email,
                Email = vm.Email,
                FirstName = vm.FirstName,
                LastName = vm.LastName,
                EmailConfirmed = true
            };

            var res = await _userMgr.CreateAsync(user, vm.Password);
            if (!res.Succeeded)
            {
                foreach (var e in res.Errors) ModelState.AddModelError("", e.Description);
                return View(vm);
            }

            // đảm bảo role User tồn tại (seed sẽ tạo, nhưng an toàn thêm check)
            await _userMgr.AddToRoleAsync(user, "User");
            await _signInMgr.SignInAsync(user, isPersistent: false);

            TempData["Ok"] = "Đăng ký và đăng nhập thành công.";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        // ===== LOGIN =====
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginVM());
        }

        [HttpPost, ValidateAntiForgeryToken]
        [EnableRateLimiting("login")] // ✅ Rate limit cho Login POST
        public async Task<IActionResult> Login(LoginVM vm, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid) return View(vm);

            var user = await _userMgr.FindByEmailAsync(vm.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "Tài khoản không tồn tại.");
                return View(vm);
            }

            var result = await _signInMgr.PasswordSignInAsync(
                user, vm.Password, vm.Remember,
                lockoutOnFailure: true
            );

            if (result.Succeeded)
            {
                if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
                ModelState.AddModelError("", "Tài khoản đang bị khoá tạm thời.");
            else if (result.RequiresTwoFactor)
                ModelState.AddModelError("", "Tài khoản yêu cầu xác thực 2 bước.");
            else if (result.IsNotAllowed)
                ModelState.AddModelError("", "Không được phép đăng nhập. Vui lòng liên hệ quản trị.");
            else
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");

            return View(vm);
        }

        // ===== LOGOUT =====
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInMgr.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // (Optional) trang AccessDenied nếu bạn muốn dùng /Auth/Denied
        [HttpGet]
        public IActionResult Denied()
        {
            return View();
        }
    }
}
