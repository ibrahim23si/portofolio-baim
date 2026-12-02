# CLAUDE.md — Portofolio Baim

Website portofolio pribadi Ibrahim (Baim), mahasiswa Sistem Informasi PCR.

## Stack
- ASP.NET Core 10 (Razor Pages) + C# (nullable aktif, warning = error)
- Tailwind CSS v4 lewat CLI: `Styles/app.css` → `wwwroot/css/site.css` (token warna di blok `@theme`)
- PostgreSQL lewat EF Core + Npgsql (lokal: `docker compose`, produksi: Neon); test: xUnit + Testcontainers
- Figur Hairline "laci" di Hero (`wwwroot/hairline/`)

## Struktur
- `Data/Entities.cs`, `Data/PortfolioDb.cs` — model database (tabel `site_profile`, `social_links`, `skill_groups`, `projects`, `experiences`, `files`). Migrasi di `Data/Migrations/`, dijalankan otomatis saat startup oleh `Data/Seeder.cs` (seed hanya jika database kosong).
- `Data/ConnectionString.cs` — menerima format Npgsql maupun URI Neon (`postgresql://...`).
- **Konten ada di database**, dikelola lewat panel admin (sedang dibangun, Task 12–16). `Data/SeedData.cs` hanya konten AWAL untuk database kosong; mengubahnya tidak mengubah situs yang sudah berjalan.
- `Auth/` — login admin: `AdminCredentials` (satu akun dari konfigurasi `Admin:Username` + `Admin:PasswordHash`, PBKDF2), `AdminSetup` (cookie `.portofolio.admin`, rate limit 5 POST login/menit/IP, kunci Data Protection di tabel `data_protection_keys`, header `no-store`/`noindex` untuk `/admin`, perintah `set-admin` dan `hash-password`; `Auth/UserSecrets.cs` menulis secrets.json). Semua halaman di `Pages/Admin` butuh login (`AuthorizeFolder`), kecuali `Login`. Layout admin: `Pages/Admin/_AdminLayout.cshtml`; kelas form bersama di `Pages/Admin/AdminUi.cs`; JS form di `wwwroot/js/admin.js` (urutkan/tambah baris, cek ukuran file). Pola form admin (lihat `Profil.cshtml.cs`): validasi server → file lewat `FileStore` → satu `SaveChanges` → redirect dengan `TempData` Flash. Halaman admin: `/admin/profil`, `/admin/proyek` (daftar + ↑/↓ lewat handler `Move`), `/admin/proyek/baru` dan `/admin/proyek/{id}` (satu halaman `Proyek/Edit`, rute tambahan di `Program.cs`), `/admin/proyek/{id}/hapus` (konfirmasi); pola yang sama untuk `/admin/pengalaman` dan `/admin/skill` (tombol baris bersama: partial `Pages/Admin/_RowActions.cshtml`). Proyek dan pengalaman baru masuk urutan pertama, grup skill baru di akhir. Urutan: entitas mengimplementasikan `ISortable`; `Data/Ordering.cs` (`Renumber`, `MoveAsync`) menjaga SortOrder 0..n-1. Aturan teks bersama (paragraf, URL http/https, tag, slug) di `Pages/Admin/AdminText.cs`. Daftar yang bisa diurutkan memakai `Links.Index` (urutan DOM = urutan simpan) dan error diberi kunci posisi baris, bukan `asp-for`.
- `Files/` — upload: `FileStore.AddAsync(IFormFile, FileKind)` memvalidasi dari **isi** file (signature byte; gambar JPG/PNG/WebP ≤ 2 MB, PDF ≤ 5 MB; SVG/HTML ditolak), membersihkan nama file, lalu menambah ke DbContext tanpa SaveChanges (pemanggil yang menyimpan, bersama data yang memakainya). `RemoveAsync(id)` untuk mengganti/menghapus. `GET /files/{id}` menyajikan file dengan `nosniff`, cache `immutable`, ETag/304. Body request dibatasi ~6 MB: `UseUploadLimit` menolak dari Content-Length dengan halaman 413 yang jelas (tanpa ini hasilnya 400 kosong dari antiforgery).
- `Files/ImagePipeline.cs` — gambar upload (ImageSharp): dekode ulang, putar sesuai EXIF, **semua metadata dibuang** (termasuk GPS), master (sisi terpanjang ≤ 2560, sisi pendek ≥ 1080 jika ada), lalu versi tampil per `ImageUsage` (kartu proyek 1600×900 WebP, pratinjau link 1200×630 JPEG, foto profil 800×1000 WebP) dipotong di sekitar titik fokus, tidak pernah diperbesar. `FileStore.AddImageAsync` menyimpan master + tampil (file asli tidak disimpan); `RecropAsync` membuat ulang versi tampil dari master. Entitas menyimpan `…FileId` (tampil), `…MasterId`, dan titik fokus.
- `Services/ContentReader.cs` — baca konten untuk halaman publik (scoped; profil di-cache per request; `TryGetProfileAsync` untuk layout agar Error/404 tetap tampil saat DB mati). `Services/SiteUrls.cs` — URL absolut dari konfigurasi `Site:Url` (Render: `Site__Url`) dan URL file `/files/{id}`.
- Jangan namai apa pun `Content` di Razor Pages: bentrok dengan method `PageModel.Content()`.
- `Pages/Index.cshtml(.cs)` memuat `HomeContent` sekali lalu meneruskannya sebagai model ke partial di `Pages/Shared/Sections/` — satu partial per section; `<portfolio-section>` (`TagHelpers/SectionTagHelper.cs`) adalah wrapper bersama.
- `wwwroot/` — aset statis (CSS hasil build, JS kecil, `og.png` cadangan, figur Hairline). Gambar proyek dan CV diupload lewat admin, bukan ditaruh di sini.
- `Seo/SeoEndpoints.cs` — `/sitemap.xml` dan `/robots.txt`. Meta OG/canonical ada di `_Layout.cshtml`; halaman bisa mengisi `ViewData["Title"|"Description"|"OgType"|"NoIndex"]`.
- `wwwroot/hairline/kernel.js` — engine Hairline, **jangan diedit**. `laci.js` adalah figurnya (maks. 200 baris, aturan Hairline): jumlah kartu dari `data-cards` di stage (1–12; 7 jika tidak ada, mis. di bench). `wwwroot/js/hero-figure.js` memasangnya ke `#hero-figure`, menerjemahkan read-out `proyek NN` jadi judul dari `data-projects`, dan membuka `/projects/{slug}` saat kartu diklik/di-tap. Data itu diisi `_Hero.cshtml` dari database.
- `hairline/` — pratinjau figur (bench HTML + gambar dari `look.mjs`), tidak ikut dipublikasikan.
- `legacy-nextjs/` — kode Next.js lama, hanya arsip. Boleh dihapus.

