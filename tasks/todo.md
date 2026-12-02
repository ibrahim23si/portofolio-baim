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

## Fase 3: Panel Admin

Mulai fase ini proyek punya test otomatis: `dotnet test` (butuh Docker berjalan untuk Testcontainers). Setiap task di fase ini menambah test untuk perilakunya.

## Task 10: Database Postgres + seed ✅

**Deskripsi:** Tambah EF Core + Npgsql. Entitas: `SiteProfile` (satu baris), `SocialLink`, `SkillGroup` (item sebagai `text[]`), `Project` (slug unik, tag dan detail sebagai `text[]`, urutan, gambar opsional), `Experience` (poin sebagai `text[]`), `StoredFile` (`bytea`). Migrasi awal, `Migrate()` + seed dari isi `Profile.cs` saat startup jika kosong. `docker-compose.yml` untuk Postgres lokal, connection string di `appsettings.Development.json`. Buat proyek test `tests/Portofolio.Tests` (xUnit + Testcontainers + `WebApplicationFactory`). Halaman publik belum diubah.

**Kriteria penerimaan:**
- [x] `dotnet ef migrations` menghasilkan migrasi awal; aplikasi membuat tabel sendiri di database kosong
- [x] Database kosong terisi data yang sama dengan `Profile.cs` sekarang; menjalankan ulang tidak menggandakan data
- [x] Slug proyek unik di level database

**Verifikasi:**
- [ ] Test: `dotnet test` (seed sekali, idempotent, unique slug ditolak)
- [ ] Build: `dotnet build`
- [ ] Manual: `docker compose up -d` lalu `dotnet run`, cek tabel dengan `psql`

**Dependensi:** Task 7 · **File:** `Portofolio.csproj`, `Data/*.cs`, `Migrations/*`, `Program.cs`, `docker-compose.yml`, `appsettings.Development.json`, `tests/Portofolio.Tests/*` · **Ukuran:** M

---

## Task 11: Halaman publik membaca dari database ✅

**Deskripsi:** Ganti `SiteContent` statis dengan layanan baca (`IContentReader`) yang di-inject ke partial, halaman detail, sitemap, dan layout. `SiteUrl` pindah ke konfigurasi `Site:Url`. Isi `Profile.cs` dipindah ke `Data/SeedData.cs`, lalu `Profile.cs` dihapus.

**Kriteria penerimaan:**
- [x] HTML beranda, halaman detail, sitemap, dan robots identik dengan sebelum perubahan (kecuali hash aset)
- [x] Mengubah satu baris di database langsung terlihat di beranda tanpa restart
- [x] Tidak ada lagi konten yang ditulis di kode C#/Razor selain label UI

**Verifikasi:**
- [ ] Test: beranda menampilkan data seed; `/projects/{slug}` dari database; slug tak dikenal → 404
- [ ] Build: `dotnet build`
- [ ] Manual: diff HTML sebelum/sesudah; ubah email lewat `psql`, muat ulang beranda

**Dependensi:** Task 10 · **File:** `Data/*`, `Pages/Shared/Sections/*`, `Pages/Projects/Detail.cshtml(.cs)`, `Pages/Shared/_Layout.cshtml`, `Seo/SeoEndpoints.cs`, `appsettings.json` · **Ukuran:** M

---

## Task 11b: Figur laci mengikuti proyek ✅

**Deskripsi:** Jumlah kartu di laci = jumlah proyek di database (paling sedikit 1, paling banyak 12 agar tetap terbaca di 240px); kamera menyesuaikan skala supaya laci selalu muat. Caption di bawah figur menampilkan judul proyek yang disentuh, dan klik/tap kartu membuka `/projects/{slug}`. Kartu depan = proyek pertama di urutan admin. Tanpa data (mis. di bench Hairline), figur tetap 7 kartu, jadi `look.mjs` tetap bisa memeriksanya.

**Kriteria penerimaan:**
- [x] 1, 3, 7, dan 12 proyek menghasilkan 1, 3, 7, dan 12 kartu, semuanya di dalam frame
- [x] Hover menampilkan judul proyek yang benar; klik membuka halaman detailnya
- [x] `look.mjs` lolos untuk figur (validator, frame, read-out, console)

**Verifikasi:**
- [ ] Test: beranda mengirim jumlah dan daftar proyek ke figur
- [ ] Build: `dotnet build`
- [ ] Manual: `look.mjs` + Chromium dengan 1/3/7/12 proyek

