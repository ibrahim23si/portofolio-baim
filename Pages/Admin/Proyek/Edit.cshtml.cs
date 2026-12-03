using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Portofolio.Data;
using Portofolio.Files;

namespace Portofolio.Pages.Admin.Proyek;

/// <summary>Tambah (/admin/proyek/baru) dan ubah (/admin/proyek/{id}) proyek.</summary>
public sealed class EditModel(PortfolioDb db, FileStore files, TimeProvider clock) : PageModel
{
    public const int MaxTags = 10;
    public const int MaxDetails = 20;

    public sealed class ProjectInput
    {
        [Required(ErrorMessage = "Judul wajib diisi.")]
        [StringLength(200, ErrorMessage = "Judul maksimal {1} karakter.")]
        [Display(Name = "Judul")]
        public string Title { get; set; } = "";

        [StringLength(100, ErrorMessage = "Slug maksimal {1} karakter.")]
        [Display(Name = "Slug (alamat halaman)")]
        public string? Slug { get; set; }

        [Required(ErrorMessage = "Ringkasan wajib diisi.")]
        [StringLength(500, ErrorMessage = "Ringkasan maksimal {1} karakter.")]
        [Display(Name = "Ringkasan")]
        public string Description { get; set; } = "";

        [StringLength(30000, ErrorMessage = "Detail terlalu panjang.")]
        [Display(Name = "Detail")]
        public string? Details { get; set; }

        [StringLength(500, ErrorMessage = "Tag terlalu panjang.")]
        [Display(Name = "Tag")]
        public string? Tags { get; set; }

        [StringLength(500, ErrorMessage = "URL maksimal {1} karakter.")]
        [Display(Name = "Link demo")]
        public string? DemoUrl { get; set; }

        [StringLength(500, ErrorMessage = "URL maksimal {1} karakter.")]
        [Display(Name = "Link repo / kode")]
        public string? RepoUrl { get; set; }
    }

    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public ProjectInput Input { get; set; } = new();
    [BindProperty] public IFormFile? ImageUpload { get; set; }
    [BindProperty] public bool RemoveImage { get; set; }
    /// <summary>Titik fokus gambar (teks "0.25"); diisi editor gambar, atau nilai tersimpan tanpa JS.</summary>
    [BindProperty] public string? ImageFocusX { get; set; }
    [BindProperty] public string? ImageFocusY { get; set; }

    public bool IsNew => Id is null;
    public ImageSlot CurrentImage { get; private set; } = ImageSlot.Empty;

    /// <summary>Model untuk partial _ImageField.</summary>
    public ImageField ImageField => new(
        "Image", "Gambar proyek", ImageUsage.ProjectCard, CurrentImage, ImageFocusX, ImageFocusY, RemoveImage,
        "Hapus gambar", "Belum ada gambar; kartu proyek tampil tanpa gambar.", null,
        $"Tangkapan layar atau foto proyek. Otomatis dipotong ke 16:9 (1600×900) dan dikompres; data lokasi (GPS) di foto dibuang. {FileStore.Describe(FileKind.Image)}.");
    public string? SavedSlug { get; private set; }

    [TempData] public string? Flash { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (IsNew)
        {
            return Page();
        }
        var p = await db.Projects.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Id, ct);
        if (p is null)
        {
            return NotFound();
        }

        Input = new ProjectInput
        {
            Title = p.Title, Slug = p.Slug, Description = p.Description,
            Details = string.Join("\n\n", p.Details), Tags = string.Join(", ", p.Tags),
            DemoUrl = p.DemoUrl, RepoUrl = p.RepoUrl,
        };
        SetCurrentImage(p, resetFocus: true);
        SavedSlug = p.Slug;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        Project? project = null;
        if (!IsNew)
        {
            project = await db.Projects.SingleOrDefaultAsync(x => x.Id == Id, ct);
            if (project is null)
            {
                return NotFound();
            }
            SetCurrentImage(project, resetFocus: false);
            SavedSlug = project.Slug;
        }

        var details = AdminText.SplitParagraphs(Input.Details);
        if (details.Count > MaxDetails) ModelState.AddModelError("Input.Details", $"Maksimal {MaxDetails} paragraf.");
        if (details.Any(d => d.Length > 3000)) ModelState.AddModelError("Input.Details", "Satu paragraf maksimal 3000 karakter.");

