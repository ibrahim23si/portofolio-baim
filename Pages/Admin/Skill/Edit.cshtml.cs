using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;

namespace Portofolio.Pages.Admin.Skill;

/// <summary>Tambah (/admin/skill/baru) dan ubah (/admin/skill/{id}) grup skill.</summary>
public sealed class EditModel(PortfolioDb db) : PageModel
{
    public const int MaxItems = 20;

    public sealed class SkillInput
    {
        [Required(ErrorMessage = "Nama grup wajib diisi.")]
        [StringLength(100, ErrorMessage = "Nama grup maksimal {1} karakter.")]
        [Display(Name = "Nama grup")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Isi minimal satu skill.")]
        [StringLength(2000, ErrorMessage = "Daftar skill terlalu panjang.")]
        [Display(Name = "Skill")]
        public string Items { get; set; } = "";
    }

    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public SkillInput Input { get; set; } = new();
    public bool IsNew => Id is null;

    [TempData] public string? Flash { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (IsNew) return Page();
        var g = await db.SkillGroups.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (g is null) return NotFound();
        Input = new SkillInput { Name = g.Name, Items = string.Join(", ", g.Items) };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        SkillGroup? group = null;
        if (!IsNew)
        {
            group = await db.SkillGroups.SingleOrDefaultAsync(x => x.Id == Id, ct);
            if (group is null) return NotFound();
        }

        var items = AdminText.SplitList(Input.Items);
        if (ModelState.GetFieldValidationState("Input.Items") != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
        {
            if (items.Count == 0) ModelState.AddModelError("Input.Items", "Isi minimal satu skill.");
            if (items.Count > MaxItems) ModelState.AddModelError("Input.Items", $"Maksimal {MaxItems} skill per grup.");
            if (items.Any(i => i.Length > 40)) ModelState.AddModelError("Input.Items", "Satu skill maksimal 40 karakter.");
        }
        if (!ModelState.IsValid) return Page();

        if (group is null)
        {
            // Grup baru masuk paling bawah (skill tidak berurutan waktu).
            group = new SkillGroup { SortOrder = (await db.SkillGroups.MaxAsync(x => (int?)x.SortOrder, ct) ?? -1) + 1 };
            db.SkillGroups.Add(group);
        }

        group.Name = Input.Name.Trim();
        group.Items = items;
        await db.SaveChangesAsync(ct);

        Flash = IsNew ? $"Grup \"{group.Name}\" ditambahkan." : $"Grup \"{group.Name}\" tersimpan.";
        return RedirectToPage("/Admin/Skill/Index");
    }
}