**Dependensi:** Task 11 · **File:** `wwwroot/hairline/laci.js`, `wwwroot/js/hero-figure.js`, `_Hero.cshtml`, test · **Ukuran:** M

---

## Checkpoint A: Data dari database
- [ ] `dotnet build` dan `dotnet test` lolos
- [ ] Situs tampil identik dengan versi statis
- [ ] Review bersama Baim sebelum lanjut

---

## Task 12: Login admin ✅

**Deskripsi:** Cookie authentication dengan satu akun dari konfigurasi (`Admin:Username`, `Admin:PasswordHash`). Perintah `dotnet run -- hash-password` untuk membuat hash. Halaman `/admin/login`, `/admin` (dasbor kosong), dan logout. `AuthorizeFolder("/Admin")`, rate limit pada POST login, kunci Data Protection disimpan di database, `_AdminLayout` dengan `noindex`.

**Kriteria penerimaan:**
- [x] Pengunjung tanpa login yang membuka `/admin/*` dialihkan ke `/admin/login`
- [x] Password salah ditolak dengan pesan umum; setelah 5 percobaan per menit dari IP yang sama, login diblokir sementara (429)
- [x] Login tetap berlaku setelah aplikasi restart

**Verifikasi:**
- [ ] Test: anonim → redirect; password salah → gagal; password benar → dasbor; logout → kembali anonim; rate limit
- [ ] Build: `dotnet build`
- [ ] Manual: login, restart `dotnet run`, muat ulang `/admin` (masih masuk)

**Dependensi:** Task 10 · **File:** `Program.cs`, `Auth/*`, `Pages/Admin/Login.cshtml(.cs)`, `Pages/Admin/Index.cshtml`, `Pages/Admin/_AdminLayout.cshtml`, test · **Ukuran:** M

---

## Task 13: Penyimpanan dan penyajian file ✅

**Deskripsi:** Layanan `FileStore` untuk menyimpan upload ke `StoredFile` dengan validasi (ekstensi, ukuran, signature byte: JPG/PNG/WebP ≤ 2 MB, PDF ≤ 5 MB). Endpoint `GET /files/{id}/{nama}` dengan `Content-Type` dari whitelist, `Cache-Control: public, max-age=31536000, immutable`, `ETag`, dan `nosniff`.

**Kriteria penerimaan:**
- [x] File valid tersimpan dan bisa diunduh dengan tipe yang benar
- [x] File terlalu besar, ekstensi salah, atau isi tidak cocok dengan ekstensinya (mis. HTML berganti nama `.png`) ditolak dengan pesan berbahasa Indonesia
- [x] Id tak dikenal → 404

**Verifikasi:**
- [ ] Test: tiap kasus validasi; header cache dan nosniff
- [ ] Build: `dotnet build`

**Dependensi:** Task 10 · **File:** `Files/FileStore.cs`, `Files/FileEndpoints.cs`, `Program.cs`, test · **Ukuran:** S

---

## Task 14: Admin profil, link sosial, CV, gambar OG ✅

**Deskripsi:** Halaman `/admin/profil`: ubah nama, panggilan, role, lokasi, tagline, paragraf "Tentang", email; kelola link sosial (tambah, ubah, hapus, urutkan); upload/ganti/hapus CV dan gambar OG. Validasi server-side, pesan error di samping field, notifikasi "Tersimpan". Tombol "Unduh CV" dan meta OG memakai file dari database jika ada. Verifikasi juga batas ukuran request (~6 MB) lewat form upload yang sudah login: belum bisa diuji di Task 13 karena tanpa token antiforgery request sudah ditolak lebih dulu.

**Kriteria penerimaan:**
- [x] Mengubah email lewat admin langsung tampil di section Kontak
- [x] Input tidak valid (email salah, URL bukan http/https, field wajib kosong) ditolak tanpa kehilangan isian lain
- [x] CV yang diupload terbuka dari tombol "Unduh CV"; tanpa CV tombolnya disembunyikan

**Verifikasi:**
- [ ] Test: simpan profil valid/tidak valid; CRUD link sosial; upload CV → tombol mengarah ke `/files/...`
- [ ] Build: `dotnet build`
- [ ] Manual: alur lengkap di browser, desktop dan mobile

