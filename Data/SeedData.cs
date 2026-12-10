// Konten AWAL yang diisi ke database kosong (sekali, saat pertama kali dijalankan).
// Setelah itu konten dikelola lewat panel admin (/admin); mengubah file ini tidak mengubah situs yang sudah berjalan.
namespace Portofolio.Data;

/// <summary>Sumber konten awal untuk database kosong. Test mendaftarkan isinya sendiri lewat DI.</summary>
public interface ISeedContent
{
    SiteProfile Profile(DateTimeOffset now);
    IEnumerable<SocialLink> Socials();
    IEnumerable<SkillGroup> Skills();
    IEnumerable<Project> Projects(DateTimeOffset now);
    IEnumerable<Experience> Experiences();
}

public static class SeedOrder
{
    /// <summary>Isi SortOrder 0..n-1 sesuai urutan array.</summary>
    public static IEnumerable<T> Apply<T>(T[] items, Action<T, int> setOrder)
    {
        for (var i = 0; i < items.Length; i++)
        {
            setOrder(items[i], i);
        }
        return items;
    }
}

public sealed class SeedData : ISeedContent
{
    public SiteProfile Profile(DateTimeOffset now) => new()
    {
        Name = "Ibrahim",
        Nickname = "Baim",
        Role = "Software Developer · Mahasiswa D4 Sistem Informasi",
        Location = "Pekanbaru, Riau",
        RemoteNote = "Terbuka untuk kerja remote dari mana saja.",
        Latitude = 0.51,
        Longitude = 101.45,
        ShowMap = true,
        Tagline = "Membangun sistem informasi yang dipakai sehari-hari, mulai dari menggali kebutuhan pengguna sampai menguji keamanannya.",
        About =
        [
            "Mahasiswa D4 Sistem Informasi di Politeknik Caltex Riau (IPK 3,32). Sejak 2025 saya bekerja di IT operasional PT Inti Teknosara Bangun, perusahaan tambang batu andesit, dan membangun sistem monitoring produksi, stok, dan penjualan yang sudah berjalan penuh di sana.",
            "Sistem itu awalnya saya buat dengan Laravel, lalu saya bangun ulang dengan ASP.NET Core MVC dan PostgreSQL atas permintaan perusahaan. Kebutuhannya saya gali langsung dari pimpinan dan pengguna dengan metode RAD, lalu saya uji dengan Black Box, UAT, White Box, dan security testing.",
            "Di luar web, saya mengerjakan aplikasi Android dengan Kotlin dan analisis data dengan Python, serta pernah menangani dukungan IT di lingkungan industri saat magang di Kilang Pertamina RU II Dumai.",
        ],
        Email = "ibrahim23si@mahasiswa.pcr.ac.id",
        UpdatedAt = now,
    };

    public IEnumerable<SocialLink> Socials() => SeedOrder.Apply<SocialLink>(
    [
        new() { Label = "GitHub", Href = "https://github.com/ibrahim23si" },
        new() { Label = "LinkedIn", Href = "https://www.linkedin.com/in/ibrahim-mashudi-976771360" },
    ], (x, i) => x.SortOrder = i);

    public IEnumerable<SkillGroup> Skills() => SeedOrder.Apply<SkillGroup>(
    [
        new() { Name = "Bahasa Pemrograman", Items = ["C#", "PHP", "Kotlin", "Java", "JavaScript", "Python", "SQL"] },
        new() { Name = "Framework", Items = ["ASP.NET Core MVC", "Laravel", "Jetpack Compose", "React", "Tailwind CSS"] },
        new() { Name = "Database", Items = ["PostgreSQL", "MySQL"] },
        new() { Name = "Pengujian", Items = ["Black Box", "UAT", "White Box", "PHPUnit", "JUnit 5", "PITest (mutation testing)", "OWASP ZAP"] },
        new() { Name = "Metode & Tata Kelola TI", Items = ["RAD", "Prototype", "COBIT 2019"] },
        new() { Name = "Sertifikat", Items = ["ReactJS for Beginners (Simplilearn)", "Power BI for Beginners (Simplilearn)", "Python For Beginners (OpenCV University)"] },
        new() { Name = "Tools", Items = ["Git & GitHub", "Visual Studio Code", "Android Studio", "NetBeans", "VirtualBox", "Cisco Packet Tracer", "Figma", "Power BI", "Tableau Prep"] },
    ], (x, i) => x.SortOrder = i);

