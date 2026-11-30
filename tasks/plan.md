# Rencana Implementasi: Roadmap Portofolio Baim

## Ringkasan
Situs sudah dipindah dari Next.js ke **ASP.NET Core 10 (Razor Pages, C#)** dengan Tailwind v4 lewat CLI. Hero sekarang memuat figur Hairline "laci": laci katalog berisi tujuh kartu proyek, dan kartu di bawah kursor terangkat. Sisa roadmap: gambar proyek, halaman detail, menu mobile, animasi masuk, SEO, konten asli, deploy. Belum ada test, jadi verifikasi = `dotnet build` + cek manual di `dotnet watch`.

## Keputusan Arsitektur
- **Razor Pages, bukan MVC atau Blazor.** Situs ini halaman statis yang dirender di server; Razor Pages paling dekat dengan model Next.js sebelumnya (satu file per halaman, partial per section) tanpa runtime client.
- **Konten tetap satu file.** `Data/Profile.cs` berisi `record` yang immutable dan static. Mengubah konten = mengubah satu file, persis seperti `profile.ts`.
- **Tailwind lewat CLI npm, dijalankan oleh MSBuild.** `dotnet build` memanggil `npm run css:build` (jika `node_modules` ada). Node hanya dipakai saat build, tidak saat aplikasi berjalan. `site.css` tidak di-commit.
- **Figur Hairline memakai kernel apa adanya.** `kernel.js` disalin tanpa perubahan; `hero-figure.js` adalah host kecil pengganti bench (tanpa slider/play). Tema gelap dipaksa dengan `data-hairline-theme="dark"`, dan warna diselaraskan lewat variabel `--hairline-*` di `Styles/app.css`.
- **Konten diisi belakangan.** Semua UI punya fallback placeholder, jadi kode tidak terblokir oleh data dari Baim.
- **Tanpa Vercel.** Vercel tidak menjalankan ASP.NET Core. Target deploy diganti ke container (Dockerfile) di Render/Railway/Fly.io atau Azure App Service. Lihat Pertanyaan Terbuka.
- **Kode Next.js diarsipkan di `legacy-nextjs/`, tidak dihapus**, karena folder ini belum jadi repo git.

## Daftar Task
Detail lengkap ada di `tasks/todo.md`.

### Fase 0: Fondasi
- [x] Task 0: Migrasi ke ASP.NET Core + figur Hairline di Hero
- [x] Task 1: `git init` + commit awal
- [x] Task 2: Model data proyek (`Slug`, `Details`, `SiteUrl`)

### Checkpoint: Fondasi
- [ ] `dotnet build` lolos, halaman utama tampil sama

### Fase 1: Fitur Inti
- [x] Task 3: Gambar proyek di kartu
- [x] Task 4: Halaman detail proyek `/projects/{slug}`
- [x] Task 5: Menu mobile (hamburger)

### Checkpoint: Fitur Inti
- [ ] Alur kartu → detail → kembali berjalan di desktop & mobile

### Fase 2: Polish
- [x] Task 6: Animasi masuk saat scroll
- [ ] Task 7: SEO (meta OG, gambar OG, `sitemap.xml`, `robots.txt`)

### Checkpoint: Polish
- [ ] Build lolos, `/sitemap.xml` dan `/robots.txt` merespons

### Fase 3: Konten & Rilis
- [ ] Task 8: Isi konten asli + `cv.pdf` + gambar proyek *(butuh input Baim)*
- [ ] Task 9: Dockerfile + deploy *(butuh akun hosting Baim)*

### Checkpoint: Selesai
- [ ] Tidak ada `TODO` tersisa di `Profile.cs`, situs live

## Risiko dan Mitigasi
| Risiko | Dampak | Mitigasi |
|--------|--------|----------|
| Kelas Tailwind baru tidak muncul karena file di luar `@source` | Sedang | Tulis kelas hanya di `Pages/` atau `TagHelpers/`; tambah `@source` jika ada folder baru. |
| `site.css` belum ada saat build tanpa `node_modules` (mis. di CI) | Sedang | Dockerfile menjalankan `npm ci` sebelum `dotnet publish`. |
| Figur Hairline terbaca sebagai hiasan oleh pembaca layar | Rendah | Stage punya `role="img"` + `aria-label`; read-out disembunyikan dari pembaca layar. |
| Kartu di figur (7) tidak sama dengan jumlah proyek (3) | Rendah | Figur bersifat ilustratif; bisa disamakan nanti dengan mengubah `N` di `laci.js` lalu menjalankan `look.mjs`. |
| `siteUrl` belum diketahui sebelum deploy | Sedang | Placeholder di `Profile.cs`, diperbarui di Task 9. |

## Pertanyaan Terbuka
- Hosting: Render (gratis, Docker) atau Azure App Service (gratis untuk mahasiswa lewat Azure for Students)?
- Domain: subdomain bawaan hosting, atau domain sendiri?
- Slug proyek: `koperasi-merah-putih`, `aplikasi-kotlin`, `dashboard-bi`?
- Haruskah kartu di figur bisa diklik untuk membuka halaman detail proyek (setelah Task 4)?
