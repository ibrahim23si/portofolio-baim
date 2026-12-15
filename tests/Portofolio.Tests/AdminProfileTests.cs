using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Portofolio.Tests;

/// <summary>/admin/profil.</summary>
public sealed class AdminProfileTests(PostgresFixture pg) : AppTest(pg)
{
    private static readonly byte[] Pdf = [.. "%PDF-1.7\n1 0 obj\n"u8];
    private static readonly byte[] Png = TestImages.Png(1200, 800);

    /// <summary>Isi form yang valid (sama dengan data seed), bisa ditimpa per field.</summary>
    private static List<(string, string)> ValidForm(string token, params (string Key, string Value)[] overrides)
    {
        var f = new Dictionary<string, string>
        {
            ["Input.Name"] = "Ibrahim", ["Input.Nickname"] = "Baim",
            ["Input.Role"] = "Information Systems Student", ["Input.Location"] = "Pekanbaru, Indonesia",
            ["Input.Tagline"] = "Tagline baru.", ["Input.About"] = "Paragraf satu.\n\nParagraf dua.",
            ["Input.Email"] = "baim@contoh.id", ["__RequestVerificationToken"] = token,
        };
        foreach (var (k, v) in overrides) f[k] = v;
        return [.. f.Select(kv => (kv.Key, kv.Value))];
    }

    private static List<(string, string)> Links(params (string Index, string Label, string Href, bool Remove)[] rows)
    {
        var list = new List<(string, string)>();
        foreach (var (i, label, href, remove) in rows)
        {
            list.Add(("Links.Index", i));
            list.Add(($"Links[{i}].Label", label));
            list.Add(($"Links[{i}].Href", href));
            if (remove) list.Add(($"Links[{i}].Remove", "true"));
        }
        return list;
    }

    private async Task<(HttpClient Browser, string Token)> OpenForm()
    {
        var browser = await App.LoginAsync();
        var html = await browser.GetStringAsync("/admin/profil");
        return (browser, Forms.Token(html));
    }

