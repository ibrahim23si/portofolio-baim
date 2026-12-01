using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Pages.Admin.Proyek;

public sealed class IndexModel(PortfolioDb db) : PageModel
{
    public sealed record Row(int Id, string Title, string Slug, Guid? ImageFileId, IReadOnlyList<string> Tags, bool HasTodo);

    public IReadOnlyList<Row> Projects { get; private set; } = [];

    [TempData] public string? Flash { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var list = await db.Projects.AsNoTracking().OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(ct);
        Projects = [.. list.Select(p => new Row(p.Id, p.Title, p.Slug, p.ImageFileId, p.Tags,
            p.Description.Contains("TODO") || p.Details.Any(d => d.Contains("TODO"))))];
    }

    /// <summary>Geser proyek satu posisi (dir = "up" / "down").</summary>
    public async Task<IActionResult> OnPostMoveAsync(int id, string dir, CancellationToken ct) =>
        await Ordering.MoveAsync(db, db.Projects, id, dir, ct) ? RedirectToPage() : NotFound();
}
