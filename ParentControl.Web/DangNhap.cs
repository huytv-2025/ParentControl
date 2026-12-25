using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

public static class DangNhap
{
    public static void AddDangNhap(this IServiceCollection services)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.LoginPath = "/login";
                o.ExpireTimeSpan = TimeSpan.FromDays(30);
                o.Cookie.SameSite = SameSiteMode.Lax;
            });
        // Mặc định mọi trang, API, SignalR đều phải đăng nhập
        services.AddAuthorization(o => o.FallbackPolicy =
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }

    public static void UseDangNhap(this WebApplication app)
    {
        var password = app.Configuration["AppPassword"];
        if (string.IsNullOrEmpty(password) || password.Length < 12)
            throw new InvalidOperationException("Hãy đặt biến AppPassword (từ 12 ký tự).");

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/login", () => Page("")).AllowAnonymous();

        app.MapPost("/login", async (HttpContext ctx) =>
        {
            var input = (await ctx.Request.ReadFormAsync())["password"].ToString();
            var ok = CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(input)),
                SHA256.HashData(Encoding.UTF8.GetBytes(password)));
            if (!ok)
            {
                await Task.Delay(2000);
                return Page("Sai mật khẩu");
            }
            var id = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "admin") },
                CookieAuthenticationDefaults.AuthenticationScheme);
            await ctx.SignInAsync(new ClaimsPrincipal(id),
                new AuthenticationProperties { IsPersistent = true });
            return Results.Redirect("/");
        }).AllowAnonymous();
    }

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