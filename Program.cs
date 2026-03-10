using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using Razor.Templating.Core;
using System.Threading.RateLimiting;
using WebApplication4.Areas.Admin.Services;
using WebApplication4.Models;
using WebApplication4.Options;
using WebApplication4.Services;

var builder = WebApplication.CreateBuilder(args);

// ===== EPPlus License (EPPlus 5) =====
ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

// ===== DbContext =====
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()
    )
);

// ===== Identity =====
builder.Services.AddIdentity<User, IdentityRole>(opt =>
{
    opt.SignIn.RequireConfirmedEmail = false;
    opt.SignIn.RequireConfirmedAccount = false;
    opt.SignIn.RequireConfirmedPhoneNumber = false;

    // ✅ Password policy mạnh hơn (khuyến nghị cho public)
    opt.Password.RequiredLength = 10;
    opt.Password.RequireNonAlphanumeric = true;
    opt.Password.RequireUppercase = true;
    opt.Password.RequireLowercase = true;
    opt.Password.RequireDigit = true;

    // ✅ Lockout chống brute-force
    opt.Lockout.AllowedForNewUsers = true;
    opt.Lockout.MaxFailedAccessAttempts = 5;
    opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// ✅ Harden Identity auth cookie (cookie đăng nhập)
builder.Services.ConfigureApplicationCookie(opt =>
{
    opt.Cookie.HttpOnly = true;
    opt.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opt.Cookie.SameSite = SameSiteMode.Lax; // hoặc Strict tùy flow
    opt.SlidingExpiration = true;
    opt.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    opt.LoginPath = "/Auth/Login";
    opt.AccessDeniedPath = "/Auth/Denied";
});

// ✅ Rate Limiting (credential stuffing protection)
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // 10 requests / 1 phút
    o.AddFixedWindowLimiter("login", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 10;
        opt.QueueLimit = 0;
    });
});

// ===== Services =====
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<ExcelExportService>();

// SMTP Options validate on start
builder.Services
    .AddOptions<SmtpOptions>()
    .Bind(builder.Configuration.GetSection("Smtp"))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Host), "Smtp:Host required")
    .Validate(o => o.Port > 0, "Smtp:Port required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.User), "Smtp:User required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Pass), "Smtp:Pass required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.FromEmail), "Smtp:FromEmail required")
    .ValidateOnStart();

builder.Services.AddTransient<IBookingEmailSender, SmtpEmailSender>();

// Đăng ký RoomService
builder.Services.AddScoped<IRoomService, RoomService>();

// ✅ Global Anti-forgery (tự validate cho POST/PUT/DELETE/PATCH)
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddRazorTemplating();

// ✅ SESSION: phải đăng ký TRƯỚC builder.Build()
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;

    // ✅ Harden Session cookie
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

var app = builder.Build();

// ===== Pipeline =====
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

// ✅ Rate limiter middleware (đặt sau routing là ổn)
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// ===== Routes =====
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

// ===== Migrate + Seed =====
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;

    // Migrate DB
    var db = sp.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    // Seed RoomFeatures (luôn seed nếu chưa có)
    await SeedRoomFeaturesAsync(db);
}

// ✅ Seed Roles/Admin: chỉ seed khi DEV hoặc SeedAdmin=true
//    Password KHÔNG hardcode => lấy từ Env/UserSecrets: AdminSeed:Password
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var config = sp.GetRequiredService<IConfiguration>();

    await SeedRolesAndAdminAsync(sp, config, env);
}

app.Run();

// ===== Seeds =====
static async Task SeedRolesAndAdminAsync(IServiceProvider services, IConfiguration config, IWebHostEnvironment env)
{
    var roleMgr = services.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var r in new[] { "Admin", "User" })
        if (!await roleMgr.RoleExistsAsync(r)) await roleMgr.CreateAsync(new IdentityRole(r));

    // Chỉ seed khi bật cờ hoặc đang DEV
    var seedAdmin = config.GetValue<bool>("SeedAdmin");
    if (!seedAdmin && !env.IsDevelopment()) return;

    var userMgr = services.GetRequiredService<UserManager<User>>();

    var email = (config["DefaultAdmin:Email"] ?? "admin@demo.com").Trim();
    var pass = config["AdminSeed:Password"]; // lấy từ ENV/UserSecrets

    if (string.IsNullOrWhiteSpace(pass))
        throw new InvalidOperationException("Missing AdminSeed:Password. Set via Environment Variable/Admin UserSecrets.");

    var exists = await userMgr.FindByEmailAsync(email);
    if (exists == null)
    {
        var admin = new User
        {
            UserName = email,
            Email = email,
            FirstName = "Admin",
            LastName = "Seed",
            EmailConfirmed = true
        };

        var res = await userMgr.CreateAsync(admin, pass);
        if (!res.Succeeded)
            throw new Exception(string.Join("; ", res.Errors.Select(e => e.Description)));

        var addRole = await userMgr.AddToRoleAsync(admin, "Admin");
        if (!addRole.Succeeded)
            throw new Exception(string.Join("; ", addRole.Errors.Select(e => e.Description)));
    }
    else
    {
        if (!await userMgr.IsInRoleAsync(exists, "Admin"))
        {
            var addRole = await userMgr.AddToRoleAsync(exists, "Admin");
            if (!addRole.Succeeded)
                throw new Exception(string.Join("; ", addRole.Errors.Select(e => e.Description)));
        }
    }
}

static async Task SeedRoomFeaturesAsync(AppDbContext context)
{
    if (!context.RoomFeatures.Any())
    {
        var features = new[]
        {
            new RoomFeature { Name = "Máy chiếu", Description = "Có máy chiếu", IconClass = "fas fa-projector" },
            new RoomFeature { Name = "Máy lạnh", Description = "Điều hòa nhiệt độ", IconClass = "fas fa-snowflake" },
            new RoomFeature { Name = "Wifi", Description = "Kết nối internet", IconClass = "fas fa-wifi" },
            new RoomFeature { Name = "TV", Description = "Tivi màn hình lớn", IconClass = "fas fa-tv" },
            new RoomFeature { Name = "Loa", Description = "Hệ thống âm thanh", IconClass = "fas fa-volume-up" },
            new RoomFeature { Name = "Bảng trắng", Description = "Bảng viết", IconClass = "fas fa-chalkboard" },
            new RoomFeature { Name = "Máy tính", Description = "Máy tính để bàn", IconClass = "fas fa-desktop" },
            new RoomFeature { Name = "Webcam", Description = "Camera hội nghị", IconClass = "fas fa-camera" },
            new RoomFeature { Name = "Micro", Description = "Hệ thống micro", IconClass = "fas fa-microphone" },
            new RoomFeature { Name = "Ổ cắm", Description = "Nhiều ổ cắm điện", IconClass = "fas fa-plug" }
        };

        context.RoomFeatures.AddRange(features);
        await context.SaveChangesAsync();
    }
}
