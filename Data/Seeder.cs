using Microsoft.EntityFrameworkCore;
using Portofolio.Data.Static;

namespace Portofolio.Data;

/// <summary>Migrasi database dan isi data awal saat startup.</summary>
public static class Seeder
{
    /// <summary>Jalankan migrasi yang belum diterapkan, lalu seed jika database masih kosong.</summary>
    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PortfolioDb>();
        await db.Database.MigrateAsync(ct);
        await SeedAsync(db, ct);
    }

    /// <summary>
    /// Mengisi konten awal hanya jika belum ada profil. Idempotent: aman dipanggil berulang kali,
    /// dan tidak pernah menimpa data yang sudah diubah lewat admin.
    /// </summary>
    public static async Task<bool> SeedAsync(PortfolioDb db, CancellationToken ct = default)
    {
        if (await db.Profiles.AnyAsync(ct))
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        var p = SiteContent.Profile;

        db.Profiles.Add(new SiteProfile
        {
            Name = p.Name,
            Nickname = p.Nickname,
            Role = p.Role,
            Location = p.Location,
            Tagline = p.Tagline,
            About = [.. p.About],
            Email = p.Email,
            UpdatedAt = now,
        });

        db.SocialLinks.AddRange(p.Socials.Select((s, i) => new SocialLink { Label = s.Label, Href = s.Href, SortOrder = i }));
        db.SkillGroups.AddRange(SiteContent.Skills.Select((s, i) => new SkillGroup { Name = s.Group, Items = [.. s.Items], SortOrder = i }));
        db.Projects.AddRange(SiteContent.Projects.Select((x, i) => new Project
        {
            Slug = x.Slug,
            Title = x.Title,
            Description = x.Description,
            Tags = [.. x.Tags],
            Details = [.. x.Details ?? []],
            DemoUrl = x.Href,
            RepoUrl = x.Repo,
            // x.Image (placeholder contoh.svg) sengaja tidak di-seed: gambar diupload lewat admin.
            SortOrder = i,
            CreatedAt = now,
            UpdatedAt = now,
        }));
        db.Experiences.AddRange(SiteContent.Experiences.Select((e, i) => new Experience
        {
            Period = e.Period, Title = e.Title, Org = e.Org, Points = [.. e.Points], SortOrder = i,
        }));

        await db.SaveChangesAsync(ct);
        return true;
    }
}
