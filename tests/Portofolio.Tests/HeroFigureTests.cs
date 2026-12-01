using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Tests;

/// <summary>Beranda mengirim jumlah dan daftar proyek ke figur laci (Task 11b).</summary>
public sealed partial class HeroFigureTests(PostgresFixture pg) : AppTest(pg)
{
    private sealed record Card(string Slug, string Title);

    [Fact]
    public async Task Figure_gets_one_card_per_project_in_admin_order()
    {
        var (count, cards) = await Figure();

        Assert.Equal(3, count);
        Assert.Equal(["koperasi-merah-putih", "aplikasi-kotlin", "dashboard-bi"], cards.Select(c => c.Slug));
        Assert.Equal("Proyek Koperasi Desa Merah Putih", cards[0].Title);
    }

    [Fact]
    public async Task No_projects_still_draws_one_card()
    {
        await App.WithDbAsync(async db => { db.Projects.RemoveRange(db.Projects); await db.SaveChangesAsync(); });

        var (count, cards) = await Figure();

        Assert.Equal(1, count);
        Assert.Empty(cards);
    }

    [Fact]
    public async Task More_than_twelve_projects_are_capped_at_twelve_cards()
    {
        await App.WithDbAsync(async db =>
        {
            var now = DateTimeOffset.UtcNow;
            for (var i = 0; i < 12; i++)
            {
                db.Projects.Add(new Project { Slug = $"ekstra-{i}", Title = $"Ekstra {i}", Description = "x", SortOrder = 100 + i, CreatedAt = now, UpdatedAt = now });
            }
            await db.SaveChangesAsync();
        });

        var (count, cards) = await Figure();

        Assert.Equal(12, count);
        Assert.Equal(12, cards.Count);
        Assert.Equal("koperasi-merah-putih", cards[0].Slug);
        Assert.Equal("ekstra-8", cards[^1].Slug);
    }

    [Fact]
    public async Task Titles_with_quotes_and_markup_are_safe_in_the_attribute()
    {
        const string title = "Proyek \"Baru\" <b>&</b> 'kutip'";
        await App.WithDbAsync(async db =>
        {
            (await db.Projects.SingleAsync(p => p.Slug == "dashboard-bi")).Title = title;
            await db.SaveChangesAsync();
        });

        var html = await GetHome();
        var (_, cards) = Parse(html);

        Assert.Equal(title, cards[2].Title);
        Assert.DoesNotContain("<b>&</b>", html);
    }

    private async Task<string> GetHome()
    {
        using var client = App.CreateClient();
        var res = await client.GetAsync("/");
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadAsStringAsync();
    }

    private async Task<(int Count, List<Card> Cards)> Figure() => Parse(await GetHome());

    private static (int, List<Card>) Parse(string html)
    {
        var m = StageRegex().Match(html);
        Assert.True(m.Success, "Stage #hero-figure dengan data-cards dan data-projects tidak ditemukan.");
        var json = WebUtility.HtmlDecode(m.Groups["projects"].Value);
        var cards = JsonSerializer.Deserialize<List<Card>>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        return (int.Parse(m.Groups["cards"].Value), cards);
    }

    [GeneratedRegex("""id="hero-figure"[^>]*data-cards="(?<cards>\d+)"\s+data-projects="(?<projects>[^"]*)""")]
    private static partial Regex StageRegex();
}
