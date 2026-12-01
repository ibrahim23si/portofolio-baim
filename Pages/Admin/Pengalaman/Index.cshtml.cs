using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Pages.Admin.Pengalaman;

public sealed class IndexModel(PortfolioDb db) : PageModel
{
    public IReadOnlyList<Experience> Items { get; private set; } = [];

    [TempData] public string? Flash { get; set; }

    public async Task OnGetAsync(CancellationToken ct) =>
        Items = await db.Experiences.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct);

    public async Task<IActionResult> OnPostMoveAsync(int id, string dir, CancellationToken ct) =>
        await Ordering.MoveAsync(db, db.Experiences, id, dir, ct) ? RedirectToPage() : NotFound();
}
