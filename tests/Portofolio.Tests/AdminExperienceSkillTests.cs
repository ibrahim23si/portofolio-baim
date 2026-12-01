using System.Net;
using Microsoft.EntityFrameworkCore;
using Portofolio.Pages.Admin;

namespace Portofolio.Tests;

/// <summary>/admin/pengalaman dan /admin/skill (Task 16).</summary>
public sealed class AdminExperienceSkillTests(PostgresFixture pg) : AppTest(pg)
{
    private async Task<(HttpClient Browser, string Token)> Open(string path)
    {
        var browser = await App.LoginAsync();
        return (browser, Forms.Token(await browser.GetStringAsync(path)));
    }

    private Task<List<string>> ExperienceTitles() =>
        App.WithDbAsync(db => db.Experiences.OrderBy(x => x.SortOrder).Select(x => x.Title).ToListAsync());

    private Task<List<string>> SkillNames() =>
        App.WithDbAsync(db => db.SkillGroups.OrderBy(x => x.SortOrder).Select(x => x.Name).ToListAsync());

    private static int Pos(string html, string text) => html.IndexOf(text, StringComparison.Ordinal);

    [Theory]
    [InlineData("/admin/pengalaman")]
    [InlineData("/admin/pengalaman/baru")]
    [InlineData("/admin/skill")]
    [InlineData("/admin/skill/baru")]
    public async Task Pages_require_login(string path)
    {
        using var anon = App.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await anon.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task New_experience_goes_first_with_points_cleaned_up()
    {
        var (browser, token) = await Open("/admin/pengalaman/baru");
        var res = await browser.PostAsync("/admin/pengalaman/baru", Forms.Encoded(
            ("Input.Title", "Web Developer Intern"), ("Input.Org", "PT Contoh Digital"), ("Input.Period", "Jul – Des 2026"),
            ("Input.Points", "- Membangun dashboard penjualan\n\n• Mempercepat halaman 2x\n   \n* Menulis test otomatis"),
            ("__RequestVerificationToken", token)));

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal(["Web Developer Intern", "Founder", "International Trading"], await ExperienceTitles());
        var points = await App.WithDbAsync(db => db.Experiences.Where(x => x.Title == "Web Developer Intern").Select(x => x.Points).SingleAsync());
        Assert.Equal(["Membangun dashboard penjualan", "Mempercepat halaman 2x", "Menulis test otomatis"], points);

        var home = await App.CreateClient().GetStringAsync("/");
        Assert.True(Pos(home, "Web Developer Intern") < Pos(home, "Founder <span"));
        Assert.Contains("<li>Mempercepat halaman 2x</li>", home);
        Assert.Contains("ditambahkan di urutan pertama", await browser.GetStringAsync("/admin/pengalaman"));
    }

    [Fact]
    public async Task Experience_validation_and_edit()
    {
        var (browser, token) = await Open("/admin/pengalaman/baru");
        var res = await browser.PostAsync("/admin/pengalaman/baru", Forms.Encoded(
            ("Input.Title", ""), ("Input.Org", ""), ("Input.Period", "2026"), ("Input.Points", ""), ("__RequestVerificationToken", token)));
        var html = await res.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Jabatan / peran wajib diisi.", html);
        Assert.Contains("Organisasi / tempat wajib diisi.", html);
        Assert.Contains("value=\"2026\"", html);
        Assert.Equal(2, (await ExperienceTitles()).Count);

        var id = await App.WithDbAsync(db => db.Experiences.Where(x => x.Title == "Founder").Select(x => x.Id).SingleAsync());
        var path = $"/admin/pengalaman/{id}";
        Assert.Contains("value=\"20XX &#x2013; sekarang\"", await browser.GetStringAsync(path));
        token = Forms.Token(await browser.GetStringAsync(path));
        await browser.PostAsync(path, Forms.Encoded(
            ("Input.Title", "Founder & CEO"), ("Input.Org", "Usaha Produk Lokal"), ("Input.Period", "2021 – sekarang"),
            ("Input.Points", "Omzet naik 40%"), ("__RequestVerificationToken", token)));

        Assert.Equal(["Founder & CEO", "International Trading"], await ExperienceTitles()); // urutan tetap
        Assert.Contains("2021 &#x2013; sekarang", await App.CreateClient().GetStringAsync("/"));
    }

    [Fact]
    public async Task Experience_move_and_delete()
    {
        var id = await App.WithDbAsync(db => db.Experiences.Where(x => x.Title == "International Trading").Select(x => x.Id).SingleAsync());
        var (browser, token) = await Open("/admin/pengalaman");

        await browser.PostAsync($"/admin/pengalaman?handler=Move&id={id}&dir=up", Forms.Encoded(("__RequestVerificationToken", token)));
        Assert.Equal(["International Trading", "Founder"], await ExperienceTitles());

        var confirm = await browser.GetStringAsync($"/admin/pengalaman/{id}/hapus");
        Assert.Contains("Ya, hapus", confirm);
        await browser.PostAsync($"/admin/pengalaman/{id}/hapus", Forms.Encoded(("__RequestVerificationToken", Forms.Token(confirm))));
        Assert.Equal(["Founder"], await ExperienceTitles());
        Assert.Equal(0, await App.WithDbAsync(db => db.Experiences.Select(x => x.SortOrder).SingleAsync()));
        Assert.DoesNotContain("International Trading", await App.CreateClient().GetStringAsync("/"));
    }

    [Fact]
    public async Task New_skill_group_goes_last_and_keeps_csharp()
    {
        var (browser, token) = await Open("/admin/skill/baru");
        var res = await browser.PostAsync("/admin/skill/baru", Forms.Encoded(
            ("Input.Name", "Backend"), ("Input.Items", "C#, ASP.NET Core, PostgreSQL, c#, , EF Core"), ("__RequestVerificationToken", token)));

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal("Backend", (await SkillNames())[^1]);
        var items = await App.WithDbAsync(db => db.SkillGroups.Where(x => x.Name == "Backend").Select(x => x.Items).SingleAsync());
        Assert.Equal(["C#", "ASP.NET Core", "PostgreSQL", "EF Core"], items);
        Assert.Contains(">C#<", await App.CreateClient().GetStringAsync("/"));
    }

    [Fact]
    public async Task Skill_validation_edit_move_and_delete()
    {
        var (browser, token) = await Open("/admin/skill/baru");
        var html = await (await browser.PostAsync("/admin/skill/baru", Forms.Encoded(
            ("Input.Name", "Kosong"), ("Input.Items", " , ,"), ("__RequestVerificationToken", token)))).Content.ReadAsStringAsync();
        Assert.Contains("Isi minimal satu skill.", html);
        Assert.Equal(5, (await SkillNames()).Count);

        var tools = await App.WithDbAsync(db => db.SkillGroups.Where(x => x.Name == "Tools").Select(x => x.Id).SingleAsync());
        token = Forms.Token(await browser.GetStringAsync($"/admin/skill/{tools}"));
        await browser.PostAsync($"/admin/skill/{tools}", Forms.Encoded(
            ("Input.Name", "Tools & AI"), ("Input.Items", "Claude Code, Git, Docker"), ("__RequestVerificationToken", token)));

        token = Forms.Token(await browser.GetStringAsync("/admin/skill"));
        await browser.PostAsync($"/admin/skill?handler=Move&id={tools}&dir=up", Forms.Encoded(("__RequestVerificationToken", token)));
        Assert.Equal(["Web", "Mobile", "Data & AI", "Tools & AI", "Quality & Governance"], await SkillNames());

        var confirm = await browser.GetStringAsync($"/admin/skill/{tools}/hapus");
        await browser.PostAsync($"/admin/skill/{tools}/hapus", Forms.Encoded(("__RequestVerificationToken", Forms.Token(confirm))));
        Assert.Equal(["Web", "Mobile", "Data & AI", "Quality & Governance"], await SkillNames());
        Assert.DoesNotContain("Docker", await App.CreateClient().GetStringAsync("/"));
    }

    [Fact]
    public async Task Unknown_ids_are_404_and_posts_need_antiforgery()
    {
        var browser = await App.LoginAsync();
        foreach (var path in new[] { "/admin/pengalaman/99999", "/admin/pengalaman/99999/hapus", "/admin/skill/99999", "/admin/skill/99999/hapus" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync(path)).StatusCode);
        }

        var exp = await App.WithDbAsync(db => db.Experiences.Select(x => x.Id).FirstAsync());
        var skill = await App.WithDbAsync(db => db.SkillGroups.Select(x => x.Id).FirstAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync($"/admin/pengalaman/{exp}/hapus", Forms.Encoded())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync($"/admin/skill/{skill}/hapus", Forms.Encoded())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync($"/admin/skill?handler=Move&id={skill}&dir=down", Forms.Encoded())).StatusCode);
        Assert.Equal(2, (await ExperienceTitles()).Count);
        Assert.Equal(5, (await SkillNames()).Count);
    }

    [Theory]
    [InlineData("- satu\n• dua\n* tiga\n– empat\n\n   lima  ", new[] { "satu", "dua", "tiga", "empat", "lima" })]
    [InlineData("tanpa-tanda-depan", new[] { "tanpa-tanda-depan" })]
    [InlineData("-5% biaya", new[] { "-5% biaya" })] // tanda minus tanpa spasi bukan bullet
    public void Points_split_per_line_without_bullets(string text, string[] expected) =>
        Assert.Equal(expected, AdminText.SplitLines(text));
}