**Dependensi:** Task 11, 12, 13 · **File:** `Pages/Admin/Profil*.cshtml(.cs)`, `Data/*`, `_Hero.cshtml`, `_Contact.cshtml`, `_Layout.cshtml`, test · **Ukuran:** M

---

## Checkpoint B: Admin pertama berfungsi
- [x] `dotnet build` dan `dotnet test` lolos
- [x] Login → ubah email → langsung terlihat di beranda
- [ ] Review bersama Baim sebelum lanjut

---

## Task 15: Admin proyek ✅

**Deskripsi:** `/admin/proyek`: daftar (dengan urutan naik/turun), tambah, ubah, hapus (halaman konfirmasi). Field: judul, slug (otomatis dari judul, bisa diubah; huruf kecil, angka, tanda hubung; unik), ringkasan, detail (satu paragraf per baris kosong), tag (dipisah koma), link demo/repo (http/https), gambar (upload/ganti/hapus).

**Kriteria penerimaan:**
- [x] Proyek baru langsung muncul di beranda, di `/projects/{slug}`, dan di sitemap
- [x] Slug duplikat atau tidak valid ditolak dengan pesan yang jelas
- [x] Menghapus proyek juga menghapus gambarnya; urutan di beranda mengikuti urutan di admin

**Verifikasi:**
- [ ] Test: tambah/ubah/hapus/urutkan; validasi slug; gambar ikut terhapus
- [ ] Build: `dotnet build`
- [ ] Manual: tambah proyek bergambar di browser, cek kartu dan halaman detail

**Dependensi:** Checkpoint B · **File:** `Pages/Admin/Proyek/*`, `Data/*`, test · **Ukuran:** M

---

## Task 16: Admin pengalaman dan skill ✅

**Deskripsi:** `/admin/pengalaman` (periode, jabatan, organisasi, poin capaian satu per baris) dan `/admin/skill` (nama grup, item dipisah koma), masing-masing dengan tambah/ubah/hapus/urutkan. Dasbor `/admin` menautkan semua halaman admin dan "Lihat situs".

**Kriteria penerimaan:**
- [x] Perubahan pengalaman dan skill langsung tampil di beranda dengan urutan yang benar
- [x] Field wajib kosong ditolak tanpa kehilangan isian lain
- [x] Hapus selalu lewat halaman konfirmasi

**Verifikasi:**
- [ ] Test: CRUD + urutan untuk keduanya
- [ ] Build: `dotnet build`
- [ ] Manual: alur lengkap di browser

**Dependensi:** Checkpoint B · **File:** `Pages/Admin/Pengalaman/*`, `Pages/Admin/Skill/*`, `Pages/Admin/Index.cshtml`, test · **Ukuran:** M

---

## Checkpoint C: Semua konten bisa dikelola lewat web
- [x] `dotnet build` dan `dotnet test` lolos
- [x] Tidak ada konten yang perlu diubah lewat kode
- [ ] Review bersama Baim sebelum lanjut

---

## Fase 5: Tampilan, foto, dan gambar pintar

## Task 17: Spike — hapus latar di browser ✅

**Deskripsi:** Uji coba terisolasi (halaman admin sementara, tanpa menyimpan apa pun): pilih model segmentasi berlisensi Apache-2.0/MIT yang bisa jalan dengan onnxruntime-web, muat dari CDN, proses 4 contoh (foto orang, foto produk, logo, screenshot), ukur waktu muat model, waktu proses, dan ukuran unduhan, lalu putuskan lanjut atau batal.

**Kriteria penerimaan:**
- [x] Lisensi model dan library tercatat dari sumber resmi (bukan dari ingatan)
- [x] Foto orang dan foto produk menghasilkan PNG transparan yang layak; waktu proses ≤ ~10 detik (diukur di Chromium uji di laptop Baim: ~6,4 s)
- [x] Keputusan lanjut/batal + alasan dicatat di plan.md

**Verifikasi:**
- [x] Manual: hasil 4 contoh dilihat berdampingan (asli vs hasil) di Chromium
- [x] Build: tidak ada perubahan kode (spike di luar repo)

**Dependensi:** Checkpoint C · **File:** tidak ada di repo (halaman spike di scratchpad); hasil di plan.md · **Ukuran:** S

---

## Task 18: Pipeline gambar di server ✅

