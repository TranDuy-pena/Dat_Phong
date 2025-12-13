using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;
using WebApplication4.Areas.Admin.Services;
using WebApplication4.Services;
using OfficeOpenXml;
using WebApplication4.Options;
using Razor.Templating.Core;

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

    opt.Password.RequiredLength = 6;
    opt.Password.RequireNonAlphanumeric = false;
    opt.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// ===== Services =====
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<ExcelExportService>();

// 4.3 update smtp
builder.Services
    .AddOptions<WebApplication4.Options.SmtpOptions>()
    .Bind(builder.Configuration.GetSection("Smtp"))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Host), "Smtp:Host required")
    .Validate(o => o.Port > 0, "Smtp:Port required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.User), "Smtp:User required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.Pass), "Smtp:Pass required")
    .Validate(o => !string.IsNullOrWhiteSpace(o.FromEmail), "Smtp:FromEmail required")
    .ValidateOnStart();

builder.Services.AddTransient<IBookingEmailSender, SmtpEmailSender>();
// End 4.3 update smtp

// THÊM DÒNG NÀY - Đăng ký RoomService
builder.Services.AddScoped<IRoomService, RoomService>();

builder.Services.AddControllersWithViews();
builder.Services.AddRazorTemplating();  // 4.3 update

// ✅ SESSION: phải đăng ký TRƯỚC builder.Build()
builder.Services.AddDistributedMemoryCache(); // cần cho Session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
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

// ✅ SESSION: dùng sau UseRouting và trước Auth
app.UseSession();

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
    var db = sp.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await SeedRolesAndAdminAsync(sp);

    // THÊM DÒNG NÀY - Seed data cho RoomFeatures
    await SeedRoomFeaturesAsync(db);
}

app.Run();

// ===== Seeds =====
static async Task SeedRolesAndAdminAsync(IServiceProvider services)
{
    var roleMgr = services.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var r in new[] { "Admin", "User" })
        if (!await roleMgr.RoleExistsAsync(r)) await roleMgr.CreateAsync(new IdentityRole(r));

    var userMgr = services.GetRequiredService<UserManager<User>>();
    var email = "admin@demo.com";
    var exists = await userMgr.FindByEmailAsync(email);
    if (exists == null)
    {
        var admin = new User
        {
            UserName = email,
            Email = email,
            FirstName = "Admin",
            LastName = "Demo",
            EmailConfirmed = true
        };
        var res = await userMgr.CreateAsync(admin, "Admin@123");
        if (res.Succeeded) await userMgr.AddToRoleAsync(admin, "Admin");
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
