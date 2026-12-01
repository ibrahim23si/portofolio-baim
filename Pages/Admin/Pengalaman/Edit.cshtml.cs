using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Pages.Admin.Pengalaman;

/// <summary>Tambah (/admin/pengalaman/baru) dan ubah (/admin/pengalaman/{id}) pengalaman.</summary>
public sealed class EditModel(PortfolioDb db) : PageModel
{
    public const int MaxPoints = 10;

    public sealed class ExperienceInput
    {
        [Required(ErrorMessage = "Periode wajib diisi.")]
        [StringLength(100, ErrorMessage = "Periode maksimal {1} karakter.")]
        [Display(Name = "Periode")]
        public string Period { get; set; } = "";

        [Required(ErrorMessage = "Jabatan / peran wajib diisi.")]
        [StringLength(200, ErrorMessage = "Jabatan maksimal {1} karakter.")]
        [Display(Name = "Jabatan / peran")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Organisasi / tempat wajib diisi.")]
        [StringLength(200, ErrorMessage = "Organisasi maksimal {1} karakter.")]
        [Display(Name = "Organisasi / tempat")]
        public string Org { get; set; } = "";

        [StringLength(6000, ErrorMessage = "Poin terlalu panjang.")]
        [Display(Name = "Capaian / tugas")]
        public string? Points { get; set; }
    }

    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public ExperienceInput Input { get; set; } = new();
    public bool IsNew => Id is null;

    [TempData] public string? Flash { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (IsNew) return Page();
        var e = await db.Experiences.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (e is null) return NotFound();
        Input = new ExperienceInput { Period = e.Period, Title = e.Title, Org = e.Org, Points = string.Join("\n", e.Points) };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        Experience? item = null;
        if (!IsNew)
        {
            item = await db.Experiences.SingleOrDefaultAsync(x => x.Id == Id, ct);
            if (item is null) return NotFound();
        }

        var points = AdminText.SplitLines(Input.Points);
        if (points.Count > MaxPoints) ModelState.AddModelError("Input.Points", $"Maksimal {MaxPoints} poin.");
        if (points.Any(p => p.Length > 500)) ModelState.AddModelError("Input.Points", "Satu poin maksimal 500 karakter.");
        if (!ModelState.IsValid) return Page();

        if (item is null)
        {
            // Pengalaman baru masuk paling atas (biasanya yang terbaru).
            var ordered = await db.Experiences.OrderedAsync(ct);
            item = new Experience();
            ordered.Insert(0, item);
            Ordering.Renumber(ordered);
            db.Experiences.Add(item);
        }

        item.Period = Input.Period.Trim();
        item.Title = Input.Title.Trim();
        item.Org = Input.Org.Trim();
        item.Points = points;
        await db.SaveChangesAsync(ct);

        Flash = IsNew ? $"\"{item.Title}\" ditambahkan di urutan pertama." : $"\"{item.Title}\" tersimpan.";
        return RedirectToPage("/Admin/Pengalaman/Index");
    }
}
