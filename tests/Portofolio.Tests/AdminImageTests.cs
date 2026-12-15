using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Portofolio.Tests;

/// <summary>Titik fokus gambar di admin proyek dan profil.</summary>
public sealed class AdminImageTests(PostgresFixture pg) : AppTest(pg)
{
    /// <summary>2000×600, kiri merah, kanan biru: potongan 16:9 hanya memuat salah satu sisi jika fokus di tepi.</summary>
    private static readonly byte[] Split = TestImages.SplitPng(2000, 600);

    private static List<(string, string)> ProjectForm(string token, params (string Key, string Value)[] extra) =>
    [
        ("Input.Title", "Dashboard Business Intelligence"), ("Input.Slug", "dashboard-bi"),
        ("Input.Description", "Dasbor penjualan."), ("__RequestVerificationToken", token), .. extra,
    ];

    private static List<(string, string)> ProfileForm(string token, params (string Key, string Value)[] extra) =>
    [
        ("Input.Name", "Ibrahim"), ("Input.Nickname", "Baim"), ("Input.Role", "Information Systems Student"),
        ("Input.Location", "Pekanbaru, Indonesia"), ("Input.Tagline", "Tagline."), ("Input.About", "Tentang."),
        ("Input.Email", "baim@contoh.id"), ("__RequestVerificationToken", token), .. extra,
    ];

    private async Task<int> ProjectId() =>
        await App.WithDbAsync(db => db.Projects.Where(p => p.Slug == "dashboard-bi").Select(p => p.Id).SingleAsync());

    private Task<Portofolio.Data.Project> Project(int id) => App.WithDbAsync(db => db.Projects.AsNoTracking().SingleAsync(p => p.Id == id));

    /// <summary>Warna piksel tengah versi tampil: merah atau biru.</summary>
    private async Task<string> CenterColor(Guid? fileId)
    {
        var bytes = await App.WithDbAsync(db => db.Files.Where(f => f.Id == fileId).Select(f => f.Content).SingleAsync());
        using var img = TestImages.Decode(bytes);
        var px = img.GetPixel(img.Width / 2, img.Height / 2);
        return px.Red > px.Blue ? "merah" : "biru";
    }

    private async Task<(HttpClient Browser, string Path)> OpenProject()
    {
        var browser = await App.LoginAsync();
        return (browser, $"/admin/proyek/{await ProjectId()}");
    }

    private static async Task<HttpResponseMessage> Post(HttpClient browser, string path,
        Func<string, List<(string, string)>> form, params (string, string, byte[])[] files)
    {
        var token = Forms.Token(await browser.GetStringAsync(path));
        return await browser.PostAsync(path, Forms.Multipart(form(token), files));
    }

    [Fact]
    public async Task Focus_sent_with_a_new_upload_decides_the_crop()
    {
        var (browser, path) = await OpenProject();

        var res = await Post(browser, path, t => ProjectForm(t, ("ImageFocusX", "0.9"), ("ImageFocusY", "0.5")), ("ImageUpload", "split.png", Split));

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        var p = await Project(await ProjectId());
        Assert.Equal(0.9f, p.ImageFocusX, 3);
        Assert.Equal("biru", await CenterColor(p.ImageFileId));
    }

    [Fact]
    public async Task Changing_focus_without_upload_recrops_from_the_master_and_deletes_the_old_version()
    {
        var (browser, path) = await OpenProject();
        await Post(browser, path, t => ProjectForm(t, ("ImageFocusX", "0.1"), ("ImageFocusY", "0.5")), ("ImageUpload", "split.png", Split));
        var before = await Project(await ProjectId());
        Assert.Equal("merah", await CenterColor(before.ImageFileId));

        await Post(browser, path, t => ProjectForm(t, ("ImageFocusX", "0.9"), ("ImageFocusY", "0.5")));

        var after = await Project(await ProjectId());
        Assert.Equal(before.ImageMasterId, after.ImageMasterId);
        Assert.NotEqual(before.ImageFileId, after.ImageFileId);
        Assert.Equal(0.9f, after.ImageFocusX, 3);
        Assert.Equal("biru", await CenterColor(after.ImageFileId));
        Assert.Equal(2, await App.WithDbAsync(db => db.Files.CountAsync())); // master + versi tampil baru
        Assert.Contains($"src=\"/files/{after.ImageFileId:N}\"", await App.CreateClient().GetStringAsync("/"));
    }

    [Theory]
    [InlineData("0.1", "0.5")] // sama dengan yang tersimpan
    [InlineData("abc", "")]    // tidak bisa dibaca: dianggap tidak berubah
    [InlineData("", "")]       // tanpa JS: field tetap berisi nilai tersimpan, tapi kosong pun aman
    public async Task Unchanged_or_unreadable_focus_keeps_the_current_image(string x, string y)
    {
        var (browser, path) = await OpenProject();
        await Post(browser, path, t => ProjectForm(t, ("ImageFocusX", "0.1"), ("ImageFocusY", "0.5")), ("ImageUpload", "split.png", Split));
        var before = await Project(await ProjectId());

        var res = await Post(browser, path, t => ProjectForm(t, ("ImageFocusX", x), ("ImageFocusY", y)));

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        var after = await Project(await ProjectId());
        Assert.Equal(before.ImageFileId, after.ImageFileId);
        Assert.Equal(0.1f, after.ImageFocusX, 3);
    }

