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
        await SeedAsync(db, ct);
    }

    /// <summary>
    /// Mengisi konten awal (<see cref="SeedData"/>) hanya jika belum ada profil. Idempotent: aman dipanggil
    /// berulang kali, dan tidak pernah menimpa data yang sudah diubah lewat admin.
    /// </summary>
    public static async Task<bool> SeedAsync(PortfolioDb db, CancellationToken ct = default)
    {
        if (await db.Profiles.AnyAsync(ct))
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        db.Profiles.Add(SeedData.Profile(now));
        db.SocialLinks.AddRange(SeedData.Socials());
        db.SkillGroups.AddRange(SeedData.Skills());
        db.Projects.AddRange(SeedData.Projects(now));
        db.Experiences.AddRange(SeedData.Experiences());

        await db.SaveChangesAsync(ct);
        return true;
    }
}
