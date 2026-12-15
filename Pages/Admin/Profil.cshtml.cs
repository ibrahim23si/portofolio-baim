using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Portofolio.Data;
using Portofolio.Files;

namespace Portofolio.Pages.Admin;

public sealed class ProfilModel(PortfolioDb db, FileStore files, TimeProvider clock) : PageModel
{
    public const int MaxAboutParagraphs = 10;
    public const int MaxLinks = 12;
    /// <summary>Desimal koordinat yang disimpan: 2 ≈ 1 km, cukup untuk kota, tidak cukup untuk menunjuk rumah.</summary>
    public const int CoordinateDecimals = 2;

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
        [Display(Name = "Kota")]
        public string? Location { get; set; }

        [StringLength(200, ErrorMessage = "Catatan maksimal {1} karakter.")]
        [Display(Name = "Catatan lokasi")]
        public string? RemoteNote { get; set; }

        /// <summary>Koordinat sebagai teks invariant ("0.51"), diisi peta di form.</summary>
        public string? Latitude { get; set; }
        public string? Longitude { get; set; }

        [Display(Name = "Tampilkan tombol \"Lihat peta\" di bagian Kontak")]
        public bool ShowMap { get; set; }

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
    /// <summary>Titik fokus gambar pratinjau link (teks "0.25").</summary>
    [BindProperty] public string? OgFocusX { get; set; }
    [BindProperty] public string? OgFocusY { get; set; }
    [BindProperty] public IFormFile? PhotoUpload { get; set; }
    [BindProperty] public bool RemovePhoto { get; set; }
    [BindProperty] public string? PhotoFocusX { get; set; }
    [BindProperty] public string? PhotoFocusY { get; set; }

    public Guid? CurrentCvId { get; private set; }
    public string? CurrentCvName { get; private set; }
    public ImageSlot CurrentOg { get; private set; } = ImageSlot.Empty;
    public ImageSlot CurrentPhoto { get; private set; } = ImageSlot.Empty;

    /// <summary>Model untuk partial _ImageField.</summary>
    public ImageField OgField => new(
        "Og", "Gambar pratinjau link (Open Graph)", ImageUsage.OgImage, CurrentOg, OgFocusX, OgFocusY, RemoveOg,
        "Hapus (kembali ke gambar bawaan)", "Memakai gambar bawaan.", "/og.png",
        $"Muncul saat link situs dibagikan (WhatsApp, LinkedIn). Otomatis dipotong ke 1200×630 dan dikompres; data lokasi (GPS) di foto dibuang. {FileStore.Describe(FileKind.Image)}.");

