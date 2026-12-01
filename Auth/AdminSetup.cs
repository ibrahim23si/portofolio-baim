using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Portofolio.Data;

namespace Portofolio.Auth;

public static class AdminSetup
{
    public const string LoginPath = "/admin/login";
    public const int MinPasswordLength = 12;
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
    /// Perintah baris-perintah admin; mengembalikan true jika salah satunya yang dijalankan.
    /// <list type="bullet">
    /// <item><c>dotnet run -- set-admin</c>: tanya username + password, simpan hash ke user-secrets (untuk laptop).</item>
    /// <item><c>dotnet run -- hash-password</c>: tanya password, cetak hash-nya (untuk diisi di Render).</item>
    /// </list>
    /// </summary>
    public static bool TryRunAdminCommand(string[] args)
    {
        switch (args)
        {
            case ["hash-password", ..]:
                if (AskNewPassword() is { } pw)
                {
                    Console.WriteLine();
                    Console.WriteLine("Hash (isi ke Admin__PasswordHash di Render):");
                    Console.WriteLine(AdminCredentials.Hash(pw));
                }
                return true;

            case ["set-admin", ..]:
                Console.Write("Username admin [baim]: ");
                var username = (Console.ReadLine() ?? "").Trim();
                if (username.Length == 0) username = "baim";
                if (AskNewPassword() is { } password)
                {
                    var path = UserSecrets.Write(new()
                    {
                        ["Admin:Username"] = username,
                        ["Admin:PasswordHash"] = AdminCredentials.Hash(password),
                    });
                    Console.WriteLine();
                    Console.WriteLine($"Tersimpan untuk laptop ini ({path}).");
                    Console.WriteLine($"Login di http://localhost:3000/admin sebagai \"{username}\" setelah `dotnet watch` di-restart.");
                }
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Minta password lalu ulangi; ditanya ulang (maks. 3 kali) jika terlalu pendek atau tidak sama.
    /// null (dan exit code 1) jika tetap gagal.
    /// </summary>
    private static string? AskNewPassword()
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var password = ReadSecret($"Password admin baru (minimal {MinPasswordLength} karakter, tidak tampil saat diketik): ");
            if (password.Length < MinPasswordLength)
            {
                Console.Error.WriteLine($"Password terlalu pendek: {password.Length} karakter, minimal {MinPasswordLength}.");
                if (Console.IsInputRedirected) break;
                continue;
            }
            if (!Console.IsInputRedirected && ReadSecret("Ulangi password: ") != password)
            {
                Console.Error.WriteLine("Password kedua tidak sama dengan yang pertama.");
                continue;
            }
            return password;
        }

        Console.Error.WriteLine("Dibatalkan. Jalankan perintahnya lagi.");
        Environment.ExitCode = 1;
        return null;
    }

    private static string ReadSecret(string prompt)
    {
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? "";
        }

        // Buang ketikan yang masuk sebelum prompt muncul (mis. saat `dotnet run` masih build):
        // tanpa ini, Enter yang tertahan langsung menyelesaikan prompt dengan password kosong.
        while (Console.KeyAvailable) Console.ReadKey(intercept: true);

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
