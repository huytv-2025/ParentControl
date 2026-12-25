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

    public static void AddDangNhap(this IServiceCollection services)
    {
        services.AddAuthentication("chon")
            // Máy con gửi header X-Device-Key, còn lại dùng cookie
            .AddPolicyScheme("chon", null, o => o.ForwardDefaultSelector = ctx =>
                ctx.Request.Headers.ContainsKey("X-Device-Key") ? "thietbi" : Cookie)
            .AddScheme<AuthenticationSchemeOptions, KhoaThietBi>("thietbi", null)
            .AddCookie(Cookie, o =>
            {
                o.LoginPath = "/login";
                o.ExpireTimeSpan = TimeSpan.FromDays(30);
                o.Cookie.SameSite = SameSiteMode.Lax;
            });

        // Phụ huynh vào được mọi nơi, máy con chỉ vào được /notificationHub
        services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAssertion(c => c.User.IsInRole("admin") ||
                (c.User.IsInRole("device") && c.Resource is HttpContext h &&
                 h.Request.Path.StartsWithSegments("/notificationHub")))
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
            if (!Same(input, password))
            {
                await Task.Delay(2000);
                return Page("Sai mật khẩu");
            }
            var id = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, "admin"),
                new Claim(ClaimTypes.Role, "admin")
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
          <h3>Đăng nhập</h3>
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
        var key = config["DeviceKey"];
        if (string.IsNullOrEmpty(key) || key.Length < 20 ||
            !DangNhap.Same(Request.Headers["X-Device-Key"].ToString(), key))
            return Task.FromResult(AuthenticateResult.Fail("Sai khóa thiết bị"));

        var id = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "device") }, Scheme.Name);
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
        if (context.Context.User?.IsInRole("admin") != true &&
            !ChoPhep.Contains(context.HubMethodName))
            throw new HubException("Máy con không được dùng lệnh này.");
        return next(context);
    }
}
