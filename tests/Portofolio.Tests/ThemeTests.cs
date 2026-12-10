using System.Net;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Tests;

/// <summary>Tema gelap/terang: default dari /admin/tampilan, tombol tema untuk pengunjung.</summary>
public sealed class ThemeTests(PostgresFixture pg) : AppTest(pg)
{
    [Fact]
    public async Task Default_is_dark_and_pages_have_the_head_script_and_an_accessible_toggle()
    {
        using var client = App.CreateClient();
        var home = await client.GetStringAsync("/");
        Assert.Contains("<html lang=\"id\" data-theme-default=\"dark\" data-theme=\"dark\">", home);
        // Skrip tema inline ada di <head>, sebelum stylesheet (tanpa kedip).
        var script = home.IndexOf("localStorage.getItem(\"theme\")", StringComparison.Ordinal);
        Assert.InRange(script, 0, home.IndexOf("/css/site.", StringComparison.Ordinal));
        Assert.Contains("data-theme-toggle aria-label=\"Ganti tema\"", home);
        Assert.Contains("src=\"/js/theme.", home);

        var notFound = await client.GetAsync("/tidak-ada");
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.Contains("data-theme-default=\"dark\"", await notFound.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Admin_choice_is_saved_and_applies_to_public_and_admin_pages()
    {
        using var anon = App.CreateBrowser();
        Assert.Equal(HttpStatusCode.Redirect, (await anon.GetAsync("/admin/tampilan")).StatusCode);

        var browser = await App.LoginAsync();
        var form = await browser.GetStringAsync("/admin/tampilan");
        Assert.Contains("value=\"dark\" checked=\"checked\"", form);

        var res = await browser.PostAsync("/admin/tampilan", Forms.Encoded(
            ("Theme", "light"), ("__RequestVerificationToken", Forms.Token(form))));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Equal(SiteTheme.Light, await App.WithDbAsync(async db => (await db.Profiles.SingleAsync()).Theme));

        Assert.Contains("data-theme-default=\"light\" data-theme=\"light\"", await App.CreateClient().GetStringAsync("/"));
        form = await browser.GetStringAsync("/admin/tampilan");
        Assert.Contains("data-theme-default=\"light\" data-theme=\"light\"", form);
        Assert.Contains("Tampilan tersimpan", form);
        Assert.Contains("data-theme-toggle", form);

        // "Ikuti perangkat": server tidak memasang data-theme, skrip di <head> yang memilih.
        await browser.PostAsync("/admin/tampilan", Forms.Encoded(
            ("Theme", "system"), ("__RequestVerificationToken", Forms.Token(form))));
        var home = await App.CreateClient().GetStringAsync("/");
        Assert.Contains("<html lang=\"id\" data-theme-default=\"system\">", home);
    }

    [Theory]
    [InlineData("biru")]
    [InlineData("")]
    public async Task Unknown_theme_is_rejected(string value)
    {
        var browser = await App.LoginAsync();
        var form = await browser.GetStringAsync("/admin/tampilan");
        var res = await browser.PostAsync("/admin/tampilan", Forms.Encoded(
            ("Theme", value), ("__RequestVerificationToken", Forms.Token(form))));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Pilih salah satu tema.", await res.Content.ReadAsStringAsync());
        Assert.Equal(SiteTheme.Dark, await App.WithDbAsync(async db => (await db.Profiles.SingleAsync()).Theme));
    }
}
