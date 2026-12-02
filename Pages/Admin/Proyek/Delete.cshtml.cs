using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;
using Portofolio.Files;

namespace Portofolio.Pages.Admin.Proyek;

/// <summary>Konfirmasi hapus (GET) lalu hapus proyek beserta gambarnya (POST).</summary>
public sealed class DeleteModel(PortfolioDb db, FileStore files) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    public Project Project { get; private set; } = null!;

    [TempData] public string? Flash { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var p = await db.Projects.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (p is null) return NotFound();
        Project = p;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var p = await db.Projects.SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (p is null) return NotFound();

        await files.RemoveAsync(p.ImageFileId, ct);
        await files.RemoveAsync(p.ImageMasterId, ct);
        db.Projects.Remove(p);
        var rest = await db.Projects.Where(x => x.Id != Id).OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct);
        Ordering.Renumber(rest);
        await db.SaveChangesAsync(ct);

        Flash = $"Proyek \"{p.Title}\" dihapus.";
        return RedirectToPage("/Admin/Proyek/Index");
    }
}
