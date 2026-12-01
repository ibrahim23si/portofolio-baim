using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Portofolio.Data;

namespace Portofolio.Auth;

public static class AdminSetup
{
    public const string LoginPath = "/admin/login";
    public const int LoginAttemptsPerMinute = 5;

    /// <summary>Cookie login admin, rate limit login, kunci Data Protection di database, dan kunci folder /Admin.</summary>
    public static WebApplicationBuilder AddAdmin(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.Configure<AdminOptions>(builder.Configuration.GetSection("Admin"));
        services.AddSingleton<AdminCredentials>();

        // Tanpa ini setiap restart Render membuat cookie login dan token form lama tidak valid.
        services.AddDataProtection()
            .SetApplicationName("portofolio-baim")
            .PersistKeysToDbContext<PortfolioDb>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.LoginPath = LoginPath;
                o.LogoutPath = "/admin/logout";
                o.AccessDeniedPath = LoginPath;
                o.Cookie.Name = ".portofolio.admin";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = builder.Environment.IsProduction()
                    ? CookieSecurePolicy.Always
                    : CookieSecurePolicy.SameAsRequest;
                o.ExpireTimeSpan = TimeSpan.FromHours(12);
                o.SlidingExpiration = true;
            });
        services.AddAuthorization();

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Hanya POST login yang dibatasi; halaman lain tidak tersentuh.
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                HttpMethods.IsPost(ctx.Request.Method) && ctx.Request.Path.StartsWithSegments(LoginPath)
                    ? RateLimitPartition.GetFixedWindowLimiter(
                        "login:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = LoginAttemptsPerMinute,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                        })
                    : RateLimitPartition.GetNoLimiter("none"));
            o.OnRejected = async (ctx, ct) =>
            {
                ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                await ctx.HttpContext.Response.WriteAsync(
                    "Terlalu banyak percobaan login. Tunggu satu menit lalu coba lagi.", ct);
            };
        });

        return builder;
    }

    /// <summary>Halaman admin tidak boleh di-cache browser/proxy dan tidak diindeks mesin pencari.</summary>
    public static IApplicationBuilder UseAdminHeaders(this IApplicationBuilder app) =>
        app.Use(async (ctx, next) =>
        {
            if (ctx.Request.Path.StartsWithSegments("/admin"))
            {
                ctx.Response.OnStarting(() =>
                {
                    ctx.Response.Headers.CacheControl = "no-store";
                    ctx.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
                    return Task.CompletedTask;
                });
            }
            await next();
        });

    /// <summary>
    /// <c>dotnet run -- hash-password</c>: minta password (tidak ditampilkan saat diketik), cetak hash-nya.
    /// Mengembalikan true jika perintah ini yang dijalankan.
    /// </summary>
    public static bool TryRunHashPasswordCommand(string[] args)
    {
        if (args is not ["hash-password", ..])
        {
            return false;
        }

        var password = ReadSecret("Password admin baru: ");
        if (password.Length < 12)
        {
            Console.Error.WriteLine("Password minimal 12 karakter.");
            Environment.ExitCode = 1;
            return true;
        }
        if (!Console.IsInputRedirected && ReadSecret("Ulangi password: ") != password)
        {
            Console.Error.WriteLine("Password tidak sama.");
            Environment.ExitCode = 1;
            return true;
        }

        Console.WriteLine();
        Console.WriteLine(AdminCredentials.Hash(password));
        return true;
    }

    private static string ReadSecret(string prompt)
    {
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? "";
        }

        Console.Write(prompt);
        var chars = new List<char>();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace) { if (chars.Count > 0) chars.RemoveAt(chars.Count - 1); continue; }
            if (!char.IsControl(key.KeyChar)) chars.Add(key.KeyChar);
        }
        Console.WriteLine();
        return new string([.. chars]);
    }
}