**Deskripsi:** ImageSharp: dekode ulang setiap upload gambar, putar sesuai EXIF, buang semua metadata, potong ke rasio tujuan di sekitar titik fokus (0–1, default tengah), kecilkan, kompres (WebP untuk situs, JPEG untuk pratinjau link; latar transparan diratakan ke warna tema untuk JPEG). Simpan file asli + turunan; entitas menyimpan titik fokus. Migrasi database. Gambar lama tetap tampil.

**Kriteria penerimaan:**
- [x] Gambar proyek tersimpan 1600×900 (16:9) dan gambar pratinjau 1200×630, apa pun ukuran aslinya, tanpa gepeng
- [x] Metadata EXIF (termasuk GPS) tidak ada di file turunan
- [x] Gambar transparan tetap transparan di WebP; diratakan ke latar di JPEG

**Verifikasi:**
- [ ] Test: ukuran/rasio turunan, titik fokus memengaruhi potongan, EXIF hilang, file rusak ditolak
- [ ] Build: `dotnet build`

**Dependensi:** Task 13 · **File:** `Files/ImagePipeline.cs`, `Files/FileStore.cs`, `Data/Entities.cs`, migrasi, test · **Ukuran:** M

---

## Task 19: Admin gambar — titik fokus, pratinjau, hapus latar

**Deskripsi:** Di form proyek dan profil (gambar pratinjau link): setelah memilih gambar, tampil pratinjau dengan bingkai potongan; klik di gambar untuk memindah titik fokus; centang "Hapus latar" untuk memproses di browser (hasil Task 17) sebelum dikirim. Titik fokus gambar yang sudah ada bisa diubah tanpa upload ulang.

**Kriteria penerimaan:**
- [ ] Klik titik fokus → potongan di situs mengikuti
- [ ] "Hapus latar" menghasilkan gambar transparan yang tersimpan dan tampil benar di kartu
- [ ] Tanpa JS, upload biasa tetap berfungsi (fokus tengah, tanpa hapus latar)

**Verifikasi:**
- [ ] Test: simpan titik fokus, ubah titik fokus gambar lama
- [ ] Manual: alur lengkap di Chromium dengan foto asli

**Dependensi:** Task 17, Task 18 · **File:** `Pages/Admin/Proyek/Edit*`, `Pages/Admin/Profil*`, `wwwroot/js/image-editor.js`, test · **Ukuran:** M

---

## Checkpoint D: Gambar pintar
- [ ] `dotnet build` dan `dotnet test` lolos
- [ ] Upload foto HP sembarang → rapi di kartu, detail, dan pratinjau link
- [ ] Review bersama Baim

---

## Task 20: Foto profil

**Deskripsi:** Field foto profil di `/admin/profil` (potong 4:5 di sekitar titik fokus, opsi hapus latar). Ditampilkan di bagian Tentang (berdampingan dengan teks di desktop, di atas teks di HP); tanpa foto, tata letak seperti sekarang.

**Kriteria penerimaan:**
- [ ] Foto tampil di Tentang dengan `alt` berisi nama; tanpa foto tidak ada ruang kosong
- [ ] Foto berlatar transparan menyatu dengan tema gelap maupun terang
- [ ] Ganti/hapus foto menghapus file lama

**Verifikasi:**
- [ ] Test: upload, ganti, hapus, tampil di beranda
- [ ] Manual: desktop + HP

**Dependensi:** Task 19 · **File:** `Data/Entities.cs`, migrasi, `Pages/Admin/Profil*`, `_About.cshtml`, test · **Ukuran:** S

---

## Task 21: Tema gelap/terang

**Deskripsi:** Pengaturan "Tampilan" di admin: Gelap / Terang / Ikuti perangkat (default situs). Tombol ☀/☾ di navbar untuk pengunjung (pilihan disimpan di browser). Palet terang untuk semua token warna; skrip kecil di `<head>` memasang tema sebelum halaman digambar; figur laci, halaman admin, 404, dan halaman 413 ikut.

**Kriteria penerimaan:**
- [ ] Mengubah default di admin langsung berlaku untuk pengunjung baru; tombol pengunjung menimpanya dan diingat
- [ ] Tidak ada kedipan tema saat halaman dimuat
- [ ] Kontras teks utama dan teks redup memenuhi WCAG AA di kedua tema

**Verifikasi:**
- [ ] Test: default dari admin tampil di HTML; tombol ada dengan label aksesibel
- [ ] Manual: semua halaman di kedua tema, desktop + HP; cek kontras

