// Semua konten portofolio ada di sini. Ubah file ini, bukan halamannya.
namespace Portofolio.Data.Static; // sementara: dihapus di Task 11 (konten pindah ke database)

public sealed record SocialLink(string Label, string Href);

public sealed record ProfileInfo(
    string Name,
    string Nickname,
    string Role,
    string Location,
    string Tagline,
    IReadOnlyList<string> About,
    string Email,
    IReadOnlyList<SocialLink> Socials,
    string CvUrl,
    string SiteUrl);

public sealed record SkillGroup(string Group, IReadOnlyList<string> Items);

public sealed record Project(
    string Slug, // bagian URL: /projects/{Slug}; huruf kecil, pakai tanda hubung
    string Title,
    string Description,
    IReadOnlyList<string> Tags,
    string? Href = null,
    string? Repo = null,
    string? Image = null, // path di wwwroot, mis. "/projects/kdmp.png"
    IReadOnlyList<string>? Details = null); // paragraf untuk halaman detail; kosong → pakai Description

public sealed record Experience(string Period, string Title, string Org, IReadOnlyList<string> Points);

public static class SiteContent
{
    public static readonly ProfileInfo Profile = new(
        Name: "Ibrahim",
        Nickname: "Baim",
        Role: "Information Systems Student · AI Creator · Software Engineer",
        Location: "Pekanbaru, Indonesia",
        Tagline: "Membangun produk digital di persimpangan software engineering, AI, dan bisnis.",
        About:
        [
            "Mahasiswa Sistem Informasi di Politeknik Caltex Riau (PCR) dengan minat pada web & mobile development, business intelligence, dan machine learning.",
            "Di luar kampus, saya menjalankan usaha produk lokal dan perdagangan internasional, sehingga terbiasa melihat teknologi dari sisi kebutuhan bisnis.",
        ],
        Email: "email@contoh.com", // TODO: ganti
        Socials:
        [
            new("GitHub", "https://github.com/"), // TODO
            new("LinkedIn", "https://linkedin.com/in/"), // TODO
            new("Instagram", "https://instagram.com/"), // TODO
        ],
        CvUrl: "/cv.pdf", // TODO: taruh file cv.pdf di folder wwwroot/
        SiteUrl: "https://example.com"); // TODO: ganti dengan domain produksi (tanpa garis miring di akhir)

    public static readonly IReadOnlyList<SkillGroup> Skills =
    [
        new("Web", ["TypeScript", "React", "Next.js", "Tailwind CSS"]),
        new("Mobile", ["Kotlin", "Jetpack Compose"]),
        new("Data & AI", ["Business Intelligence", "Machine Learning"]),
        new("Quality & Governance", ["Software Testing", "IT Audit"]),
        new("Tools", ["Claude Code", "Windsurf", "Antigravity", "Git"]),
    ];

    public static readonly IReadOnlyList<Project> Projects =
    [
        new("koperasi-merah-putih",
            "Proyek Koperasi Desa Merah Putih",
            "TODO: ringkasan proyek, peran Anda, dan hasilnya dalam 1–2 kalimat.",
            ["Riset", "Sistem Informasi"],
            Image: "/projects/contoh.svg"), // TODO: ganti dengan gambar proyek asli
        new("aplikasi-kotlin",
            "Aplikasi Mobile (Kotlin)",
            "TODO: deskripsi aplikasi Jetpack Compose Anda.",
            ["Kotlin", "Jetpack Compose"]),
        new("dashboard-bi",
            "Dashboard Business Intelligence",
            "TODO: deskripsi dashboard / analisis data.",
            ["BI", "Data"]),
    ];

    /// <summary>URL absolut di domain situs, mis. <c>AbsoluteUrl("/projects/x")</c>.</summary>
    public static string AbsoluteUrl(string path) => Profile.SiteUrl.TrimEnd('/') + path;

    /// <summary>Proyek dengan slug persis ini, atau null jika tidak ada.</summary>
    public static Project? FindProject(string slug) =>
        Projects.FirstOrDefault(p => string.Equals(p.Slug, slug, StringComparison.Ordinal));

    public static readonly IReadOnlyList<Experience> Experiences =
    [
        new("20XX – sekarang", "Founder", "Usaha Produk Lokal",
            ["Madu, kerupuk cabe, bakso, dan tahu bakso. TODO: capaian."]),
        new("20XX – sekarang", "International Trading", "Gadget & Travel Umrah",
            ["MacBook, iPhone, dan paket Umrah. TODO: capaian."]),
    ];
}
