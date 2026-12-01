using Microsoft.Extensions.Options;
using Portofolio.Data;

namespace Portofolio.Services;

/// <summary>Konfigurasi <c>Site</c> (appsettings.json / variabel lingkungan <c>Site__Url</c>).</summary>
public sealed class SiteOptions
{
    /// <summary>Domain produksi tanpa garis miring di akhir, mis. https://portofolio-baim.onrender.com.</summary>
    public string Url { get; set; } = "https://example.com";
}

/// <summary>URL absolut (canonical, OG, sitemap) dan URL file upload.</summary>
public sealed class SiteUrls(IOptions<SiteOptions> options)
{
    public string Absolute(string path) => options.Value.Url.TrimEnd('/') + path;

    /// <summary>URL file yang disimpan di database (disajikan oleh endpoint /files), atau null.</summary>
    public static string? File(Guid? id) => id is { } x ? $"/files/{x:N}" : null;

    /// <summary>Tombol "Unduh CV": file dari admin jika ada, selain itu /cv.pdf di wwwroot.</summary>
    public static string Cv(SiteProfile profile) => File(profile.CvFileId) ?? "/cv.pdf";

    public string OgImage(SiteProfile? profile) => Absolute(File(profile?.OgImageFileId) ?? "/og.png");
}
