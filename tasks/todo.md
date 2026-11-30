# Todo: Roadmap Portofolio Baim (ASP.NET Core)

Lihat `tasks/plan.md` untuk keputusan dan risiko. Belum ada test, jadi verifikasi = `dotnet build` + cek manual di `dotnet watch` (http://localhost:3000).

---

## Fase 0: Fondasi

## Task 0: Migrasi ke ASP.NET Core + figur Hairline ✅

**Selesai.** Razor Pages di .NET 10, konten di `Data/Profile.cs`, satu partial per section, `<portfolio-section>` TagHelper, Tailwind CLI lewat MSBuild, halaman 404/Error, figur `laci` di Hero. `dotnet build` lolos dengan 0 warning; halaman utama, 404, dan figur dicek di Chromium (desktop + mobile, tanpa error console).

- [x] `dotnet build` lolos
- [x] Semua section tampil seperti versi Next.js
- [x] Figur merespons kursor (`proyek 03`) dan diam dengan pose istirahat

---

## Task 1: git init + commit awal ✅

**Deskripsi:** Jadikan folder ini repo git supaya setiap task berikutnya bisa di-commit dan di-rollback. Pastikan `.gitignore` menyingkirkan `bin/`, `obj/`, `node_modules/`, `wwwroot/css/site.css`.

**Kriteria penerimaan:**
- [x] `git status` bersih setelah commit awal
- [x] Tidak ada `bin/`, `obj/`, `node_modules/`, atau `site.css` di commit
- [x] `legacy-nextjs/` ikut di-commit sebagai arsip (hapus nanti di commit terpisah)

**Verifikasi:**
- [ ] Build: `dotnet build`
- [ ] Manual: `git ls-files | head`

**Dependensi:** Tidak ada · **File:** `.gitignore` · **Ukuran:** XS

---

## Task 2: Model data proyek ✅

**Deskripsi:** Tambah `Slug` (wajib) dan `Details` (`IReadOnlyList<string>?`) ke record `Project`, isi slug untuk ketiga proyek, dan tambah `SiteUrl` (placeholder `TODO`) ke `ProfileInfo`.

**Kriteria penerimaan:**
- [x] `Project.Slug` wajib dan unik di ketiga proyek
- [x] `Details` dan `Image` opsional
- [x] `Profile.SiteUrl` ada dengan komentar `// TODO`

**Verifikasi:**
- [ ] Build: `dotnet build` (compiler menangkap slug yang hilang)
- [ ] Manual: halaman utama tidak berubah

**Dependensi:** Task 1 · **File:** `Data/Profile.cs` · **Ukuran:** XS

---

## Checkpoint: Fondasi
- [ ] `dotnet build` lolos
- [ ] Review bersama Baim sebelum lanjut

---

## Fase 1: Fitur Inti

## Task 3: Gambar proyek di kartu ✅

**Deskripsi:** Tampilkan `Image` di atas kartu proyek (`<img>` dengan rasio 16:9, `object-cover`, `loading="lazy"`, `width`/`height` eksplisit, `alt` dari judul). Kartu tanpa gambar tetap seperti sekarang. Tambah satu gambar contoh di `wwwroot/projects/`.

**Kriteria penerimaan:**
- [x] Kartu dengan gambar menampilkan 16:9 yang tidak gepeng
- [x] Kartu tanpa gambar tidak menampilkan kotak kosong
- [x] Hanya token warna yang dipakai

**Verifikasi:**
- [ ] Build: `dotnet build`
- [ ] Manual: cek di lebar 375px dan 1280px

**Dependensi:** Task 2 · **File:** `Pages/Shared/Sections/_Projects.cshtml`, `wwwroot/projects/*` · **Ukuran:** S

---

## Task 4: Halaman detail proyek ✅

**Deskripsi:** Buat `Pages/Projects/Detail.cshtml` + `.cshtml.cs` dengan `@page "/projects/{slug}"`. `OnGet` mencari proyek berdasarkan slug dan mengembalikan `NotFound()` jika tidak ada. Halaman menampilkan gambar, judul, tag, `Details` (fallback ke `Description`), link Demo/Repo, dan "← Kembali ke proyek" (`/#projects`). Judul kartu ditautkan ke detail. Link navbar diubah ke `/#about` dst. Navbar dan Footer dipindah ke `_Layout` supaya dipakai kedua halaman.

**Kriteria penerimaan:**
- [x] `/projects/<slug>` tampil untuk ketiga proyek dengan `<title>` per proyek
- [x] `/projects/tidak-ada` menampilkan halaman 404
- [x] Dari halaman detail, link navbar membawa ke section yang benar di beranda

**Verifikasi:**
- [ ] Build: `dotnet build`
- [ ] Manual: klik kartu → detail → navbar "Kontak" → mendarat di `#contact`

**Dependensi:** Task 2 · **File:** `Pages/Projects/Detail.cshtml(.cs)`, `_Projects.cshtml`, `_Navbar.cshtml`, `_Layout.cshtml`, `Index.cshtml` · **Ukuran:** M

---

## Task 5: Menu mobile (hamburger) ✅

**Deskripsi:** Di bawah `md`, tampilkan tombol hamburger yang membuka panel link. Skrip kecil `wwwroot/js/menu.js` mengatur buka/tutup. Daftar link tetap satu sumber di `_Navbar.cshtml`.

**Kriteria penerimaan:**
- [x] Tombol punya `aria-label` ("Buka menu"/"Tutup menu"), `aria-expanded`, `aria-controls`
- [x] Menu tertutup saat link diklik atau Escape ditekan
- [x] Di ≥ `md` tampilan desktop tidak berubah

**Verifikasi:**
- [ ] Build: `dotnet build`
- [ ] Manual: lebar 375px, buka → klik "Proyek" → tertutup; navigasi dengan keyboard saja

**Dependensi:** Task 4 · **File:** `_Navbar.cshtml`, `wwwroot/js/menu.js`, `_Layout.cshtml` · **Ukuran:** S

---

## Checkpoint: Fitur Inti
- [ ] `dotnet build` lolos
- [ ] Alur kartu → detail → kembali berjalan di desktop dan mobile
- [ ] Review bersama Baim sebelum lanjut

---

## Fase 2: Polish

## Task 6: Animasi masuk saat scroll ✅

**Deskripsi:** `SectionTagHelper` menambah atribut `data-reveal`; `wwwroot/js/reveal.js` (IntersectionObserver) menambah kelas sekali saat section terlihat (fade + geser ~16px, ≤ 500ms). Hero tidak dianimasikan. Kelas penyembunyi hanya dipasang oleh JS, jadi konten tetap terlihat tanpa JS.

**Kriteria penerimaan:**
- [x] Section muncul dengan fade-in satu kali saat di-scroll
- [x] Dengan `prefers-reduced-motion: reduce`, konten langsung tampil
- [x] Tanpa JS semua konten tetap terlihat

**Verifikasi:**
- [ ] Build: `dotnet build`
- [ ] Manual: scroll; aktifkan "Reduce motion" di macOS lalu cek ulang

**Dependensi:** Checkpoint Fitur Inti · **File:** `TagHelpers/SectionTagHelper.cs`, `wwwroot/js/reveal.js`, `Styles/app.css`, `_Layout.cshtml` · **Ukuran:** S

---

## Task 7: SEO ✅

**Deskripsi:** Tambah meta `og:*`/`twitter:*` dan `<link rel="canonical">` di `_Layout` (URL absolut dari `Profile.SiteUrl`; halaman detail mengisi judul dan deskripsinya sendiri lewat `ViewData`). Gambar OG statis `wwwroot/og.png` (1200×630). Endpoint `/sitemap.xml` (beranda + semua `/projects/{slug}`) dan `/robots.txt` sebagai minimal API di `Program.cs`.

**Kriteria penerimaan:**
- [x] `/sitemap.xml` berisi 4 URL absolut
- [x] `/robots.txt` merujuk ke sitemap
- [x] HTML beranda memuat `og:title`, `og:description`, `og:image` absolut

**Verifikasi:**
- [ ] Build: `dotnet build`
- [ ] Manual: `curl localhost:3000/sitemap.xml`, `curl localhost:3000/robots.txt`, lihat source beranda

**Dependensi:** Task 2, Task 4 · **File:** `_Layout.cshtml`, `Program.cs`, `wwwroot/og.png` · **Ukuran:** M

---

## Checkpoint: Polish
- [ ] `dotnet build` lolos
- [ ] Review bersama Baim sebelum lanjut

---

## Fase 3: Konten & Rilis

## Task 8: Isi konten asli *(butuh input Baim)*

**Deskripsi:** Ganti semua `TODO` di `Data/Profile.cs`. Taruh `wwwroot/cv.pdf`, gambar proyek di `wwwroot/projects/`, dan `wwwroot/favicon.ico`.

**Kriteria penerimaan:**
- [ ] `grep -n TODO Data/Profile.cs` kosong (kecuali `SiteUrl` jika domain belum ada)
- [ ] "Unduh CV" membuka PDF yang benar
- [ ] Gambar proyek ≤ ~300 KB

**Verifikasi:**
- [ ] Build: `dotnet build`
- [ ] Manual: klik setiap link sosial dan link proyek

**Dependensi:** Task 3, Task 4 · **File:** `Data/Profile.cs`, `wwwroot/*` · **Ukuran:** S

---

## Task 9: Dockerfile + deploy *(butuh akun hosting Baim)*

**Deskripsi:** Dockerfile multi-stage: tahap Node (`npm ci` + `css:build`), tahap SDK (`dotnet publish -c Release`), tahap runtime `mcr.microsoft.com/dotnet/aspnet:10.0`. Push ke GitHub, deploy ke hosting pilihan, lalu isi `Profile.SiteUrl` dengan domain produksi.

**Kriteria penerimaan:**
- [x] `docker build` + `docker run` menampilkan situs secara lokal (diuji dengan PORT=10000 seperti Render, dan tanpa PORT di 8080)
- [ ] Situs live; `/sitemap.xml` produksi memakai domain produksi
- [ ] Pratinjau link (mis. WhatsApp) menampilkan gambar OG

**Verifikasi:**
- [ ] Build: log build hosting hijau
- [ ] Manual: buka situs di HP, cek figur Hero, menu mobile, halaman detail

**Dependensi:** Task 7, Task 8 · **File:** `Dockerfile`, `.dockerignore`, `Data/Profile.cs` · **Ukuran:** S

---

## Checkpoint: Selesai
- [ ] Semua kriteria penerimaan terpenuhi
- [ ] Tidak ada `TODO` tersisa di `Profile.cs`
- [ ] Situs live dan bisa dibagikan
