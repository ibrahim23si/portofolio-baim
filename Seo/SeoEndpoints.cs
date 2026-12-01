using System.Text;
using System.Xml.Linq;
using Portofolio.Data.Static;

namespace Portofolio.Seo;

/// <summary><c>/sitemap.xml</c> dan <c>/robots.txt</c>, dibangun dari <see cref="SiteContent"/>.</summary>
public static class SeoEndpoints
{
    private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

    public static IEndpointRouteBuilder MapSeo(this IEndpointRouteBuilder app)
    {
        app.MapGet("/sitemap.xml", () => Results.Text(Sitemap(), "application/xml", Encoding.UTF8));
        app.MapGet("/robots.txt", () => Results.Text(Robots(), "text/plain", Encoding.UTF8));
        return app;
    }

    /// <summary>Beranda + semua halaman detail proyek, sebagai URL absolut.</summary>
    public static string Sitemap()
    {
        var paths = new[] { "/" }.Concat(SiteContent.Projects.Select(p => $"/projects/{p.Slug}"));
        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(Ns + "urlset",
                paths.Select(path => new XElement(Ns + "url",
                    new XElement(Ns + "loc", SiteContent.AbsoluteUrl(path))))));
        return doc.Declaration + "\n" + doc;
    }

    public static string Robots() =>
        $"""
        User-agent: *
        Allow: /

        Sitemap: {SiteContent.AbsoluteUrl("/sitemap.xml")}

        """;
}