## Perintah
- Sekali: `npm install` (hanya untuk Tailwind)
- `dotnet watch` → http://localhost:3000 (jalankan `npm run css:watch` di terminal lain saat mengubah class)
- Kredensial admin lokal: `dotnet run -- set-admin` (menulis hash ke user-secrets; lihat README, bagian Panel admin). Untuk Render: `dotnet run -- hash-password`. Jangan pernah menulis password atau hash ke file di repo.
- Sekali per sesi: `docker compose up -d` (Postgres lokal di port 5433; dibutuhkan `dotnet run`)
- `dotnet build` dan `dotnet test tests/Portofolio.Tests` — wajib lolos sebelum commit (test butuh Docker berjalan). Setiap test memakai database Postgres sendiri; `AppTest.DisposeAsync` mengosongkan pool koneksi (tanpa itu: `53300 too many clients`).
- Migrasi baru setelah mengubah entitas: `dotnet ef migrations add <Nama> --output-dir Data/Migrations` (tool lokal di `dotnet-tools.json`; `dotnet tool restore` sekali)
- Jangan buat file `.sln` di root: root sudah punya `Portofolio.csproj`, dan `dotnet build` akan menolak dua file proyek.
- Deploy: Render (Docker, `render.yaml`). Uji image lokal: `docker build -t portofolio-baim . && docker run -e PORT=10000 -p 10000:10000 -e "ConnectionStrings__Default=postgresql://portofolio:portofolio@host.docker.internal:5433/portofolio?sslmode=disable" portofolio-baim`
- Gambar OG cadangan (`wwwroot/og.png`) dibuat dari situs yang berjalan: `node tools/og-image.mjs`.
- Ubah figur: edit `wwwroot/hairline/laci.js`, lalu dari folder `hairline/` jalankan
  `node ~/.claude/skills/hairline-create/look.mjs ../wwwroot/hairline/laci.js --answer 38,37,49 --edge 0,56,48 --edge 76,0,50`
  (memeriksa 7 kartu). Validator menolak bench yang diubah, jadi jumlah kartu lain (1–12) dicek di situs: tambah proyek di database lalu lihat Hero.

## Konvensi
- Teks UI berbahasa Indonesia.
- Render di server secara default; JS hanya untuk interaktivitas kecil, sebagai file di `wwwroot/js/`.
- Gunakan token warna (`bg-card`, `text-muted`, `border-line`, `text-accent`), bukan hex langsung.
- Kelas Tailwind hanya dipindai dari `Pages/` dan `TagHelpers/` (lihat `@source` di `Styles/app.css`).
- Teks bertanda `TODO` di konten awal (`SeedData.cs`) masih placeholder; diganti lewat admin (Task 8).

## Roadmap
Lihat `tasks/plan.md` dan `tasks/todo.md`.
