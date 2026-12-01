using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Pages.Admin.Pengalaman;

public sealed class DeleteModel(PortfolioDb db) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    public Experience Item { get; private set; } = null!;

    [TempData] public string? Flash { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var e = await db.Experiences.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (e is null) return NotFound();
        Item = e;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var e = await db.Experiences.SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (e is null) return NotFound();

        db.Experiences.Remove(e);
        var rest = (await db.Experiences.OrderedAsync(ct)).Where(x => x.Id != Id).ToList();
        Ordering.Renumber(rest);
        await db.SaveChangesAsync(ct);

        Flash = $"\"{e.Title}\" dihapus.";
        return RedirectToPage("/Admin/Pengalaman/Index");
    }
}
