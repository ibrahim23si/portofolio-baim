using Microsoft.EntityFrameworkCore;
using Portofolio.Auth;
using Microsoft.AspNetCore.Http.Features;
using Portofolio.Data;
using Portofolio.Files;
using Portofolio.Seo;
using Portofolio.Services;

// `dotnet run -- hash-password`: buat hash password admin lalu keluar (tanpa menjalankan situs).
if (AdminSetup.TryRunHashPasswordCommand(args))
{
    return Environment.ExitCode;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(o =>
{
    // Semua halaman di /Admin butuh login, kecuali halaman login itu sendiri.
    o.Conventions.AuthorizeFolder("/Admin");
    o.Conventions.AllowAnonymousToPage("/Admin/Login");
});
builder.Services.AddDbContext<PortfolioDb>((sp, o) =>
    o.UseNpgsql(ConnectionString.Resolve(sp.GetRequiredService<IConfiguration>())));
builder.Services.Configure<SiteOptions>(builder.Configuration.GetSection("Site"));
builder.Services.AddSingleton<SiteUrls>();
builder.Services.AddScoped<ContentReader>();
builder.Services.AddScoped<FileStore>();
builder.Services.AddSingleton(TimeProvider.System);
// Upload terbesar adalah CV 5 MB; tolak body yang jauh lebih besar sebelum dibaca.
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = FileStore.MaxRequestBytes);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = FileStore.MaxRequestBytes);
builder.AddAdmin();

var app = builder.Build();

// Buat/perbarui tabel dan isi konten awal (hanya jika database masih kosong).
// Jika gagal (mis. connection string kosong/salah), catat alasannya dan berhenti dengan exit code 1,
// supaya log hosting jelas dan container tidak menggantung.
try
{
    await Seeder.MigrateAndSeedAsync(app.Services);
}
catch (Exception ex)
{
    app.Logger.LogCritical(ex, "Gagal menyiapkan database: {Message}", ex.Message);
    return 1;
}

if (!app.Services.GetRequiredService<AdminCredentials>().IsConfigured)
{
    app.Logger.LogWarning(
        "Login admin belum dikonfigurasi (Admin:Username dan Admin:PasswordHash). Panel admin tidak bisa dipakai sampai diisi.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // HTTP → HTTPS dialihkan oleh proxy Render; HSTS tetap dikirim untuk request HTTPS
    // (skema https dibaca dari X-Forwarded-Proto, lihat ASPNETCORE_FORWARDEDHEADERS_ENABLED di Dockerfile).
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/NotFound");
app.UseAdminHeaders();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapSeo();
app.MapFiles();

await app.RunAsync();
return 0;

/// <summary>Dibuka untuk WebApplicationFactory di proyek test.</summary>
public partial class Program;
