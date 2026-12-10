using System.Net;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Tests;

/// <summary>Halaman publik membaca konten dari database.</summary>
public sealed class PublicPagesTests(PostgresFixture pg) : AppTest(pg)
{
    [Fact]
    public async Task Home_shows_seeded_content_in_admin_order()
    {
        var html = await Get("/");

        Assert.Contains("Ibrahim <span class=\"text-muted\">(Baim)</span>", html);
        Assert.Contains("mailto:email@contoh.com", html);
        Assert.Contains("Pekanbaru, Indonesia", html);
        AssertInOrder(html, "Proyek Koperasi Desa Merah Putih", "Aplikasi Mobile (Kotlin)", "Dashboard Business Intelligence");
        AssertInOrder(html, ">Web<", ">Mobile<", ">Data &amp; AI<", ">Quality &amp; Governance<", ">Tools<");
        Assert.DoesNotContain("contoh.svg", html);
    }

    [Fact]
    public async Task Location_block_in_contact_shows_city_and_note_before_map_without_loading_leaflet()
    {
        await App.WithDbAsync(async db =>
        {
            var p = await db.Profiles.SingleAsync();
            p.RemoteNote = "Terbuka untuk kerja remote.";
            p.Latitude = 0.51;
            p.Longitude = 101.45;
            p.ShowMap = true;
            await db.SaveChangesAsync();
        });

        var html = await Get("/");
        var contact = html[html.IndexOf("id=\"contact\"", StringComparison.Ordinal)..];
        AssertInOrder(contact, "📍 Pekanbaru, Indonesia", "Terbuka untuk kerja remote.", "data-show-map");
        Assert.Contains("data-lat=\"0.51\"", contact);
        Assert.Contains("data-lng=\"101.45\"", contact);
        Assert.Single(html.Split("📍").Skip(1)); // tidak lagi di "Tentang Saya"
        // Sebelum diklik: tidak ada Leaflet, tile, atau iframe peta di HTML awal.
        Assert.DoesNotContain("leaflet", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("openstreetmap", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<iframe", html);
        Assert.Contains("src=\"/js/location-map.", html); // nama file diberi sidik (fingerprint)
    }

    [Fact]
    public async Task Map_button_needs_show_map_and_coordinates_and_empty_city_hides_the_block()
    {
        await App.WithDbAsync(async db =>
        {
            var p = await db.Profiles.SingleAsync();
            p.Latitude = 0.51;
            p.Longitude = 101.45;
            p.ShowMap = false;
            await db.SaveChangesAsync();
        });
        var html = await Get("/");
        Assert.Contains("data-location", html);
        Assert.DoesNotContain("data-show-map", html);
        Assert.DoesNotContain("/js/location-map.", html);

        await App.WithDbAsync(async db =>
        {
            var p = await db.Profiles.SingleAsync();
            p.Location = "";
            p.ShowMap = true;
            await db.SaveChangesAsync();
        });
        html = await Get("/");
        Assert.DoesNotContain("data-location", html);
        Assert.DoesNotContain("data-show-map", html);
        Assert.DoesNotContain("📍", html);
    }

    [Fact]
    public async Task Database_changes_show_up_without_restart()
    {
        Assert.Contains("mailto:email@contoh.com", await Get("/"));

        await App.WithDbAsync(async db =>
        {
            (await db.Profiles.SingleAsync()).Email = "baim@contoh.id";
            var kotlin = await db.Projects.SingleAsync(p => p.Slug == "aplikasi-kotlin");
            kotlin.SortOrder = -1; // pindah ke paling depan
            await db.SaveChangesAsync();
        });

        var html = await Get("/");
        Assert.Contains("mailto:baim@contoh.id", html);
        Assert.DoesNotContain("email@contoh.com", html);
        AssertInOrder(html, "Aplikasi Mobile (Kotlin)", "Proyek Koperasi Desa Merah Putih");
    }

    [Fact]
    public async Task Project_detail_comes_from_database()
    {
        await App.WithDbAsync(async db =>
        {
            var p = await db.Projects.SingleAsync(x => x.Slug == "dashboard-bi");
            p.Details = ["Paragraf pertama dari database.", "Paragraf kedua."];
            p.DemoUrl = "https://demo.baim.test";
            await db.SaveChangesAsync();
        });

        var html = await Get("/projects/dashboard-bi");

        Assert.Contains("<title>Dashboard Business Intelligence &#x2014; Ibrahim (Baim)</title>", html);
        Assert.Contains("<p>Paragraf pertama dari database.</p>", html);
        Assert.Contains("<p>Paragraf kedua.</p>", html);
        Assert.Contains("href=\"https://demo.baim.test\"", html);
        Assert.Contains($"<link rel=\"canonical\" href=\"{PortfolioFactory.SiteUrl}/projects/dashboard-bi\" />", html);
    }

    [Theory]
    [InlineData("/projects/tidak-ada")]
    [InlineData("/projects/Dashboard-BI")]
    public async Task Unknown_slug_returns_404_page(string path)
    {
        using var client = App.CreateClient();
        var res = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Contains("Halaman tidak ditemukan", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task New_project_appears_on_home_detail_and_sitemap()
    {
        await App.WithDbAsync(async db =>
        {
            db.Projects.Add(new Project
            {
                Slug = "proyek-baru", Title = "Proyek Baru", Description = "Ringkasan proyek baru.",
                Tags = ["Baru"], SortOrder = 10, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        });

        Assert.Contains("href=\"/projects/proyek-baru\"", await Get("/"));
        Assert.Contains("Ringkasan proyek baru.", await Get("/projects/proyek-baru"));
        Assert.Contains($"<loc>{PortfolioFactory.SiteUrl}/projects/proyek-baru</loc>", await Get("/sitemap.xml"));
    }

    [Fact]
    public async Task Sitemap_and_robots_use_configured_site_url()
    {
        var sitemap = await Get("/sitemap.xml");
        var robots = await Get("/robots.txt");

        Assert.Contains($"<loc>{PortfolioFactory.SiteUrl}/</loc>", sitemap);
        Assert.Equal(4, sitemap.Split("<loc>").Length - 1);
        Assert.Contains($"Sitemap: {PortfolioFactory.SiteUrl}/sitemap.xml", robots);
        Assert.Contains("Disallow: /admin", robots);
        Assert.Contains($"content=\"{PortfolioFactory.SiteUrl}/og.png\"", await Get("/"));
    }

    [Fact]
    public async Task Health_check_answers_without_touching_content()
    {
        Assert.Equal("ok", await Get("/healthz"));
    }

    private async Task<string> Get(string path)
    {
        using var client = App.CreateClient();
        var res = await client.GetAsync(path);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadAsStringAsync();
    }

    private static void AssertInOrder(string html, params string[] parts)
    {
        var last = -1;
        foreach (var part in parts)
        {
            var i = html.IndexOf(part, StringComparison.Ordinal);
            Assert.True(i > last, $"'{part}' tidak ditemukan setelah bagian sebelumnya.");
            last = i;
        }
    }
}
