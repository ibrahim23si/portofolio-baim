using System.Text;
using System.Xml.Linq;
using Portofolio.Services;

namespace Portofolio.Seo;

/// <summary><c>/sitemap.xml</c> dan <c>/robots.txt</c>, dibangun dari database dan <c>Site:Url</c>.</summary>
public static class SeoEndpoints
{
    private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

    public static IEndpointRouteBuilder MapSeo(this IEndpointRouteBuilder app)
    {
        app.MapGet("/sitemap.xml", async (ContentReader content, SiteUrls urls, CancellationToken ct) =>
        {
            var projects = await content.GetProjectsAsync(ct);
            var paths = new[] { "/" }.Concat(projects.Select(p => $"/projects/{p.Slug}"));
            return Results.Text(Sitemap(paths.Select(urls.Absolute)), "application/xml", Encoding.UTF8);
        });
        app.MapGet("/robots.txt", (SiteUrls urls) =>
            Results.Text(Robots(urls.Absolute("/sitemap.xml")), "text/plain", Encoding.UTF8));
        return app;
    }

    public static string Sitemap(IEnumerable<string> absoluteUrls)
    {
        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(Ns + "urlset",
                absoluteUrls.Select(url => new XElement(Ns + "url", new XElement(Ns + "loc", url)))));
        return doc.Declaration + "\n" + doc;
    }

    public static string Robots(string sitemapUrl) =>
        $"""
        User-agent: *
        Allow: /
        Disallow: /admin

        Sitemap: {sitemapUrl}

        """;
}
