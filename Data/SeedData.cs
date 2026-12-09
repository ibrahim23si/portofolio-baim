// Konten AWAL yang diisi ke database kosong (sekali, saat pertama kali dijalankan).
// Setelah itu konten dikelola lewat panel admin (/admin); mengubah file ini tidak mengubah situs yang sudah berjalan.
namespace Portofolio.Data;

public static class SeedData
{
    public static SiteProfile Profile(DateTimeOffset now) => new()
    {
        Name = "Ibrahim",
        Nickname = "Baim",
        Role = "Information Systems Student · AI Creator · Software Engineer",
        Location = "Pekanbaru, Indonesia",
        Tagline = "Membangun produk digital di persimpangan software engineering, AI, dan bisnis.",
        About =
        [
            "Mahasiswa Sistem Informasi di Politeknik Caltex Riau (PCR) dengan minat pada web & mobile development, business intelligence, dan machine learning.",
            "Di luar kampus, saya menjalankan usaha produk lokal dan perdagangan internasional, sehingga terbiasa melihat teknologi dari sisi kebutuhan bisnis.",
        ],
        Email = "email@contoh.com",
        UpdatedAt = now,
    };

    public static IEnumerable<SocialLink> Socials() => Ordered<SocialLink>(
    [
        new() { Label = "GitHub", Href = "https://github.com/" },
        new() { Label = "LinkedIn", Href = "https://linkedin.com/in/" },
        new() { Label = "Instagram", Href = "https://instagram.com/" },
    ], (x, i) => x.SortOrder = i);

    public static IEnumerable<SkillGroup> Skills() => Ordered<SkillGroup>(
    [
        new() { Name = "Web", Items = ["TypeScript", "React", "Next.js", "Tailwind CSS"] },
        new() { Name = "Mobile", Items = ["Kotlin", "Jetpack Compose"] },
        new() { Name = "Data & AI", Items = ["Business Intelligence", "Machine Learning"] },
        new() { Name = "Quality & Governance", Items = ["Software Testing", "IT Audit"] },
        new() { Name = "Tools", Items = ["Git & GitHub", "Visual Studio Code", "Android Studio", "Figma", "Power BI"] },
    ], (x, i) => x.SortOrder = i);

    public static IEnumerable<Project> Projects(DateTimeOffset now) => Ordered<Project>(
    [
        new()
        {
            Slug = "koperasi-merah-putih",
            Title = "Proyek Koperasi Desa Merah Putih",
            Description = "TODO: ringkasan proyek, peran Anda, dan hasilnya dalam 1–2 kalimat.",
            Tags = ["Riset", "Sistem Informasi"],
        },
        new()
        {
            Slug = "aplikasi-kotlin",
            Title = "Aplikasi Mobile (Kotlin)",
            Description = "TODO: deskripsi aplikasi Jetpack Compose Anda.",
            Tags = ["Kotlin", "Jetpack Compose"],
        },
        new()
        {
            Slug = "dashboard-bi",
            Title = "Dashboard Business Intelligence",
            Description = "TODO: deskripsi dashboard / analisis data.",
            Tags = ["BI", "Data"],
        },
    ], (x, i) => { x.SortOrder = i; x.CreatedAt = now; x.UpdatedAt = now; });

    public static IEnumerable<Experience> Experiences() => Ordered<Experience>(
    [
        new() { Period = "20XX – sekarang", Title = "Founder", Org = "Usaha Produk Lokal", Points = ["Madu, kerupuk cabe, bakso, dan tahu bakso. TODO: capaian."] },
        new() { Period = "20XX – sekarang", Title = "International Trading", Org = "Gadget & Travel Umrah", Points = ["MacBook, iPhone, dan paket Umrah. TODO: capaian."] },
    ], (x, i) => x.SortOrder = i);

    private static IEnumerable<T> Ordered<T>(T[] items, Action<T, int> setOrder)
    {
        for (var i = 0; i < items.Length; i++)
        {
            setOrder(items[i], i);
        }
        return items;
    }
}