    public IEnumerable<Project> Projects(DateTimeOffset now) => SeedOrder.Apply<Project>(
    [
        new()
        {
            Slug = "sistem-monitoring-batu-andesit",
            Title = "Sistem Monitoring Batu Andesit",
            Description = "Sistem informasi produksi, stok, timbangan, dan penjualan batu andesit untuk PT Inti Teknosara Bangun. Proyek akhir D4 saya.",
            Tags = ["ASP.NET Core MVC", "C#", "PostgreSQL", "Laravel"],
            Details =
            [
                "Versi pertama saya bangun dengan Laravel dan MySQL, dan sudah berjalan penuh dalam sekitar 90 hari. Setelah itu perusahaan meminta sistem dibangun ulang dengan ASP.NET Core MVC (C#) dan PostgreSQL.",
                "Modulnya mencakup Main Stok dan Sub Stok, timbangan, penjualan, piutang, approval, dan dashboard stok otomatis per jenis material. Ada tiga peran pengguna (Super Admin, Admin Operasional, Kasir), dan laporan bisa diekspor ke Excel.",
                "Aturan bisnis stok dan alur To-Be saya susun dari beberapa iterasi RAD bersama pimpinan. Login dilengkapi account lockout dan CAPTCHA buatan sendiri, dan setiap perubahan data tercatat di activity log untuk diaudit Super Admin.",
                "Pengujian: Black Box, UAT, White Box, dan security testing dengan OWASP ZAP mengacu pada OWASP Top 10.",
            ],
            RepoUrl = "https://github.com/ibrahim23si/ProyekAkhir",
        },
        new()
        {
            Slug = "aplikasi-pengaduan-bapenda-riau",
            Title = "Aplikasi Pengaduan Pegawai Bapenda Riau",
            Description = "Aplikasi Android untuk pengaduan pegawai di Bapenda Provinsi Riau, dengan backend REST API Laravel.",
            Tags = ["Kotlin", "Android", "Laravel REST API"],
            Details =
            [
                "Saya rancang dan bangun selama magang di Bapenda Provinsi Riau sebagai proyek Magang Berdampak Eksternal, dengan metode RAD.",
                "Aplikasinya ditulis dengan Kotlin di Android Studio dan terhubung ke REST API Laravel.",
            ],
        },
        new()
        {
            Slug = "crm-apotek-century",
            Title = "Website CRM Apotek Century",
            Description = "Website Customer Relationship Management untuk Apotek Century: program reward, notifikasi promosi, dan layanan yang dipersonalisasi.",
            Tags = ["Web Development", "CRM", "Analitik Data"],
            Details =
            [
                "Proyek tim tiga orang untuk menerapkan sistem CRM di Apotek Century, supaya operasional lebih efisien dan pelanggan lebih loyal.",
                "Fiturnya mencakup program reward, notifikasi promosi, dan personalisasi layanan. Analitik datanya dipakai manajemen untuk mengambil keputusan berbasis data.",
            ],
            DemoUrl = "https://crm-kelompok8-23-sia-9qab.vercel.app/",
        },
        new()
        {
            Slug = "helloteeth",
            Title = "HelloTeeth",
            Description = "Aplikasi Android untuk mencari dokter gigi terdekat, booking janji temu, konsultasi lewat chat, dan memantau progres perawatan.",
            Tags = ["Kotlin", "Android", "UI/UX", "Figma"],
            Details =
            [
                "Saya buat untuk mata kuliah Pemrograman Mobile di Politeknik Caltex Riau (2024), mulai dari user flow dan desain UI/UX di Figma sampai aplikasinya dengan Kotlin.",
                "Fiturnya: mencari dokter gigi terdekat yang terpercaya, booking janji temu tanpa antre manual, chat dan konsultasi, serta memantau progres perawatan.",
            ],
        },
        new()
        {
            Slug = "ml-stasiun-kendaraan-listrik",
            Title = "Machine Learning: Stasiun Pengisian Kendaraan Listrik",
            Description = "Model Decision Tree dan Random Forest serta analisis RFM pada data stasiun pengisian kendaraan listrik.",
            Tags = ["Python", "scikit-learn", "Machine Learning"],
            Details =
            [
                "Saya membandingkan model Decision Tree dan Random Forest, lalu menyetel hyperparameter-nya dengan GridSearchCV dan RandomizedSearchCV.",
                "Selain pemodelan, saya melakukan analisis RFM (Recency, Frequency, Monetary) di tingkat stasiun.",
            ],
        },
        new()
        {
            Slug = "ibrahimproject",
            Title = "IbrahimProject",
            Description = "Aplikasi web CRUD dengan ASP.NET Core MVC, dilengkapi autentikasi dan otorisasi berbasis peran.",
            Tags = ["ASP.NET Core MVC", "C#"],
        },
        new()
        {
            Slug = "infografis-kekerasan-seksual",
            Title = "Infografis: Kekerasan Seksual Itu Nyata",
            Description = "Infografis kampanye kesadaran kekerasan seksual berbasis data, karya mahasiswa Sistem Informasi PCR.",
            Tags = ["Visualisasi Data", "Infografis"],
            Details =
            [
                "Infografis ini menyajikan data bahwa 59,9% kekerasan seksual terjadi di rumah sendiri, 66,7% korbannya perempuan dan 33,3% laki-laki, dengan kelompok paling rentan berusia 18–24 tahun.",
                "Tujuannya mengajak orang mengenali tanda-tandanya, mengedukasi orang sekitar, dan menciptakan lingkungan yang aman.",
            ],
        },
    ], (x, i) => { x.SortOrder = i; x.CreatedAt = now; x.UpdatedAt = now; });

