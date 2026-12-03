using Microsoft.EntityFrameworkCore;
using Portofolio.Auth;
using Microsoft.AspNetCore.Http.Features;
using Portofolio.Data;
using Portofolio.Files;
using Portofolio.Seo;
using Portofolio.Services;

// `dotnet run -- set-admin` / `dotnet run -- hash-password`: atur login admin lalu keluar (tanpa menjalankan situs).
if (AdminSetup.TryRunAdminCommand(args))
{
    return Environment.ExitCode;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(o =>
{
    // Semua halaman di /Admin butuh login, kecuali halaman login itu sendiri.
    o.Conventions.AuthorizeFolder("/Admin");
    o.Conventions.AllowAnonymousToPage("/Admin/Login");
    // Satu halaman form untuk tambah (/admin/proyek/baru) dan ubah (/admin/proyek/{id}). Rute "baru" diberi Order 1 agar
    // link dengan id memakai /admin/proyek/{id}, bukan /admin/proyek/baru?id=…; link tanpa id tetap ke /baru.
    foreach (var section in new[] { "Proyek", "Pengalaman", "Skill" })
    {
        o.Conventions.AddPageRouteModelConvention($"/Admin/{section}/Edit", model => model.Selectors.Add(new()
        {
            AttributeRouteModel = new() { Template = $"admin/{section.ToLowerInvariant()}/baru", Order = 1 },
        }));
    }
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

var admin = app.Services.GetRequiredService<AdminCredentials>();
if (!admin.IsConfigured)
{
    app.Logger.LogWarning(
        "Login admin belum dikonfigurasi (Admin:Username dan Admin:PasswordHash). Lokal: jalankan `dotnet run -- set-admin`.");
}
else if (!admin.HashLooksValid)
{
    app.Logger.LogWarning(
        "Admin:PasswordHash bukan hash yang valid (mungkin password asli yang tertempel), jadi login admin pasti gagal. " +
        "Lokal: jalankan `dotnet run -- set-admin`. Render: isi Admin__PasswordHash dengan hasil `dotnet run -- hash-password`.");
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
app.UseUploadLimit();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapSeo();
app.MapFiles();
// Untuk health check Render: tanpa database, jadi Neon tetap bisa "tidur" saat situs sepi.
// (Database sudah dipastikan bisa dipakai saat startup: migrasi gagal = aplikasi berhenti.)
app.MapGet("/healthz", () => Results.Text("ok"));

await app.RunAsync();
return 0;

/// <summary>Dibuka untuk WebApplicationFactory di proyek test.</summary>
public partial class Program;