    [Fact]
    public async Task Profile_page_requires_login_and_shows_current_values()
    {
        using var anon = App.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await anon.GetAsync("/admin/profil")).StatusCode);

        var browser = await App.LoginAsync();
        var html = await browser.GetStringAsync("/admin/profil");
        Assert.Contains("value=\"email@contoh.com\"", html);
        Assert.Contains("value=\"https://github.com/\"", html);
        Assert.Contains("Belum ada CV", html);
    }

    [Fact]
    public async Task Saving_updates_the_public_site_immediately()
    {
        var (browser, token) = await OpenForm();
        var res = await browser.PostAsync("/admin/profil", Forms.Multipart(
            [.. ValidForm(token), .. Links(("0", "GitHub", "https://github.com/ibrahim23si", false))]));

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("Profil tersimpan", await browser.GetStringAsync("/admin/profil"));

        var home = await App.CreateClient().GetStringAsync("/");
        Assert.Contains("mailto:baim@contoh.id", home);
        Assert.Contains("Tagline baru.", home);
        Assert.Contains("<p>Paragraf satu.</p>", home);
        Assert.Contains("<p>Paragraf dua.</p>", home);
        Assert.Contains("href=\"https://github.com/ibrahim23si\"", home);
        Assert.DoesNotContain("instagram.com", home);
    }

    [Fact]
    public async Task Invalid_input_is_rejected_keeps_other_values_and_saves_nothing()
    {
        var (browser, token) = await OpenForm();
        var res = await browser.PostAsync("/admin/profil", Forms.Multipart(
            [.. ValidForm(token, ("Input.Email", "bukan-email"), ("Input.Name", "")),
             .. Links(("0", "Situs", "javascript:alert(1)", false), ("1", "", "https://x.test", false))]));
        var html = await res.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Format email tidak valid.", html);
        Assert.Contains("Nama wajib diisi.", html);
        Assert.Contains("URL harus diawali https:// atau http://.", html);
        Assert.Contains("Label wajib diisi.", html);
        Assert.Contains("value=\"Tagline baru.\"", html); // isian lain tidak hilang
        Assert.Equal("email@contoh.com", await App.WithDbAsync(async db => (await db.Profiles.SingleAsync()).Email));
        Assert.Equal(3, await App.WithDbAsync(db => db.SocialLinks.CountAsync()));
    }

    [Fact]
    public async Task Location_saves_rounded_coordinates_note_and_map_choice()
    {
        var (browser, token) = await OpenForm();
        var res = await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token,
            ("Input.RemoteNote", " Bisa remote. "), ("Input.Latitude", "0.507123"), ("Input.Longitude", "101.447777"),
            ("Input.ShowMap", "true"))));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);

        var p = await App.WithDbAsync(db => db.Profiles.SingleAsync());
        Assert.Equal("Bisa remote.", p.RemoteNote);
        Assert.Equal(0.51, p.Latitude);
        Assert.Equal(101.45, p.Longitude);
        Assert.True(p.ShowMap);

        var form = await browser.GetStringAsync("/admin/profil");
        Assert.Contains("data-lat=\"0.51\"", form);
        Assert.Contains("data-location-picker", form);
        Assert.Contains("data-show-map", await App.CreateClient().GetStringAsync("/"));

        // Titik dikosongkan → koordinat terhapus.
        token = Forms.Token(form);
        await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token, ("Input.Latitude", ""), ("Input.Longitude", ""))));
        p = await App.WithDbAsync(db => db.Profiles.SingleAsync());
        Assert.Null(p.Latitude);
        Assert.False(p.ShowMap);
    }

    [Theory]
    [InlineData("", "", "true", "Pilih titik di peta dulu")]
    [InlineData("0.5", "", "false", "Titik peta tidak valid")]
    [InlineData("91", "101", "false", "Titik peta tidak valid")]
    [InlineData("0,5", "101", "false", "Titik peta tidak valid")]
    public async Task Invalid_location_is_rejected_and_saves_nothing(string lat, string lng, string showMap, string error)
    {
        var (browser, token) = await OpenForm();
        var res = await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token,
            ("Input.Latitude", lat), ("Input.Longitude", lng), ("Input.ShowMap", showMap), ("Input.Tagline", "Jangan tersimpan."))));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains(error, await res.Content.ReadAsStringAsync());
        var p = await App.WithDbAsync(db => db.Profiles.SingleAsync());
        Assert.NotEqual("Jangan tersimpan.", p.Tagline);
        Assert.Null(p.Latitude);
    }

    [Fact]
    public async Task Showing_map_requires_a_city()
    {
        var (browser, token) = await OpenForm();
        var res = await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token,
            ("Input.Location", ""), ("Input.Latitude", "0.51"), ("Input.Longitude", "101.45"), ("Input.ShowMap", "true"))));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Isi kota dulu", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Links_follow_form_order_and_removed_or_blank_rows_are_dropped()
    {
        var (browser, token) = await OpenForm();
        // Nomor baris (Index) sengaja tidak urut, seperti setelah diurutkan ulang dengan ↑/↓.
        await browser.PostAsync("/admin/profil", Forms.Multipart(
            [.. ValidForm(token), .. Links(
                ("2", "Instagram", "https://instagram.com/baim", false),
                ("0", "GitHub", "https://github.com/baim", false),
                ("1", "LinkedIn", "https://linkedin.com/in/baim", true),
                ("n9", "", "", false))]));

        var links = await App.WithDbAsync(db => db.SocialLinks.OrderBy(l => l.SortOrder).Select(l => l.Label).ToListAsync());
        Assert.Equal(["Instagram", "GitHub"], links);
    }

    [Fact]
    public async Task Cv_upload_shows_button_replacing_deletes_old_file_and_remove_hides_it()
    {
        var home = await App.CreateClient().GetStringAsync("/");
        Assert.DoesNotContain("Unduh CV", home); // belum ada CV → tombol tersembunyi

        var (browser, token) = await OpenForm();
        await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token), ("CvUpload", "CV Baim.pdf", Pdf)));
        var first = await App.WithDbAsync(async db => (await db.Profiles.SingleAsync()).CvFileId);
        Assert.NotNull(first);
        Assert.Contains($"href=\"/files/{first:N}\"", await App.CreateClient().GetStringAsync("/"));

        token = Forms.Token(await browser.GetStringAsync("/admin/profil"));
        await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token), ("CvUpload", "cv-baru.pdf", Pdf)));
        var second = await App.WithDbAsync(async db => (await db.Profiles.SingleAsync()).CvFileId);
        Assert.NotEqual(first, second);
        Assert.Equal(1, await App.WithDbAsync(db => db.Files.CountAsync())); // file lama ikut terhapus

        token = Forms.Token(await browser.GetStringAsync("/admin/profil"));
        await browser.PostAsync("/admin/profil", Forms.Multipart([.. ValidForm(token), ("RemoveCv", "true")]));
        Assert.Null(await App.WithDbAsync(async db => (await db.Profiles.SingleAsync()).CvFileId));
        Assert.Equal(0, await App.WithDbAsync(db => db.Files.CountAsync()));
        Assert.DoesNotContain("Unduh CV", await App.CreateClient().GetStringAsync("/"));
    }

    [Fact]
    public async Task Profile_photo_shows_in_about_replacing_deletes_old_files_and_remove_hides_it()
    {
        static string About(string home) => home[home.IndexOf("id=\"about\"", StringComparison.Ordinal)..home.IndexOf("id=\"skills\"", StringComparison.Ordinal)];
        Assert.DoesNotContain("<img", About(await App.CreateClient().GetStringAsync("/"))); // tanpa foto: hanya teks

        var (browser, token) = await OpenForm();
        Assert.Contains("data-ratio=\"0.8000\"", await browser.GetStringAsync("/admin/profil")); // editor memotong 4:5
        await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token), ("PhotoUpload", "foto.png", TestImages.Png(3000, 4000))));
        var first = await App.WithDbAsync(db => db.Profiles.AsNoTracking().SingleAsync());
        Assert.NotNull(first.PhotoFileId);
        Assert.NotNull(first.PhotoMasterId);
        Assert.Contains($"<img src=\"/files/{first.PhotoFileId:N}\" alt=\"Ibrahim\" width=\"800\" height=\"1000\"",
            About(await App.CreateClient().GetStringAsync("/")));

        token = Forms.Token(await browser.GetStringAsync("/admin/profil"));
        await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token), ("PhotoUpload", "foto-baru.png", TestImages.Png(1200, 1500))));
        var second = await App.WithDbAsync(db => db.Profiles.AsNoTracking().SingleAsync());
        Assert.NotEqual(first.PhotoFileId, second.PhotoFileId);
        Assert.Equal(2, await App.WithDbAsync(db => db.Files.CountAsync())); // master + tampil lama ikut terhapus

        token = Forms.Token(await browser.GetStringAsync("/admin/profil"));
        await browser.PostAsync("/admin/profil", Forms.Multipart([.. ValidForm(token), ("RemovePhoto", "true")]));
        var removed = await App.WithDbAsync(db => db.Profiles.AsNoTracking().SingleAsync());
        Assert.Null(removed.PhotoFileId);
        Assert.Null(removed.PhotoMasterId);
        Assert.Equal(0, await App.WithDbAsync(db => db.Files.CountAsync()));
        Assert.DoesNotContain("<img", About(await App.CreateClient().GetStringAsync("/")));
    }

    [Fact]
    public async Task Og_image_upload_is_used_in_meta_tags()
    {
        var (browser, token) = await OpenForm();
        await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm(token), ("OgUpload", "pratinjau.png", Png)));
        var id = await App.WithDbAsync(async db => (await db.Profiles.SingleAsync()).OgImageFileId);

        var home = await App.CreateClient().GetStringAsync("/");
        Assert.Contains($"<meta property=\"og:image\" content=\"{PortfolioFactory.SiteUrl}/files/{id:N}\" />", home);
    }

    [Fact]
    public async Task Bad_upload_shows_error_and_saves_nothing_else()
    {
        var (browser, token) = await OpenForm();
        var res = await browser.PostAsync("/admin/profil", Forms.Multipart(
            ValidForm(token), ("CvUpload", "cv.pdf", [.. "<html>bukan pdf</html>"u8])));
        var html = await res.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Isi file tidak cocok", html);
        Assert.Contains("File yang tadi dipilih perlu dipilih ulang.", html);
        Assert.Equal(0, await App.WithDbAsync(db => db.Files.CountAsync()));
        Assert.Equal("email@contoh.com", await App.WithDbAsync(async db => (await db.Profiles.SingleAsync()).Email));
    }

    [Fact]
    public async Task Post_without_antiforgery_token_is_rejected()
    {
        var browser = await App.LoginAsync();
        var res = await browser.PostAsync("/admin/profil", Forms.Multipart(ValidForm("token-palsu")));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Theory]
    [InlineData("Satu.\n\nDua.", new[] { "Satu.", "Dua." })]
    [InlineData("  Satu.\r\n   \r\n\r\nDua.\nmasih dua.  ", new[] { "Satu.", "Dua.\nmasih dua." })]
    [InlineData("", new string[0])]
    public void About_text_is_split_on_blank_lines(string text, string[] expected) =>
        Assert.Equal(expected, Portofolio.Pages.Admin.AdminText.SplitParagraphs(text));
}

/// <summary>Batas ukuran kiriman: ditolak sebelum dibaca, dengan pesan jelas.</summary>
public sealed class UploadLimitTests(PostgresFixture pg) : AppTest(pg)
{
    [Fact]
    public async Task Oversized_upload_gets_413_with_a_readable_message()
    {
        var browser = await App.LoginAsync();
        var token = Forms.Token(await browser.GetStringAsync("/admin/profil"));
        var form = Forms.Multipart([("__RequestVerificationToken", token)],
            ("CvUpload", "besar.pdf", new byte[Portofolio.Files.FileStore.MaxRequestBytes + 1]));

        var res = await browser.PostAsync("/admin/profil", form);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, res.StatusCode);
        Assert.Contains("File terlalu besar", await res.Content.ReadAsStringAsync());
    }
}
