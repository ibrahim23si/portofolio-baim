using Microsoft.EntityFrameworkCore;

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
        var content = scope.ServiceProvider.GetService<ISeedContent>() ?? new SeedData();
        await SeedAsync(db, content, ct);
    }

    /// <summary>
    /// Mengisi konten awal (default <see cref="SeedData"/>) hanya jika belum ada profil. Idempotent: aman dipanggil
    /// berulang kali, dan tidak pernah menimpa data yang sudah diubah lewat admin.
    /// </summary>
    public static async Task<bool> SeedAsync(PortfolioDb db, ISeedContent? content = null, CancellationToken ct = default)
    {
        content ??= new SeedData();
        if (await db.Profiles.AnyAsync(ct))
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        db.Profiles.Add(content.Profile(now));
        db.SocialLinks.AddRange(content.Socials());
        db.SkillGroups.AddRange(content.Skills());
        db.Projects.AddRange(content.Projects(now));
        db.Experiences.AddRange(content.Experiences());

        await db.SaveChangesAsync(ct);
        return true;
    }
}