    public IEnumerable<Experience> Experiences() => SeedOrder.Apply<Experience>(
    [
        new()
        {
            Period = "2025 – sekarang",
            Title = "IT Operasional",
            Org = "PT Inti Teknosara Bangun",
            Points =
            [
                "Membangun sistem monitoring produksi, stok, dan penjualan batu andesit (Laravel, PHP, MySQL) hingga berjalan penuh pada tahap pertama dalam ±90 hari.",
                "Membangun ulang sistem dengan ASP.NET Core MVC (C#) dan PostgreSQL atas permintaan perusahaan: Main Stok/Sub Stok, timbangan, penjualan, piutang, approval, dan dashboard per jenis material.",
                "Menggali dan memvalidasi kebutuhan langsung dengan pimpinan lewat beberapa iterasi RAD, lalu menerjemahkannya menjadi aturan bisnis stok dan alur To-Be.",
                "Menerapkan keamanan login (account lockout, CAPTCHA buatan sendiri) dan activity log untuk audit perubahan data.",
                "Menguji sistem dengan Black Box, UAT, White Box, dan security testing (OWASP ZAP, OWASP Top 10).",
                "Menangani administrasi operasional harian perusahaan.",
            ],
        },
        new()
        {
            Period = "2026",
            Title = "Magang",
            Org = "Bapenda Provinsi Riau",
            Points = ["Merancang dan membangun aplikasi pengaduan pegawai berbasis Android (Kotlin) dengan backend REST API Laravel menggunakan metode RAD."],
        },
        new()
        {
            Period = "Sep – Des 2025",
            Title = "Magang IT & Quality Assurance",
            Org = "PT Kilang Pertamina Internasional RU II Dumai",
            Points =
            [
                "Bergabung di divisi IT, menangani sisi software maupun infrastruktur.",
                "Mengembangkan dan menyempurnakan fitur serta merancang UI/UX untuk sistem ICT Services internal.",
                "Menjadi QA: analisis kebutuhan (URS), Black Box Testing, dan UAT agar sistem sesuai kebutuhan pengguna dan standar operasional.",
                "Troubleshooting jaringan serta konfigurasi CCTV, rider tapping, dan perangkat jaringan lain di lapangan.",
                "Memasang dan merawat software serta hardware, dan membantu staf menyelesaikan kendala IT.",
            ],
        },
        new()
        {
            Period = "2023 – 2025",
            Title = "Founder",
            Org = "Teh Tarik Seroo (Seroo Group)",
            Points = ["Mendirikan dan mengelola UMKM minuman, dari perencanaan usaha hingga operasional harian."],
        },
    ], (x, i) => x.SortOrder = i);
}
