using Portofolio.Seo;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

var app = builder.Build();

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

app.Run();