        var tags = AdminText.SplitTags(Input.Tags);
        if (tags.Count > MaxTags) ModelState.AddModelError("Input.Tags", $"Maksimal {MaxTags} tag.");
        if (tags.Any(t => t.Length > 30)) ModelState.AddModelError("Input.Tags", "Satu tag maksimal 30 karakter.");

        foreach (var (field, value) in new[] { ("DemoUrl", Input.DemoUrl), ("RepoUrl", Input.RepoUrl) })
        {
            if (!string.IsNullOrWhiteSpace(value) && !AdminText.IsHttpUrl(value))
            {
                ModelState.AddModelError($"Input.{field}", "URL harus diawali https:// atau http://.");
            }
        }

        var slug = await ResolveSlugAsync(project?.Id, ct);

        var image = await files.UpdateImageAsync(CurrentImage, ImageUpload, RemoveImage,
            ImageSlot.ParseFocus(ImageFocusX, ImageFocusY), ImageUsage.ProjectCard, ct);
        if (image.Error is not null) ModelState.AddModelError(nameof(ImageUpload), image.Error);

        if (!ModelState.IsValid)
        {
            db.ChangeTracker.Clear();
            if (ImageUpload is not null)
            {
                // Fokus tadi dipilih untuk gambar baru, yang harus dipilih ulang; tampilkan fokus gambar tersimpan.
                ResetFocus();
            }
            return Page();
        }

        var now = clock.GetUtcNow();
        if (project is null)
        {
            // Proyek baru masuk paling depan (kartu terdepan di laci Hero); urutan bisa diubah di daftar.
            var ordered = await db.Projects.OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(ct);
            project = new Project { CreatedAt = now };
            ordered.Insert(0, project);
            Ordering.Renumber(ordered);
            db.Projects.Add(project);
        }

        project.Title = Input.Title.Trim();
        project.Slug = slug!;
        project.Description = Input.Description.Trim();
        project.Details = details;
        project.Tags = tags;
        project.DemoUrl = Blank(Input.DemoUrl);
        project.RepoUrl = Blank(Input.RepoUrl);
        project.UpdatedAt = now;
        project.ImageFileId = image.Slot.DisplayId;
        project.ImageMasterId = image.Slot.MasterId;
        project.ImageFocusX = image.Slot.FocusX;
        project.ImageFocusY = image.Slot.FocusY;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Proyek lain baru saja memakai slug yang sama.
            db.ChangeTracker.Clear();
            ModelState.AddModelError("Input.Slug", "Slug ini sudah dipakai proyek lain. Pilih slug lain.");
            return Page();
        }

        Flash = IsNew ? $"Proyek \"{project.Title}\" ditambahkan di urutan pertama." : $"Proyek \"{project.Title}\" tersimpan.";
        return RedirectToPage("/Admin/Proyek/Index");
    }

    /// <summary>
    /// Slug yang diisi: harus valid dan belum dipakai proyek lain. Slug kosong: dibuat dari judul,
    /// dan diberi akhiran -2, -3, … jika sudah dipakai.
    /// </summary>
    private async Task<string?> ResolveSlugAsync(int? selfId, CancellationToken ct)
    {
        var typed = Input.Slug?.Trim();
        var taken = await db.Projects.Where(p => p.Id != selfId).Select(p => p.Slug).ToListAsync(ct);

        if (!string.IsNullOrEmpty(typed))
        {
            if (!AdminText.IsValidSlug(typed))
            {
                ModelState.AddModelError("Input.Slug", "Slug hanya boleh huruf kecil, angka, dan tanda hubung (mis. sistem-kasir).");
                return null;
            }
            if (taken.Contains(typed))
            {
                ModelState.AddModelError("Input.Slug", "Slug ini sudah dipakai proyek lain. Pilih slug lain.");
                return null;
            }
            return typed;
        }

        var baseSlug = AdminText.Slugify(Input.Title);
        var candidate = baseSlug;
        for (var n = 2; taken.Contains(candidate); n++)
        {
            var suffix = $"-{n}";
            candidate = baseSlug[..Math.Min(baseSlug.Length, 100 - suffix.Length)].TrimEnd('-') + suffix;
        }
        return candidate;
    }

    private void SetCurrentImage(Project p, bool resetFocus)
    {
        CurrentImage = new(p.ImageFileId, p.ImageMasterId, p.ImageFocusX, p.ImageFocusY);
        if (resetFocus) ResetFocus();
    }

    private void ResetFocus()
    {
        ImageFocusX = ImageSlot.FormatFocus(CurrentImage.FocusX);
        ImageFocusY = ImageSlot.FormatFocus(CurrentImage.FocusY);
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
