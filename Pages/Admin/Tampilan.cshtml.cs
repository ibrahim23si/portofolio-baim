using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Pages.Admin;

/// <summary>/admin/tampilan: tema bawaan situs untuk pengunjung yang belum memilih sendiri.</summary>
public sealed class TampilanModel(PortfolioDb db, TimeProvider clock) : PageModel
{
    public sealed record Option(string Value, string Label, string Description);

    public static readonly IReadOnlyList<Option> Options =
    [
        new(SiteTheme.Dark, "Gelap", "Latar gelap, teks terang."),
        new(SiteTheme.Light, "Terang", "Latar terang, teks gelap."),
        new(SiteTheme.System, "Ikuti perangkat", "Gelap atau terang mengikuti pengaturan HP/laptop pengunjung."),
    ];

    [BindProperty] public string? Theme { get; set; }

    [TempData] public string? Flash { get; set; }

    public async Task OnGetAsync(CancellationToken ct) =>
        Theme = await db.Profiles.AsNoTracking().Select(p => p.Theme).SingleAsync(ct);

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!SiteTheme.IsValid(Theme))
        {
            ModelState.AddModelError(nameof(Theme), "Pilih salah satu tema.");
            return Page();
        }
        var profile = await db.Profiles.SingleAsync(ct);
        profile.Theme = Theme!;
        profile.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        Flash = "Tampilan tersimpan. Berlaku untuk pengunjung yang belum memilih tema sendiri.";
        return RedirectToPage();
    }
}