**Dependensi:** Checkpoint C · **File:** `Styles/app.css`, `_Layout.cshtml`, `_AdminLayout.cshtml`, `_Navbar.cshtml`, `wwwroot/js/theme.js`, `Data/Entities.cs`, migrasi, `Pages/Admin/Tampilan*`, test · **Ukuran:** M

---

## Task 22: Lokasi & peta

**Deskripsi:** Di `/admin/profil`: lokasi (kota), catatan remote (mis. "Terbuka untuk kerja remote dari mana saja"), dan pilihan tampilkan peta. Di situs: blok lokasi di bagian Kontak menampilkan kota + catatan remote dulu, lalu tombol "Lihat peta" yang memuat peta (iframe) hanya setelah diklik. Lokasi dihapus dari bagian Tentang. Admin diingatkan menulis kota, bukan alamat rumah.

**Kriteria penerimaan:**
- [ ] Sebelum diklik tidak ada request ke penyedia peta; setelah diklik peta lokasi tampil
- [ ] Lokasi kosong → blok lokasi tidak tampil sama sekali
- [ ] Catatan remote tampil sebelum peta

**Verifikasi:**
- [ ] Test: blok tampil/tidak sesuai data; tidak ada iframe peta di HTML awal
- [ ] Manual: klik "Lihat peta" di desktop + HP

**Dependensi:** Checkpoint C · **File:** `Data/Entities.cs`, migrasi, `Pages/Admin/Profil*`, `_Contact.cshtml`, `_About.cshtml`, JS kecil, test · **Ukuran:** S

---

## Checkpoint E: Tampilan bisa diatur dari admin
- [ ] `dotnet build` dan `dotnet test` lolos
- [ ] Tema, foto, gambar, dan lokasi diatur dari admin dan tampil benar di kedua tema
- [ ] Review bersama Baim sebelum rilis

---

## Fase 4: Rilis

## Task 9: Deploy *(DITUNDA — Render butuh kartu kredit; lihat plan.md)*

**Deskripsi:** Docker dan repo GitHub sudah siap. Buat project Neon (region Singapore), tambahkan variabel lingkungan di Render (`ConnectionStrings__Default`, `Admin__Username`, `Admin__PasswordHash`, `Site__Url`; dideklarasikan di `render.yaml` dengan `sync: false`), deploy lewat Blueprint, lalu cek produksi.

**Kriteria penerimaan:**
- [x] `docker build` + `docker run` menampilkan situs secara lokal (diuji dengan PORT=10000 seperti Render, dan tanpa PORT di 8080)
- [x] Repo GitHub `ibrahim23si/portofolio-baim` (public) berisi semua commit
- [x] `render.yaml` mendeklarasikan semua variabel (sync: false), health check `/healthz` tanpa database; simulasi Production di Docker lolos
- [ ] Situs live; migrasi dan seed berjalan di Neon; `/sitemap.xml` memakai domain produksi
- [ ] Login admin berfungsi di produksi dan tetap berlaku setelah redeploy
- [ ] Pratinjau link (mis. WhatsApp) menampilkan gambar OG

**Verifikasi:**
- [ ] Build: log build dan deploy Render hijau
- [ ] Manual: buka situs di HP; login admin; ubah satu teks dan lihat hasilnya

**Dependensi:** Checkpoint C · **File:** `render.yaml`, `README.md` · **Ukuran:** S

---

## Task 8: Isi konten asli lewat panel admin *(dilakukan Baim, dibantu)*

**Deskripsi:** Isi email, link sosial, deskripsi proyek, pengalaman, CV, dan gambar proyek lewat `/admin` **di laptop** (database lokal). Saat deploy, database lokal dipindah ke produksi dengan `pg_dump`. Tidak ada perubahan kode.

**Kriteria penerimaan:**
- [ ] Tidak ada teks `TODO` yang tampil di situs
- [ ] "Unduh CV" membuka PDF yang benar
- [ ] Setiap proyek punya gambar

**Verifikasi:**
- [ ] Manual: klik setiap link sosial dan link proyek di situs produksi

**Dependensi:** Checkpoint C · **File:** tidak ada (data di Postgres lokal, nanti dipindah) · **Ukuran:** S

---

## Checkpoint: Selesai
- [ ] Semua kriteria penerimaan terpenuhi
- [ ] Situs live, konten asli, bisa diperbarui lewat web
