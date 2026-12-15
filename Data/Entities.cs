// Entitas database untuk konten portofolio. Dikelola lewat panel admin (/admin).
namespace Portofolio.Data;

/// <summary>Profil pemilik situs. Selalu tepat satu baris (Id = 1).</summary>
public class SiteProfile
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;
    public string Name { get; set; } = "";
    public string Nickname { get; set; } = "";
    public string Role { get; set; } = "";
    /// <summary>Kota (bukan alamat rumah). Kosong → blok lokasi di "Kontak" tidak tampil.</summary>
    public string Location { get; set; } = "";
    /// <summary>Catatan di bawah kota, mis. "Terbuka untuk kerja remote".</summary>
    public string RemoteNote { get; set; } = "";
    /// <summary>Titik peta, dibulatkan ke 2 desimal (±1 km) supaya tidak menunjuk rumah.</summary>
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    /// <summary>Tampilkan tombol "Lihat peta" (butuh Latitude/Longitude).</summary>
    public bool ShowMap { get; set; }
    public string Tagline { get; set; } = "";
    /// <summary>Paragraf section "Tentang Saya", berurutan.</summary>
    public List<string> About { get; set; } = [];
    public string Email { get; set; } = "";
    public Guid? CvFileId { get; set; }
    /// <summary>Gambar pratinjau link: versi tampil (1200×630), master (sumber), titik fokus 0–1.</summary>
    public Guid? OgImageFileId { get; set; }
    public Guid? OgImageMasterId { get; set; }
    public float OgFocusX { get; set; } = 0.5f;
    public float OgFocusY { get; set; } = 0.5f;
    /// <summary>Foto profil di "Tentang Saya": versi tampil (800×1000, 4:5), master (sumber), titik fokus 0–1.</summary>
    public Guid? PhotoFileId { get; set; }
    public Guid? PhotoMasterId { get; set; }
    public float PhotoFocusX { get; set; } = 0.5f;
    public float PhotoFocusY { get; set; } = 0.5f;
    /// <summary>Tema bawaan untuk pengunjung baru: salah satu nilai <see cref="SiteTheme"/>.</summary>
    public string Theme { get; set; } = SiteTheme.Dark;
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Nilai <see cref="SiteProfile.Theme"/>. Sama dengan nilai atribut <c>data-theme</c> di HTML.</summary>
public static class SiteTheme
{
    public const string Dark = "dark";
    public const string Light = "light";
    /// <summary>Ikuti pengaturan perangkat pengunjung (prefers-color-scheme).</summary>
    public const string System = "system";

    public static readonly IReadOnlyList<string> All = [Dark, Light, System];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);

    /// <summary>
    /// Atribut <c> data-theme="…"</c> untuk &lt;html&gt;, atau "" untuk "Ikuti perangkat" (skrip di head yang memilih).
    /// Dipakai lewat Html.Raw karena Razor tetap mencetak data-* bernilai null; isinya hanya konstanta di atas.
    /// </summary>
    public static string DataThemeAttribute(string? theme) => theme switch
    {
        Dark => " data-theme=\"dark\"",
        Light => " data-theme=\"light\"",
        _ => "",
    };
}

public class SocialLink : ISortable
{
    public int Id { get; set; }
    public string Label { get; set; } = "";
    public string Href { get; set; } = "";
    public int SortOrder { get; set; }
}

public class SkillGroup : ISortable
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<string> Items { get; set; } = [];
    public int SortOrder { get; set; }
}

public class Project : ISortable
{
    public int Id { get; set; }
    /// <summary>Bagian URL /projects/{Slug}: huruf kecil, angka, tanda hubung. Unik.</summary>
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    /// <summary>Ringkasan 1–2 kalimat untuk kartu dan meta description.</summary>
    public string Description { get; set; } = "";
    public List<string> Tags { get; set; } = [];
    /// <summary>Paragraf halaman detail; kosong → pakai Description.</summary>
    public List<string> Details { get; set; } = [];
    public string? DemoUrl { get; set; }
    public string? RepoUrl { get; set; }
    /// <summary>Gambar proyek: versi tampil (1600×900), master (sumber), titik fokus 0–1.</summary>
    public Guid? ImageFileId { get; set; }
    public Guid? ImageMasterId { get; set; }
    public float ImageFocusX { get; set; } = 0.5f;
    public float ImageFocusY { get; set; } = 0.5f;
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public class Experience : ISortable
{
    public int Id { get; set; }
    public string Period { get; set; } = "";
    public string Title { get; set; } = "";
    public string Org { get; set; } = "";
    public List<string> Points { get; set; } = [];
    public int SortOrder { get; set; }
}

/// <summary>File yang diupload lewat admin (gambar proyek, CV, gambar OG), disimpan sebagai bytea.</summary>
public class StoredFile
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public byte[] Content { get; set; } = [];
    public long Length { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
