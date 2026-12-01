using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Pages.Admin.Skill;

public sealed class DeleteModel(PortfolioDb db) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    public SkillGroup Item { get; private set; } = null!;

    [TempData] public string? Flash { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var g = await db.SkillGroups.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (g is null) return NotFound();
        Item = g;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var g = await db.SkillGroups.SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (g is null) return NotFound();

        db.SkillGroups.Remove(g);
        var rest = (await db.SkillGroups.OrderedAsync(ct)).Where(x => x.Id != Id).ToList();
        Ordering.Renumber(rest);
        await db.SaveChangesAsync(ct);

        Flash = $"Grup \"{g.Name}\" dihapus.";
        return RedirectToPage("/Admin/Skill/Index");
    }
}
