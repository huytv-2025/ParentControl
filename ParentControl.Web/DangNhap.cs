using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

public static class DangNhap
{
    private const string Cookie = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string ChuNha = "huy";   // nhà của bạn (dùng AppPassword, DeviceKey cũ)

    public static string Nha(ClaimsPrincipal? user) => user?.FindFirst("family")?.Value ?? ChuNha;

    // Nhà của bạn: AppPassword / DeviceKey. Nhà khác: tự dùng Mã nhà (từ 16 ký tự).
    public static string? TimNha(string input, string? matKhauChuNha)
    {
        if (!string.IsNullOrEmpty(matKhauChuNha) && Same(input, matKhauChuNha)) return ChuNha;
        if (input.Length < 16) return null;
        // Database chỉ lưu dạng băm, không lưu Mã nhà thật
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
    }

    public static void AddDangNhap(this IServiceCollection services)
    {
        services.AddAuthentication("chon")
            .AddPolicyScheme("chon", null, o => o.ForwardDefaultSelector = ctx =>
                ctx.Request.Headers.ContainsKey("X-Device-Key") ? "thietbi" : Cookie)
            .AddScheme<AuthenticationSchemeOptions, KhoaThietBi>("thietbi", null)
            .AddCookie(Cookie, o =>
            {
                o.LoginPath = "/login";
                o.ExpireTimeSpan = TimeSpan.FromDays(30);
                o.Cookie.SameSite = SameSiteMode.Lax;
            });

        // admin: mọi nơi; nhà khác: chỉ phần ParentControl; máy con: chỉ hub
        services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAssertion(c =>
            {
                if (c.User.IsInRole("admin")) return true;
                if (c.Resource is not HttpContext h) return false;
                var path = h.Request.Path;
                if (path.StartsWithSegments("/notificationHub"))
                    return c.User.IsInRole("device") || c.User.IsInRole("parent");
                return c.User.IsInRole("parent") &&
                    (path == "/" || path.StartsWithSegments("/Home") ||
                     path.StartsWithSegments("/api/notification") ||
                     path.StartsWithSegments("/api/voice"));
            })
            .Build());

        services.Configure<HubOptions>(o => o.AddFilter(new LocThietBi()));
    }

    public static void UseDangNhap(this WebApplication app)
    {
        var password = app.Configuration["AppPassword"];
        if (string.IsNullOrEmpty(password) || password.Length < 12)
            throw new InvalidOperationException("Hãy đặt biến AppPassword (từ 12 ký tự).");

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/logout", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync(Cookie);
            return Results.Redirect("/login");
        }).AllowAnonymous();

        app.MapGet("/login", () => Page("")).AllowAnonymous();

        app.MapPost("/login", async (HttpContext ctx) =>
        {
            var input = (await ctx.Request.ReadFormAsync())["password"].ToString();
            var found = TimNha(input.Trim(), password);
            if (found == null)
            {
                await Task.Delay(2000);
                return Page("Mã nhà phải từ 16 ký tự");
            }
            var id = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, found),
                new Claim(ClaimTypes.Role, found == ChuNha ? "admin" : "parent"),
                new Claim("family", found)
            }, Cookie);
            await ctx.SignInAsync(Cookie, new ClaimsPrincipal(id),
                new AuthenticationProperties { IsPersistent = true });
            return Results.Redirect("/");
        }).AllowAnonymous();
    }

    public static bool Same(string a, string b) => CryptographicOperations.FixedTimeEquals(
        SHA256.HashData(Encoding.UTF8.GetBytes(a)),
        SHA256.HashData(Encoding.UTF8.GetBytes(b)));

    private static IResult Page(string error) => Results.Content($"""
        <!doctype html><meta charset="utf-8">
        <meta name="viewport" content="width=device-width,initial-scale=1">
        <form method="post" style="max-width:300px;margin:80px auto;font:16px system-ui">
          <h3>Nhập Mã nhà hoặc mật khẩu</h3>
          <input type="password" name="password" required autofocus style="width:100%;padding:8px">
          <p style="color:red">{error}</p>
          <button style="padding:8px 16px">Vào</button>
        </form>
        """, "text/html; charset=utf-8");
}

public class KhoaThietBi(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder, IConfiguration config)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var found = DangNhap.TimNha(
            Request.Headers["X-Device-Key"].ToString().Trim(), config["DeviceKey"]);
        if (found == null)
            return Task.FromResult(AuthenticateResult.Fail("Sai Mã nhà"));

        var id = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Role, "device"),
            new Claim("family", found)
        }, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(id), Scheme.Name)));
    }
}

public class LocThietBi : IHubFilter
{
    private static readonly string[] ChoPhep =
        { "RegisterDevice", "UpdateActivity", "VoicePlaybackAcknowledged" };

    public ValueTask<object?> InvokeMethodAsync(HubInvocationContext context,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var user = context.Context.User;
        if (user?.IsInRole("admin") != true && user?.IsInRole("parent") != true &&
            !ChoPhep.Contains(context.HubMethodName))
            throw new HubException("Máy con không được dùng lệnh này.");
        return next(context);
    }
}