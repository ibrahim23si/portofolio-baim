using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Tests;

public sealed class DatabaseTests(PostgresFixture pg) : AppTest(pg)
{
    [Fact]
    public async Task Startup_migrates_and_seeds_empty_database()
    {
        var counts = await App.WithDbAsync(async db => new
        {
            Profiles = await db.Profiles.CountAsync(),
            Socials = await db.SocialLinks.CountAsync(),
            Skills = await db.SkillGroups.CountAsync(),
            Projects = await db.Projects.CountAsync(),
            Experiences = await db.Experiences.CountAsync(),
            Files = await db.Files.CountAsync(),
        });

        Assert.Equal(new { Profiles = 1, Socials = 3, Skills = 5, Projects = 3, Experiences = 2, Files = 0 }, counts);
    }

    [Fact]
    public async Task Seed_keeps_content_and_order()
    {
        var (profile, slugs) = await App.WithDbAsync(async db => (
            await db.Profiles.SingleAsync(),
            await db.Projects.OrderBy(p => p.SortOrder).Select(p => p.Slug).ToListAsync()));

        Assert.Equal(SiteProfile.SingletonId, profile.Id);
        Assert.Equal("Ibrahim", profile.Name);
        Assert.Equal("Baim", profile.Nickname);
        Assert.Equal(2, profile.About.Count);
        Assert.Equal(["koperasi-merah-putih", "aplikasi-kotlin", "dashboard-bi"], slugs);
    }

    [Fact]
    public async Task Seed_is_idempotent_and_never_overwrites_admin_changes()
    {
        await App.WithDbAsync(async db =>
        {
            var profile = await db.Profiles.SingleAsync();
            profile.Email = "baru@contoh.com";
            await db.SaveChangesAsync();
        });

        var seededAgain = await App.WithDbAsync(db => Seeder.SeedAsync(db));
        var (email, projects) = await App.WithDbAsync(async db => (
            (await db.Profiles.SingleAsync()).Email,
            await db.Projects.CountAsync()));

        Assert.False(seededAgain);
        Assert.Equal("baru@contoh.com", email);
        Assert.Equal(3, projects);
    }

    [Fact]
    public async Task Duplicate_project_slug_is_rejected_by_database()
    {
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => App.WithDbAsync(async db =>
        {
            db.Projects.Add(new Project { Slug = "dashboard-bi", Title = "Duplikat", Description = "x" });
            await db.SaveChangesAsync();
        }));

        Assert.Contains("IX_projects_Slug", ex.InnerException?.Message);
    }

    [Fact]
    public async Task Second_profile_row_is_rejected_by_database()
    {
        await Assert.ThrowsAsync<DbUpdateException>(() => App.WithDbAsync(async db =>
        {
            db.Profiles.Add(new SiteProfile { Id = 2, Name = "x" });
            await db.SaveChangesAsync();
        }));
    }

    [Fact]
    public async Task Home_page_still_renders()
    {
        using var client = App.CreateClient();
        var html = await client.GetStringAsync("/");
        Assert.Contains("Ibrahim", html);
    }
}