    public ImageField PhotoField => new(
        "Photo", "Foto profil", ImageUsage.ProfilePhoto, CurrentPhoto, PhotoFocusX, PhotoFocusY, RemovePhoto,
        "Hapus foto", "Belum ada foto; bagian \"Tentang Saya\" hanya berisi teks.", null,
        $"Tampil di samping teks \"Tentang Saya\" (di HP: di atasnya). Otomatis dipotong ke 4:5 (800×1000) dan dikompres; data lokasi (GPS) di foto dibuang. Latar transparan (\"Hapus latar\") menyatu dengan tema gelap maupun terang. {FileStore.Describe(FileKind.Image)}.");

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
            RemoteNote = p.RemoteNote, Latitude = FormatCoordinate(p.Latitude), Longitude = FormatCoordinate(p.Longitude),
            ShowMap = p.ShowMap,
            Tagline = p.Tagline, About = string.Join("\n\n", p.About), Email = p.Email,
        };
        Links = await db.SocialLinks.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new LinkInput { Label = x.Label, Href = x.Href }).ToListAsync(ct);
        await LoadFilesAsync(p, ct);
        ResetOgFocus();
        ResetPhotoFocus();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var profile = await db.Profiles.SingleAsync(ct);
        var about = AdminText.SplitParagraphs(Input.About);
        if (about.Count > MaxAboutParagraphs)
        {
            ModelState.AddModelError("Input.About", $"Maksimal {MaxAboutParagraphs} paragraf.");
        }
        if (about.Any(x => x.Length > 1000))
        {
            ModelState.AddModelError("Input.About", "Satu paragraf maksimal 1000 karakter.");
        }

        var links = ValidateLinks();
        var (lat, lng) = ValidateLocation();

        // File divalidasi terakhir, setelah semua field lain, supaya error file tidak menutupi error lain.
        var cv = await files.AddAsync(CvUpload, FileKind.Pdf, ct);
        if (cv.Error is not null) ModelState.AddModelError(nameof(CvUpload), cv.Error);
        await LoadFilesAsync(profile, ct);
        var og = await files.UpdateImageAsync(CurrentOg, OgUpload, RemoveOg, ImageSlot.ParseFocus(OgFocusX, OgFocusY), ImageUsage.OgImage, ct);
        if (og.Error is not null) ModelState.AddModelError(nameof(OgUpload), og.Error);
        var photo = await files.UpdateImageAsync(CurrentPhoto, PhotoUpload, RemovePhoto, ImageSlot.ParseFocus(PhotoFocusX, PhotoFocusY), ImageUsage.ProfilePhoto, ct);
        if (photo.Error is not null) ModelState.AddModelError(nameof(PhotoUpload), photo.Error);

        if (!ModelState.IsValid)
        {
            db.ChangeTracker.Clear(); // buang file yang sempat ditambahkan
            // Fokus tadi untuk gambar baru yang harus dipilih ulang.
            if (OgUpload is not null) ResetOgFocus();
            if (PhotoUpload is not null) ResetPhotoFocus();
            return Page();
        }

        profile.Name = Input.Name.Trim();
        profile.Nickname = Input.Nickname.Trim();
        profile.Role = Input.Role.Trim();
        profile.Location = Input.Location?.Trim() ?? "";
        profile.RemoteNote = Input.RemoteNote?.Trim() ?? "";
        profile.Latitude = lat;
        profile.Longitude = lng;
        profile.ShowMap = Input.ShowMap;
        profile.Tagline = Input.Tagline.Trim();
        profile.About = about;
        profile.Email = Input.Email.Trim();
        profile.UpdatedAt = clock.GetUtcNow();

        if (cv.File is not null || RemoveCv)
        {
            await files.RemoveAsync(profile.CvFileId, ct);
            profile.CvFileId = cv.File?.Id;
        }
        profile.OgImageFileId = og.Slot.DisplayId;
        profile.OgImageMasterId = og.Slot.MasterId;
        profile.OgFocusX = og.Slot.FocusX;
        profile.OgFocusY = og.Slot.FocusY;
        profile.PhotoFileId = photo.Slot.DisplayId;
        profile.PhotoMasterId = photo.Slot.MasterId;
        profile.PhotoFocusX = photo.Slot.FocusX;
        profile.PhotoFocusY = photo.Slot.FocusY;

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
            else if (!AdminText.IsHttpUrl(href))
                ModelState.AddModelError($"Links[{i}].Href", "URL harus diawali https:// atau http://.");
            kept.Add(l);
        }
        if (kept.Count > MaxLinks)
        {
            ModelState.AddModelError(nameof(Links), $"Maksimal {MaxLinks} link sosial.");
        }
        return kept;
    }

    /// <summary>Koordinat yang disimpan (dibulatkan), atau null jika kosong/tidak valid (error sudah dicatat).</summary>
    private (double? Lat, double? Lng) ValidateLocation()
    {
        var latText = Input.Latitude?.Trim();
        var lngText = Input.Longitude?.Trim();
        double? lat = null, lng = null;
        if (!string.IsNullOrEmpty(latText) || !string.IsNullOrEmpty(lngText))
        {
            lat = ParseCoordinate(latText, 90);
            lng = ParseCoordinate(lngText, 180);
            if (lat is null || lng is null)
            {
                ModelState.AddModelError("Input.Latitude", "Titik peta tidak valid. Klik ulang lokasi di peta.");
                return (null, null);
            }
        }
        if (Input.ShowMap && string.IsNullOrWhiteSpace(Input.Location))
            ModelState.AddModelError("Input.ShowMap", "Isi kota dulu sebelum menampilkan peta.");
        else if (Input.ShowMap && lat is null)
            ModelState.AddModelError("Input.ShowMap", "Pilih titik di peta dulu sebelum menampilkan peta.");
        return (lat, lng);
    }

    private static double? ParseCoordinate(string? text, double limit) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) && Math.Abs(v) <= limit
            ? Math.Round(v, CoordinateDecimals, MidpointRounding.AwayFromZero)
            : null;

    private static string? FormatCoordinate(double? v) => v?.ToString(CultureInfo.InvariantCulture);

    private void ResetOgFocus()
    {
        OgFocusX = ImageSlot.FormatFocus(CurrentOg.FocusX);
        OgFocusY = ImageSlot.FormatFocus(CurrentOg.FocusY);
    }

    private void ResetPhotoFocus()
    {
        PhotoFocusX = ImageSlot.FormatFocus(CurrentPhoto.FocusX);
        PhotoFocusY = ImageSlot.FormatFocus(CurrentPhoto.FocusY);
    }

    private async Task LoadFilesAsync(SiteProfile p, CancellationToken ct)
    {
        CurrentCvId = p.CvFileId;
        CurrentOg = new(p.OgImageFileId, p.OgImageMasterId, p.OgFocusX, p.OgFocusY);
        CurrentPhoto = new(p.PhotoFileId, p.PhotoMasterId, p.PhotoFocusX, p.PhotoFocusY);
        CurrentCvName = p.CvFileId is { } id
            ? await db.Files.AsNoTracking().Where(f => f.Id == id).Select(f => f.FileName).SingleOrDefaultAsync(ct)
            : null;
    }
}
