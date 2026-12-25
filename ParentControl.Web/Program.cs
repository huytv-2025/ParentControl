using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Microsoft.EntityFrameworkCore;
using ParentControl.Web.Data;
using ParentControl.Web.Hubs;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ParentControlDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// =====================================================
// FIREBASE (Render dùng Secret File trong /etc/secrets)
// =====================================================

var firebasePath = File.Exists("/etc/secrets/firebase-admin.json")
    ? "/etc/secrets/firebase-admin.json"
    : Path.Combine(builder.Environment.ContentRootPath, "Firebase", "firebase-admin.json");

var credential = CredentialFactory.FromFile(
    firebasePath,
    "service_account"
);

FirebaseApp.Create(new AppOptions
{
    Credential = credential
});

// =====================================================
// SERVICES
// =====================================================

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddControllers();
builder.Services.AddDangNhap();

// =====================================================
// CORS
// =====================================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("ParentControlCors", policy =>
    {
        policy
            .WithOrigins(
                "https://localhost:7220",
                "https://overtimidly-ungoggled-isaura.ngrok-free.dev",
                "http://localhost:8085",
                "http://localhost:5158"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// =====================================================
// DATABASE
// =====================================================

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// =====================================================
// APP
// =====================================================

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// CORS phải đặt sau UseRouting
app.UseCors("ParentControlCors");

// Đăng nhập (đã gồm UseAuthentication và UseAuthorization)
app.UseDangNhap();

// =====================================================
// CONTROLLERS + SIGNALR
// =====================================================

app.MapControllers();

app.MapHub<NotificationHub>("/notificationHub");
app.MapHub<LiquidationScanHub>("/liquidationScanHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();