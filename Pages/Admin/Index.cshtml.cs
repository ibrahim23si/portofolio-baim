using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Pages.Admin;

public sealed class IndexModel(PortfolioDb db) : PageModel
{
    public sealed record Summary(string Label, int Count, string Unit);

    public IReadOnlyList<Summary> Items { get; private set; } = [];
    public DateTimeOffset ProfileUpdatedAt { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        Items =
        [
            new("Proyek", await db.Projects.CountAsync(ct), "proyek"),
            new("Pengalaman", await db.Experiences.CountAsync(ct), "entri"),
            new("Skill", await db.SkillGroups.CountAsync(ct), "grup"),
            new("Link sosial", await db.SocialLinks.CountAsync(ct), "link"),
        ];
        ProfileUpdatedAt = await db.Profiles.Select(p => p.UpdatedAt).SingleAsync(ct);
    }
}
