using System.Net;
using Microsoft.EntityFrameworkCore;
using Portofolio.Pages.Admin;

namespace Portofolio.Tests;

/// <summary>/admin/proyek (Task 15).</summary>
public sealed class AdminProjectTests(PostgresFixture pg) : AppTest(pg)
{
    private static readonly byte[] Png = TestImages.Png(1200, 800);

    private static List<(string, string)> ProjectForm(string token, params (string Key, string Value)[] overrides)
    {
        var f = new Dictionary<string, string>
        {
            ["Input.Title"] = "Sistem Kasir Toko", ["Input.Slug"] = "",
            ["Input.Description"] = "Aplikasi kasir untuk toko kelontong.",
            ["Input.Details"] = "Paragraf pertama.\n\nParagraf kedua.",
            ["Input.Tags"] = "Laravel, MySQL, #laravel, UI/UX",
            ["Input.DemoUrl"] = "https://kasir.contoh.id", ["Input.RepoUrl"] = "",
            ["__RequestVerificationToken"] = token,
        };
        foreach (var (k, v) in overrides) f[k] = v;
        return [.. f.Select(kv => (kv.Key, kv.Value))];
    }

    private async Task<(HttpClient Browser, string Token)> Open(string path)
    {
        var browser = await App.LoginAsync();
        return (browser, Forms.Token(await browser.GetStringAsync(path)));
    }

    private Task<List<string>> Slugs() =>
        App.WithDbAsync(db => db.Projects.OrderBy(p => p.SortOrder).Select(p => p.Slug).ToListAsync());