    [Fact]
    public async Task Focus_outside_0_to_1_is_clamped()
    {
        var (browser, path) = await OpenProject();
        await Post(browser, path, t => ProjectForm(t, ("ImageFocusX", "-3"), ("ImageFocusY", "7")), ("ImageUpload", "split.png", Split));

        var p = await Project(await ProjectId());
        Assert.Equal((0f, 1f), (p.ImageFocusX, p.ImageFocusY));
        Assert.Equal("merah", await CenterColor(p.ImageFileId));
    }

    [Fact]
    public async Task Edit_page_offers_the_focus_editor_with_master_and_saved_focus()
    {
        var (browser, path) = await OpenProject();
        var empty = await browser.GetStringAsync(path);
        Assert.Contains("data-image-editor", empty);
        Assert.Contains("data-master=\"\"", empty); // belum ada gambar (Razor tetap mencetak data-* yang null sebagai kosong)

        await Post(browser, path, t => ProjectForm(t, ("ImageFocusX", "0.25"), ("ImageFocusY", "0.75")), ("ImageUpload", "split.png", Split));
        var p = await Project(await ProjectId());
        var html = await browser.GetStringAsync(path);

        Assert.Contains($"data-master=\"/files/{p.ImageMasterId:N}\"", html);
        Assert.Contains("data-ratio=\"1.7778\"", html);
        Assert.Contains("name=\"ImageFocusX\" value=\"0.25\"", html);
        Assert.Contains("name=\"ImageFocusY\" value=\"0.75\"", html);
        Assert.Contains("Hapus latar", html);
        Assert.Contains("/js/image-editor.", html); // nama file diberi sidik jari oleh MapStaticAssets
    }

    [Fact]
    public async Task Invalid_form_with_new_upload_falls_back_to_the_saved_focus()
    {
        var (browser, path) = await OpenProject();
        await Post(browser, path, t => ProjectForm(t, ("ImageFocusX", "0.25"), ("ImageFocusY", "0.5")), ("ImageUpload", "split.png", Split));

        // Fokus 0.9 dipilih untuk gambar baru yang ikut hilang karena form ditolak: jangan tampilkan fokus itu untuk gambar lama.
        var res = await Post(browser, path, t => [.. ProjectForm(t, ("ImageFocusX", "0.9"), ("ImageFocusY", "0.5")).Where(f => f.Item1 != "Input.Description")],
            ("ImageUpload", "split.png", Split));
        var html = await res.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("name=\"ImageFocusX\" value=\"0.25\"", html);
    }

    [Fact]
    public async Task Og_image_focus_can_be_changed_without_upload()
    {
        var browser = await App.LoginAsync();
        await Post(browser, "/admin/profil", t => ProfileForm(t, ("OgFocusX", "0.1"), ("OgFocusY", "0.5")), ("OgUpload", "split.png", Split));
        var before = await App.WithDbAsync(db => db.Profiles.AsNoTracking().SingleAsync());
        Assert.Equal("merah", await CenterColor(before.OgImageFileId));

        await Post(browser, "/admin/profil", t => ProfileForm(t, ("OgFocusX", "0.9"), ("OgFocusY", "0.5")));

        var after = await App.WithDbAsync(db => db.Profiles.AsNoTracking().SingleAsync());
        Assert.Equal(before.OgImageMasterId, after.OgImageMasterId);
        Assert.NotEqual(before.OgImageFileId, after.OgImageFileId);
        Assert.Equal(0.9f, after.OgFocusX, 3);
        Assert.Equal("biru", await CenterColor(after.OgImageFileId));
        Assert.Equal(2, await App.WithDbAsync(db => db.Files.CountAsync()));

        var html = await browser.GetStringAsync("/admin/profil");
        Assert.Contains($"data-master=\"/files/{after.OgImageMasterId:N}\"", html);
        Assert.Contains("data-ratio=\"1.9048\"", html);
    }

    [Fact]
    public async Task Transparent_upload_stays_transparent_on_the_project_card()
    {
        // Hasil "Hapus latar" di browser dikirim sebagai PNG/WebP transparan biasa.
        var (browser, path) = await OpenProject();
        await Post(browser, path, t => ProjectForm(t), ("ImageUpload", "tanpa-latar.png", TestImages.TransparentPng(1600, 900)));

        var p = await Project(await ProjectId());
        var bytes = await App.WithDbAsync(db => db.Files.Where(f => f.Id == p.ImageFileId).Select(f => f.Content).SingleAsync());
        using var img = TestImages.Decode(bytes);
        Assert.Equal(0, img.GetPixel(5, 5).Alpha);
        Assert.Equal(255, img.GetPixel(800, 450).Alpha);
    }

    [Fact]
    public async Task Transparent_profile_photo_stays_transparent()
    {
        // Latar transparan harus tetap transparan supaya foto menyatu dengan tema gelap maupun terang.
        var browser = await App.LoginAsync();
        await Post(browser, "/admin/profil", t => ProfileForm(t), ("PhotoUpload", "tanpa-latar.png", TestImages.TransparentPng(800, 1000)));

        var id = await App.WithDbAsync(db => db.Profiles.Select(p => p.PhotoFileId).SingleAsync());
        var file = await App.WithDbAsync(db => db.Files.AsNoTracking().SingleAsync(f => f.Id == id));
        Assert.Equal("image/webp", file.ContentType);
        using var img = TestImages.Decode(file.Content);
        Assert.Equal((800, 1000), (img.Width, img.Height));
        Assert.Equal(0, img.GetPixel(5, 5).Alpha);
        Assert.Equal(255, img.GetPixel(400, 500).Alpha);
    }
}
