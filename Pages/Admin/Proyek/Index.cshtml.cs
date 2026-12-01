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
    public async Task<IActionResult> OnPostMoveAsync(int id, string dir, CancellationToken ct)
    {
        var list = await db.Projects.OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(ct);
        var i = list.FindIndex(p => p.Id == id);
        var j = dir == "up" ? i - 1 : i + 1;
        if (i < 0)
        {
            return NotFound();
        }
        if (j >= 0 && j < list.Count)
        {
            (list[i], list[j]) = (list[j], list[i]);
            ProjectOrder.Renumber(list);
            await db.SaveChangesAsync(ct);
        }
        return RedirectToPage();
    }
}

/// <summary>Urutan proyek selalu 0..n-1 tanpa celah, sesuai urutan daftar.</summary>
public static class ProjectOrder
{
    public static void Renumber(IList<Project> ordered)
    {
        for (var k = 0; k < ordered.Count; k++)
        {
            ordered[k].SortOrder = k;
        }
    }
}