    [Fact]
    public async Task List_requires_login_and_shows_projects_in_order()
    {
        using var anon = App.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await anon.GetAsync("/admin/proyek")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await anon.GetAsync("/admin/proyek/baru")).StatusCode);

        var browser = await App.LoginAsync();
        var html = await browser.GetStringAsync("/admin/proyek");
        var a = html.IndexOf("Proyek Koperasi Desa Merah Putih", StringComparison.Ordinal);
        var b = html.IndexOf("Aplikasi Mobile (Kotlin)", StringComparison.Ordinal);
        Assert.True(a > 0 && b > a);
        Assert.Contains("Masih ada teks \"TODO\"", html);

        // Link "Ubah" memakai /admin/proyek/{id}, bukan /admin/proyek/baru?id=…; tombol tambah tetap ke /baru.
        var id = await App.WithDbAsync(db => db.Projects.Where(p => p.Slug == "dashboard-bi").Select(p => p.Id).SingleAsync());
        Assert.Contains($"href=\"/admin/proyek/{id}\"", html);
        Assert.Contains("href=\"/admin/proyek/baru\"", html);
        Assert.DoesNotContain("baru?id=", html);
    }

    [Fact]
    public async Task New_project_with_image_goes_first_and_appears_everywhere()
    {
        var (browser, token) = await Open("/admin/proyek/baru");
        var res = await browser.PostAsync("/admin/proyek/baru",
            Forms.Multipart(ProjectForm(token), ("ImageUpload", "kasir.png", Png)));

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal(["sistem-kasir-toko", "koperasi-merah-putih", "aplikasi-kotlin", "dashboard-bi"], await Slugs());
        var p = await App.WithDbAsync(db => db.Projects.SingleAsync(x => x.Slug == "sistem-kasir-toko"));
        Assert.Equal(["Laravel", "MySQL", "UI/UX"], p.Tags); // "#laravel" duplikat dibuang
        Assert.Equal(["Paragraf pertama.", "Paragraf kedua."], p.Details);
        Assert.Null(p.RepoUrl);
        Assert.NotNull(p.ImageFileId);

        var client = App.CreateClient();
        var home = await client.GetStringAsync("/");
        Assert.Contains("data-cards=\"4\"", home);
        Assert.Contains($"src=\"/files/{p.ImageFileId:N}\"", home);
        Assert.Contains("<p>Paragraf kedua.</p>", await client.GetStringAsync("/projects/sistem-kasir-toko"));
        Assert.Contains($"<loc>{PortfolioFactory.SiteUrl}/projects/sistem-kasir-toko</loc>", await client.GetStringAsync("/sitemap.xml"));
        Assert.Contains("ditambahkan di urutan pertama", await browser.GetStringAsync("/admin/proyek"));
    }

    [Fact]
    public async Task Auto_slug_gets_a_number_when_taken_but_typed_duplicate_is_an_error()
    {
        var (browser, token) = await Open("/admin/proyek/baru");
        await browser.PostAsync("/admin/proyek/baru", Forms.Multipart(ProjectForm(token, ("Input.Title", "Dashboard BI"))));
        Assert.Contains("dashboard-bi-2", await Slugs());

        token = Forms.Token(await browser.GetStringAsync("/admin/proyek/baru"));
        var res = await browser.PostAsync("/admin/proyek/baru",
            Forms.Multipart(ProjectForm(token, ("Input.Title", "Apa saja"), ("Input.Slug", "aplikasi-kotlin"))));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Slug ini sudah dipakai proyek lain.", await res.Content.ReadAsStringAsync());
        Assert.Equal(4, (await Slugs()).Count);
    }

    [Theory]
    [InlineData("Slug Pakai Spasi")]
    [InlineData("huruf-BESAR")]
    [InlineData("-di-tepi-")]
    [InlineData("dua--hubung")]
    [InlineData("../admin")]
    public async Task Invalid_slug_is_rejected(string slug)
    {
        var (browser, token) = await Open("/admin/proyek/baru");
        var res = await browser.PostAsync("/admin/proyek/baru", Forms.Multipart(ProjectForm(token, ("Input.Slug", slug))));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Slug hanya boleh huruf kecil, angka, dan tanda hubung", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Invalid_fields_are_rejected_and_nothing_is_saved()
    {
        var (browser, token) = await Open("/admin/proyek/baru");
        var res = await browser.PostAsync("/admin/proyek/baru", Forms.Multipart(ProjectForm(token,
            ("Input.Title", ""), ("Input.DemoUrl", "javascript:alert(1)"), ("Input.RepoUrl", "github.com/baim")),
            ("ImageUpload", "gambar.png", [.. "<svg/>"u8])));
        var html = await res.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Judul wajib diisi.", html);
        Assert.Equal(2, html.Split("URL harus diawali https:// atau http://.").Length - 1);
        Assert.Contains("Isi file tidak cocok", html);
        Assert.Contains("Aplikasi kasir untuk toko kelontong.</textarea>", html); // isian lain tidak hilang
        Assert.Equal(3, (await Slugs()).Count);
        Assert.Equal(0, await App.WithDbAsync(db => db.Files.CountAsync()));
    }

    [Fact]
    public async Task Editing_changes_the_project_and_replacing_image_deletes_the_old_one()
    {
        var id = await App.WithDbAsync(db => db.Projects.Where(p => p.Slug == "dashboard-bi").Select(p => p.Id).SingleAsync());
        var path = $"/admin/proyek/{id}";

        var (browser, token) = await Open(path);
        Assert.Contains("value=\"dashboard-bi\"", await browser.GetStringAsync(path));
        await browser.PostAsync(path, Forms.Multipart(ProjectForm(token, ("Input.Title", "Dashboard Penjualan"), ("Input.Slug", "dashboard-bi")),
            ("ImageUpload", "a.png", Png)));
        var first = await App.WithDbAsync(db => db.Projects.Where(p => p.Id == id).Select(p => p.ImageFileId).SingleAsync());

        token = Forms.Token(await browser.GetStringAsync(path));
        await browser.PostAsync(path, Forms.Multipart(ProjectForm(token, ("Input.Title", "Dashboard Penjualan"), ("Input.Slug", "dashboard-bi")),
            ("ImageUpload", "b.png", Png)));
        var second = await App.WithDbAsync(db => db.Projects.Where(p => p.Id == id).Select(p => p.ImageFileId).SingleAsync());

        Assert.NotEqual(first, second);
        Assert.Equal(2, await App.WithDbAsync(db => db.Files.CountAsync())); // master + versi tampil baru; yang lama terhapus
        Assert.Equal(["koperasi-merah-putih", "aplikasi-kotlin", "dashboard-bi"], await Slugs()); // urutan tidak berubah saat ubah
        Assert.Contains("Dashboard Penjualan", await App.CreateClient().GetStringAsync("/projects/dashboard-bi"));

        token = Forms.Token(await browser.GetStringAsync(path));
        await browser.PostAsync(path, Forms.Multipart([.. ProjectForm(token, ("Input.Slug", "dashboard-bi")), ("RemoveImage", "true")]));
        Assert.Null(await App.WithDbAsync(db => db.Projects.Where(p => p.Id == id).Select(p => p.ImageFileId).SingleAsync()));
        Assert.Equal(0, await App.WithDbAsync(db => db.Files.CountAsync()));
    }

    [Fact]
    public async Task Uploaded_photo_is_processed_into_master_and_1600x900_webp_without_metadata()
    {
        var id = await App.WithDbAsync(db => db.Projects.Where(p => p.Slug == "dashboard-bi").Select(p => p.Id).SingleAsync());
        var path = $"/admin/proyek/{id}";
        var (browser, token) = await Open(path);

        await browser.PostAsync(path, Forms.Multipart(ProjectForm(token, ("Input.Slug", "dashboard-bi")),
            ("ImageUpload", "foto-hp.png", TestImages.Png(4000, 3000))));
        var (displayId, masterId) = await App.WithDbAsync(async db =>
        {
            var p = await db.Projects.SingleAsync(x => x.Id == id);
            return (p.ImageFileId, p.ImageMasterId);
        });

        Assert.NotNull(masterId);
        var res = await App.CreateClient().GetAsync($"/files/{displayId:N}");
        Assert.Equal("image/webp", res.Content.Headers.ContentType!.MediaType);
        var info = SixLabors.ImageSharp.Image.Identify(await res.Content.ReadAsByteArrayAsync());
        Assert.Equal((1600, 900), (info.Width, info.Height));

        token = Forms.Token(await browser.GetStringAsync(path));
        await browser.PostAsync(path, Forms.Multipart(ProjectForm(token, ("Input.Slug", "dashboard-bi")),
            ("ImageUpload", "dengan-gps.jpg", TestImages.JpegWithGpsAndRotation())));
        var stored = await App.WithDbAsync(async db =>
        {
            var p = await db.Projects.SingleAsync(x => x.Id == id);
            return await db.Files.Where(f => f.Id == p.ImageFileId || f.Id == p.ImageMasterId).Select(f => f.Content).ToListAsync();
        });
        Assert.Equal(2, stored.Count);
        Assert.All(stored, bytes => Assert.Null(SixLabors.ImageSharp.Image.Identify(bytes).Metadata.ExifProfile));
        Assert.Equal(2, await App.WithDbAsync(db => db.Files.CountAsync())); // file dari upload pertama sudah terhapus
    }

    [Fact]
    public async Task Moving_changes_order_on_the_site()
    {
        var id = await App.WithDbAsync(db => db.Projects.Where(p => p.Slug == "dashboard-bi").Select(p => p.Id).SingleAsync());
        var (browser, token) = await Open("/admin/proyek");

        await browser.PostAsync($"/admin/proyek?handler=Move&id={id}&dir=up", Forms.Encoded(("__RequestVerificationToken", token)));
        Assert.Equal(["koperasi-merah-putih", "dashboard-bi", "aplikasi-kotlin"], await Slugs());

        await browser.PostAsync($"/admin/proyek?handler=Move&id={id}&dir=up", Forms.Encoded(("__RequestVerificationToken", token)));
        await browser.PostAsync($"/admin/proyek?handler=Move&id={id}&dir=up", Forms.Encoded(("__RequestVerificationToken", token))); // sudah paling atas: tidak berubah
        Assert.Equal(["dashboard-bi", "koperasi-merah-putih", "aplikasi-kotlin"], await Slugs());

        var home = await App.CreateClient().GetStringAsync("/");
        Assert.True(home.IndexOf("Dashboard Business Intelligence", StringComparison.Ordinal)
            < home.IndexOf("Proyek Koperasi Desa Merah Putih", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Delete_asks_first_then_removes_project_and_image()
    {
        var id = await App.WithDbAsync(db => db.Projects.Where(p => p.Slug == "aplikasi-kotlin").Select(p => p.Id).SingleAsync());
        var (browser, token) = await Open($"/admin/proyek/{id}");
        await browser.PostAsync($"/admin/proyek/{id}", Forms.Multipart(ProjectForm(token, ("Input.Slug", "aplikasi-kotlin")), ("ImageUpload", "a.png", Png)));

        var confirm = await browser.GetStringAsync($"/admin/proyek/{id}/hapus");
        Assert.Contains("Ya, hapus", confirm);
        Assert.Equal(3, (await Slugs()).Count); // GET tidak menghapus apa pun

        var res = await browser.PostAsync($"/admin/proyek/{id}/hapus", Forms.Encoded(("__RequestVerificationToken", Forms.Token(confirm))));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal(["koperasi-merah-putih", "dashboard-bi"], await Slugs());
        Assert.Equal(0, await App.WithDbAsync(db => db.Files.CountAsync()));
        Assert.Equal(new[] { 0, 1 }, await App.WithDbAsync(db => db.Projects.OrderBy(p => p.SortOrder).Select(p => p.SortOrder).ToArrayAsync()));
        Assert.Equal(HttpStatusCode.NotFound, (await App.CreateClient().GetAsync("/projects/aplikasi-kotlin")).StatusCode);
    }

    [Fact]
    public async Task Unknown_project_is_404_and_posts_need_antiforgery()
    {
        var browser = await App.LoginAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/admin/proyek/99999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/admin/proyek/99999/hapus")).StatusCode);

        var id = await App.WithDbAsync(db => db.Projects.Select(p => p.Id).FirstAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync($"/admin/proyek/{id}/hapus", Forms.Encoded())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync($"/admin/proyek?handler=Move&id={id}&dir=up", Forms.Encoded())).StatusCode);
        Assert.Equal(3, (await Slugs()).Count);
    }

    [Theory]
    [InlineData("Sistem Kasir Toko", "sistem-kasir-toko")]
    [InlineData("Aplikasi Mobile (Kotlin)", "aplikasi-mobile-kotlin")]
    [InlineData("  Résumé Ü — Edisi #2!  ", "resume-u-edisi-2")]
    [InlineData("!!!", "proyek")]
    public void Slugify_makes_clean_slugs(string title, string expected) =>
        Assert.Equal(expected, AdminText.Slugify(title));

    [Fact]
    public void Tags_are_split_trimmed_and_deduplicated() =>
        Assert.Equal(["Laravel", "MySQL", "UI/UX"], AdminText.SplitTags(" Laravel, MySQL ,, #laravel, UI/UX ,"));
}
