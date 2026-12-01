using Microsoft.EntityFrameworkCore;
using Portofolio.Data;
using Portofolio.Seo;
using Portofolio.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddDbContext<PortfolioDb>((sp, o) =>
    o.UseNpgsql(ConnectionString.Resolve(sp.GetRequiredService<IConfiguration>())));
builder.Services.Configure<SiteOptions>(builder.Configuration.GetSection("Site"));
builder.Services.AddSingleton<SiteUrls>();
builder.Services.AddScoped<ContentReader>();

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

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // HTTP → HTTPS dialihkan oleh proxy Render; HSTS tetap dikirim untuk request HTTPS
    // (skema https dibaca dari X-Forwarded-Proto, lihat ASPNETCORE_FORWARDEDHEADERS_ENABLED di Dockerfile).
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/NotFound");
app.UseRouting();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapSeo();

await app.RunAsync();
return 0;

/// <summary>Dibuka untuk WebApplicationFactory di proyek test.</summary>
public partial class Program;
