using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;
using Portofolio.Files;

namespace Portofolio.Pages.Admin;

public sealed partial class ProfilModel(PortfolioDb db, FileStore files, TimeProvider clock) : PageModel
{
    public const int MaxAboutParagraphs = 10;
    public const int MaxLinks = 12;

    public sealed class ProfileInput
    {
        [Required(ErrorMessage = "Nama wajib diisi.")]
        [StringLength(100, ErrorMessage = "Nama maksimal {1} karakter.")]
        [Display(Name = "Nama lengkap")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Nama panggilan wajib diisi.")]
        [StringLength(50, ErrorMessage = "Nama panggilan maksimal {1} karakter.")]
        [Display(Name = "Nama panggilan")]
        public string Nickname { get; set; } = "";

        [Required(ErrorMessage = "Role wajib diisi.")]
        [StringLength(200, ErrorMessage = "Role maksimal {1} karakter.")]
        [Display(Name = "Role / bidang")]
        public string Role { get; set; } = "";

        [StringLength(100, ErrorMessage = "Lokasi maksimal {1} karakter.")]
        [Display(Name = "Lokasi")]
        public string? Location { get; set; }

        [Required(ErrorMessage = "Tagline wajib diisi.")]
        [StringLength(300, ErrorMessage = "Tagline maksimal {1} karakter.")]
        [Display(Name = "Tagline")]
        public string Tagline { get; set; } = "";

        [StringLength(10000, ErrorMessage = "Teks \"Tentang\" terlalu panjang.")]
        [Display(Name = "Tentang saya")]
        public string? About { get; set; }

        [Required(ErrorMessage = "Email wajib diisi.")]
        [EmailAddress(ErrorMessage = "Format email tidak valid.")]
        [StringLength(254, ErrorMessage = "Email terlalu panjang.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";
    }

    public sealed class LinkInput
    {
        public string? Label { get; set; }
        public string? Href { get; set; }

        public bool Remove { get; set; }

        public bool IsBlank => string.IsNullOrWhiteSpace(Label) && string.IsNullOrWhiteSpace(Href);
    }

    [BindProperty] public ProfileInput Input { get; set; } = new();
    [BindProperty] public List<LinkInput> Links { get; set; } = [];
    [BindProperty] public IFormFile? CvUpload { get; set; }
    [BindProperty] public bool RemoveCv { get; set; }
    [BindProperty] public IFormFile? OgUpload { get; set; }
    [BindProperty] public bool RemoveOg { get; set; }

    public Guid? CurrentCvId { get; private set; }
    public string? CurrentCvName { get; private set; }
    public Guid? CurrentOgId { get; private set; }

    /// <summary>Pesan error untuk satu field baris link (kunci = posisi baris).</summary>
    public string? LinkError(int i, string field) =>
        ModelState.TryGetValue($"Links[{i}].{field}", out var e) && e.Errors.Count > 0 ? e.Errors[0].ErrorMessage : null;

    [TempData] public string? Flash { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var p = await db.Profiles.AsNoTracking().SingleAsync(ct);
        Input = new ProfileInput
        {
            Name = p.Name, Nickname = p.Nickname, Role = p.Role, Location = p.Location,
            Tagline = p.Tagline, About = string.Join("\n\n", p.About), Email = p.Email,
        };
        Links = await db.SocialLinks.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new LinkInput { Label = x.Label, Href = x.Href }).ToListAsync(ct);
        await LoadFilesAsync(p, ct);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var profile = await db.Profiles.SingleAsync(ct);
        var about = SplitParagraphs(Input.About);
        if (about.Count > MaxAboutParagraphs)
        {
            ModelState.AddModelError("Input.About", $"Maksimal {MaxAboutParagraphs} paragraf.");
        }
        if (about.Any(x => x.Length > 1000))
        {
            ModelState.AddModelError("Input.About", "Satu paragraf maksimal 1000 karakter.");
        }

        var links = ValidateLinks();

        // File divalidasi terakhir, setelah semua field lain, supaya error file tidak menutupi error lain.
        var cv = await files.AddAsync(CvUpload, FileKind.Pdf, ct);
        if (cv.Error is not null) ModelState.AddModelError(nameof(CvUpload), cv.Error);
        var og = await files.AddAsync(OgUpload, FileKind.Image, ct);
        if (og.Error is not null) ModelState.AddModelError(nameof(OgUpload), og.Error);

        if (!ModelState.IsValid)
        {
            db.ChangeTracker.Clear(); // buang file yang sempat ditambahkan
            await LoadFilesAsync(profile, ct);
            return Page();
        }

        profile.Name = Input.Name.Trim();
        profile.Nickname = Input.Nickname.Trim();
        profile.Role = Input.Role.Trim();
        profile.Location = Input.Location?.Trim() ?? "";
        profile.Tagline = Input.Tagline.Trim();
        profile.About = about;
        profile.Email = Input.Email.Trim();
        profile.UpdatedAt = clock.GetUtcNow();

        if (cv.File is not null || RemoveCv)
        {
            await files.RemoveAsync(profile.CvFileId, ct);
            profile.CvFileId = cv.File?.Id;
        }
        if (og.File is not null || RemoveOg)
        {
            await files.RemoveAsync(profile.OgImageFileId, ct);
            profile.OgImageFileId = og.File?.Id;
        }

        db.SocialLinks.RemoveRange(await db.SocialLinks.ToListAsync(ct));
        db.SocialLinks.AddRange(links.Select((l, i) => new SocialLink { Label = l.Label!.Trim(), Href = l.Href!.Trim(), SortOrder = i }));

        await db.SaveChangesAsync(ct);
        Flash = "Profil tersimpan. Perubahan langsung tampil di situs.";
        return RedirectToPage();
    }

    /// <summary>Link yang disimpan (urutan = urutan di form). Baris kosong dan yang dicentang "hapus" diabaikan.</summary>
    private List<LinkInput> ValidateLinks()
    {
        // Baris dikirim dengan nomor bebas (Links.Index) yang bisa berubah urutan; error dari binder memakai nomor
        // itu. Buang semuanya lalu validasi ulang di sini dengan kunci = posisi baris, yang dipakai tampilan.
        foreach (var key in ModelState.Keys.Where(k => k.StartsWith("Links[", StringComparison.Ordinal)).ToList())
        {
            ModelState.Remove(key);
        }

        var kept = new List<LinkInput>();
        for (var i = 0; i < Links.Count; i++)
        {
            var l = Links[i];
            if (l.Remove || l.IsBlank) continue;
            var label = l.Label?.Trim() ?? "";
            var href = l.Href?.Trim() ?? "";
            if (label.Length == 0)
                ModelState.AddModelError($"Links[{i}].Label", "Label wajib diisi.");
            else if (label.Length > 50)
                ModelState.AddModelError($"Links[{i}].Label", "Label maksimal 50 karakter.");
            if (href.Length == 0)
                ModelState.AddModelError($"Links[{i}].Href", "URL wajib diisi.");
            else if (href.Length > 500)
                ModelState.AddModelError($"Links[{i}].Href", "URL maksimal 500 karakter.");
            else if (!IsHttpUrl(href))
                ModelState.AddModelError($"Links[{i}].Href", "URL harus diawali https:// atau http://.");
            kept.Add(l);
        }
        if (kept.Count > MaxLinks)
        {
            ModelState.AddModelError(nameof(Links), $"Maksimal {MaxLinks} link sosial.");
        }
        return kept;
    }

    public static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var u)
        && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp)
        && !string.IsNullOrEmpty(u.Host);

    /// <summary>Paragraf dipisah baris kosong; spasi di tepi dibuang; paragraf kosong diabaikan.</summary>
    public static List<string> SplitParagraphs(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : [.. BlankLine().Split(text.Replace("\r\n", "\n").Trim())
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)];

    private async Task LoadFilesAsync(SiteProfile p, CancellationToken ct)
    {
        CurrentCvId = p.CvFileId;
        CurrentOgId = p.OgImageFileId;
        CurrentCvName = p.CvFileId is { } id
            ? await db.Files.AsNoTracking().Where(f => f.Id == id).Select(f => f.FileName).SingleOrDefaultAsync(ct)
            : null;
    }

    [GeneratedRegex(@"\n[ \t]*\n\s*")]
    private static partial Regex BlankLine();
}
