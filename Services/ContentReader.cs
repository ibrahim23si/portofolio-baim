using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Services;

/// <summary>Semua konten beranda, dimuat sekaligus.</summary>
public sealed record HomeContent(
    SiteProfile Profile,
    IReadOnlyList<SocialLink> Socials,
    IReadOnlyList<SkillGroup> Skills,
    IReadOnlyList<Project> Projects,
    IReadOnlyList<Experience> Experiences);

/// <summary>
/// Membaca konten untuk halaman publik (read-only, tanpa tracking). Scoped: profil di-cache per request,
/// jadi layout, navbar, footer, dan halaman berbagi satu query.
/// </summary>
public sealed class ContentReader(PortfolioDb db, ILogger<ContentReader> logger)
{
    private SiteProfile? _profile;

    public async Task<SiteProfile> GetProfileAsync(CancellationToken ct = default) =>
        _profile ??= await db.Profiles.AsNoTracking().SingleAsync(ct);

    /// <summary>
    /// Untuk layout, navbar, dan footer: null jika database tidak bisa dibaca, supaya halaman Error/404
    /// tetap bisa tampil saat database bermasalah.
    /// </summary>
    public async Task<SiteProfile?> TryGetProfileAsync(CancellationToken ct = default)
    {
        try
        {
            return await GetProfileAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Profil tidak bisa dibaca dari database.");
            return null;
        }
    }

    public async Task<HomeContent> GetHomeAsync(CancellationToken ct = default) => new(
        await GetProfileAsync(ct),
        await db.SocialLinks.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct),
        await db.SkillGroups.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct),
        await GetProjectsAsync(ct),
        await db.Experiences.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct));

    public Task<List<Project>> GetProjectsAsync(CancellationToken ct = default) =>
        db.Projects.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct);

    /// <summary>Proyek dengan slug persis ini (peka huruf besar-kecil), atau null.</summary>
    public Task<Project?> FindProjectAsync(string slug, CancellationToken ct = default) =>
        db.Projects.AsNoTracking().SingleOrDefaultAsync(x => x.Slug == slug, ct);
}
