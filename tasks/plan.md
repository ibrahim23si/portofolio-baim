# Rencana Implementasi: Portofolio Baim

## Ringkasan
Situs sudah berjalan di **ASP.NET Core 10 (Razor Pages, C#)** + Tailwind v4. Sudah ada figur Hairline "laci" di Hero, halaman detail proyek, menu mobile, animasi scroll, dan SEO (Task 0–7). Repo ada di GitHub (`ibrahim23si/portofolio-baim`, public) dan siap dideploy ke Render lewat Docker.

**Perubahan arah (1 Des 2026):** konten tidak lagi diubah lewat kode. Ditambahkan **panel admin** di `/admin` (satu akun, login dengan password) untuk mengelola profil, link sosial, skill, proyek, pengalaman, CV, dan gambar. Data pindah dari `Data/Profile.cs` ke **PostgreSQL di Neon**, dan file upload disimpan di database yang sama.

## Keputusan Arsitektur
- **Razor Pages, dirender di server.** Halaman publik dan admin sama-sama Razor Pages. Admin ada di folder `Pages/Admin` yang dikunci dengan `AuthorizeFolder`. Tanpa SPA dan tanpa API publik.
- **PostgreSQL di Neon (gratis, permanen), lewat EF Core + Npgsql.** Disk Render gratis terhapus setiap deploy/restart, jadi semua data (termasuk file) harus disimpan di luar container. Neon dipilih karena tidak kedaluwarsa (Render Postgres gratis habis setelah 30 hari). Region Neon disamakan dengan Render (Singapore) supaya query cepat.
- **Postgres juga dipakai saat development dan test.** Lokal lewat `docker compose` (Postgres 17), test lewat Testcontainers. Tidak memakai SQLite, supaya perilaku `text[]`, `bytea`, dan unique index sama dengan produksi.
- **Migrasi dan seed otomatis saat startup.** Aplikasi menjalankan `Database.Migrate()`, lalu mengisi data awal dari isi `Profile.cs` sekarang jika tabel masih kosong. Setelah itu `Profile.cs` dihapus, dan konten awal disimpan di `Data/SeedData.cs`.
- **Satu akun admin, tanpa ASP.NET Identity.** Username dan hash password (PBKDF2 dari `PasswordHasher`) dibaca dari konfigurasi, yaitu `Admin__Username` dan `Admin__PasswordHash` di Render. Hash dibuat dengan `dotnet run -- hash-password`. Login memakai cookie, dibatasi rate limiter per IP, dan form dilindungi antiforgery bawaan Razor Pages.
- **Kunci Data Protection disimpan di database.** Tanpa ini, setiap restart Render membuat cookie login dan token form jadi tidak valid.
- **File disimpan di database (`bytea`) dan disajikan di `/files/{id}/{nama}`.** Setiap kali file diganti, id-nya berubah, sehingga file bisa di-cache `immutable`. Batas ukuran: gambar ≤ 2 MB (JPG/PNG/WebP), CV ≤ 5 MB (PDF), dicek dari ekstensi dan signature byte.
- **`SiteUrl` jadi konfigurasi (`Site__Url`), bukan konten.** URL situs adalah properti deployment. Nilainya dipakai untuk canonical, OG, dan sitemap.
- **Gambar OG bisa diupload lewat admin**, dengan fallback ke `wwwroot/og.png`. Membuat gambar OG secara dinamis di server butuh library gambar, terlalu berat untuk sekarang.
- **Tailwind lewat CLI npm, dijalankan oleh MSBuild.** Node hanya dipakai saat build, tidak saat aplikasi berjalan. Kelas di `Pages/Admin` ikut terpindai karena masih di dalam `Pages/`.
- **Figur Hairline memakai kernel apa adanya.** `kernel.js` tidak diubah; `hero-figure.js` adalah host kecil pengganti bench.
- **Deploy ke Render (Docker, `render.yaml`).** Vercel tidak bisa menjalankan ASP.NET Core.
- **Konten diisi lewat admin setelah situs live.** Task 8 berubah dari "edit file" menjadi "isi lewat web".

## Daftar Task
Detail lengkap ada di `tasks/todo.md`.

### Fase 0–2: Situs statis ✅
- [x] Task 0: Migrasi ke ASP.NET Core + figur Hairline di Hero
- [x] Task 1: `git init` + commit awal
- [x] Task 2: Model data proyek (`Slug`, `Details`, `SiteUrl`)
- [x] Task 3: Gambar proyek di kartu
- [x] Task 4: Halaman detail proyek `/projects/{slug}`
- [x] Task 5: Menu mobile (hamburger)
- [x] Task 6: Animasi masuk saat scroll
- [x] Task 7: SEO (meta OG, gambar OG, `sitemap.xml`, `robots.txt`)

### Fase 3: Panel Admin
- [x] Task 10: Database Postgres + seed (tampilan tidak berubah)
- [x] Task 11: Halaman publik membaca dari database
- [x] Task 11b: Figur laci mengikuti jumlah proyek (judul di caption, klik membuka detail)
- [ ] Checkpoint A: situs tampil identik, tapi datanya dari database
- [x] Task 12: Login admin
- [x] Task 13: Penyimpanan dan penyajian file
- [x] Task 14: Admin profil, link sosial, CV, gambar OG
- [x] Checkpoint B: login → ubah email → langsung terlihat di beranda
- [x] Task 15: Admin proyek (tambah/ubah/hapus/urutkan + gambar)
- [x] Task 16: Admin pengalaman dan skill
- [x] Checkpoint C: semua konten bisa dikelola lewat web

### Fase 5: Tampilan, foto, dan gambar pintar (dikerjakan sebelum rilis)
- [x] Task 17: Spike — hapus latar gambar di browser → **lanjut dengan ormbg (uint8, WASM)**, lihat "Hasil Task 17"
- [x] Task 18: Pipeline gambar di server (putar otomatis, buang metadata/GPS, potong sesuai titik fokus, kecilkan, kompres)
- [ ] Task 19: Admin gambar — klik titik fokus, pratinjau potongan, opsi "Hapus latar" (proyek & gambar pratinjau link)
- [ ] Checkpoint D: upload gambar → otomatis rapi di kartu, halaman detail, dan pratinjau link
- [ ] Task 20: Foto profil (baru) — upload + hapus latar, tampil di bagian Tentang
- [ ] Task 21: Tema gelap/terang — default diatur di admin, tombol ☀/☾ untuk pengunjung, tanpa kedip, figur laci ikut
- [ ] Task 22: Lokasi & peta — catatan "bisa remote" dulu, lalu tombol buka peta; lokasi pindah dari Tentang ke Kontak
- [ ] Checkpoint E: semua fitur tampilan bisa diatur dari admin

### Fase 4: Rilis
- [ ] Task 8: Isi konten asli lewat panel admin, **di laptop dulu** *(dilakukan Baim, dibantu)*
- [ ] Task 9: Deploy *(DITUNDA: Render butuh kartu kredit. Kandidat tanpa kartu: Azure for Students + Neon. Konten lokal dipindah ke produksi dengan pg_dump.)*
- [ ] Checkpoint: situs live, konten asli, bisa diperbarui lewat web

## Keputusan Arsitektur — Fase 5
- **Hapus latar dijalankan di browser admin, bukan di server.** Model segmentasi terlalu berat untuk RAM hosting gratis. Model dimuat sekali dari CDN saat fitur dipakai, hasil bisa dipratinjau sebelum disimpan, lalu dikirim ke server sebagai PNG transparan. Hanya model berlisensi Apache-2.0/MIT (mis. keluarga ISNet/U²-Net lewat onnxruntime-web); model non-komersial (RMBG) dan library AGPL tidak dipakai. Pilihan final ditentukan di Task 17.
- **Pengolahan gambar di server dengan ImageSharp** (managed, tanpa library native di Docker). Setiap upload didekode ulang (sekaligus memvalidasi bahwa itu benar gambar), diputar sesuai EXIF, **metadata dibuang** (termasuk lokasi GPS dari foto HP), dipotong ke rasio tujuan di sekitar titik fokus, dikecilkan, dan dikompres (WebP untuk situs; JPEG untuk pratinjau link karena dukungan WebP di aplikasi chat tidak merata). Lisensi Six Labors dicek ulang saat implementasi (gratis untuk proyek open source/pribadi).
- **File asli disimpan**, turunan dibuat dari asli. Mengubah titik fokus tidak perlu upload ulang.
- **Tema lewat variabel CSS.** Token warna Tailwind (`bg-bg`, `text-fg`, …) dibuat punya nilai gelap dan terang; `<html data-theme>` dipasang oleh skrip kecil di `<head>` sebelum halaman digambar (tanpa kedip). Default dari admin (Gelap/Terang/Ikuti perangkat); pilihan pengunjung disimpan di browsernya. Figur Hairline mengikuti lewat atribut tema bawaan kernel.
- **Peta hanya dimuat setelah diklik** (lebih cepat, tidak ada pelacakan pihak ketiga sebelum pengunjung memilih). Sebelum peta, tampil catatan "bisa remote". Admin diingatkan menulis kota, bukan alamat rumah.

## Hasil Task 17 (spike hapus latar, 2 Des 2026)
Diuji di Chromium (Playwright) dengan 4 gambar contoh resmi Transformers.js: foto orang, roti di rak, anjing di rumput, screenshot aplikasi. Library: `@huggingface/transformers@4.3.2` (Apache-2.0), pipeline `background-removal`.

| Model (Hugging Face) | Lisensi (dicek via API HF) | Hasil |
|---|---|---|
| `onnx-community/ormbg-ONNX`, uint8, WASM | Apache-2.0 (asal: `schirrmacher/ormbg` Apache-2.0) | **Dipilih.** Unduh ~44 MB sekali, muat ~4,4 s, proses ~6,4 s/gambar. Orang dan hewan/objek terpisah bersih; rak roti setengah transparan (tidak ada latar jelas); screenshot hanya tersisa teks. |
| `Xenova/modnet`, uint8, WASM | Apache-2.0 | ~1 s/gambar, tapi hanya untuk orang (sisa warna di tepi rambut); objek gagal. |
| `onnx-community/BiRefNet_lite-ONNX` | MIT | WASM: kehabisan memori (bad_alloc). WebGPU fp16/fp32: error shader ONNX Runtime di browser uji. Tidak dipakai. |
| `onnx-community/ISNet-ONNX` | **AGPL-3.0** | Ditolak (lisensi). |
| `briaai/RMBG-1.4` | other (non-komersial) | Ditolak (lisensi). |

Konsekuensi untuk Task 19: hapus latar selalu **opsional** dan **dipratinjau** sebelum disimpan; hint di admin: cocok untuk foto orang/produk, tidak untuk screenshot. WebGPU belum terbukti, jadi tidak diandalkan (bisa dicoba nanti sebagai percepatan dengan fallback WASM). Model dimuat dari Hugging Face (CORS diizinkan), tidak disimpan di repo.

## Risiko dan Mitigasi
| Risiko | Dampak | Mitigasi |
|--------|--------|----------|
| Password admin bocor atau ditebak | Tinggi | Hanya hash yang disimpan, di konfigurasi Render, bukan di repo; rate limit login; cookie `HttpOnly` + `Secure` + `SameSite=Lax`; halaman admin `noindex`. |
| Upload file berbahaya (mis. HTML/SVG berisi script) | Tinggi | Hanya JPG/PNG/WebP/PDF, dicek dari signature byte; `Content-Type` dari whitelist; header `X-Content-Type-Options: nosniff`. SVG tidak diterima. |
| Neon "tidur" saat tidak dipakai, request pertama lambat | Sedang | Wajar di paket gratis (bangun ~1 detik). Render gratis juga tidur, jadi keduanya bangun bersamaan. |
| Lupa password admin | Sedang | Buat hash baru dengan `dotnet run -- hash-password`, ganti `Admin__PasswordHash` di Render, lalu redeploy. Langkahnya dicatat di README. |
| Migrasi gagal saat startup di produksi | Sedang | Migrasi diuji dulu di Testcontainers dan Docker lokal sebelum push. Error muncul di log Render. Migrasi hanya menambah, tidak menghapus. |
| Data hilang karena salah hapus | Sedang | Hapus selalu lewat halaman konfirmasi. Neon menyimpan riwayat (point-in-time restore 24 jam di paket gratis). |
| Query per request membuat halaman lambat | Rendah | Datanya kecil (puluhan baris). Kalau perlu, ditambah cache di memori yang dibersihkan setiap admin menyimpan. |
| Hapus latar di browser lambat/berat atau hasilnya jelek | Sedang | Task 17 (spike) dulu; jika gagal, fitur hapus latar dibatalkan dan sisanya tetap jalan. Opsi selalu bisa tidak dicentang. |
| Lisensi model/library tidak cocok | Sedang | Hanya Apache-2.0/MIT; dicek dari sumber resmi di Task 17/18 dan dicatat di README. |
| Foto HP membocorkan lokasi lewat EXIF GPS | Sedang | Semua metadata dibuang saat pengolahan (Task 18), dengan test. |
| Tema terang membuat kontras jelek | Rendah | Palet terang dicek kontrasnya (WCAG AA) dan dilihat di browser untuk semua halaman. |
| Test butuh Docker berjalan | Rendah | Testcontainers menyalakan container otomatis; kebutuhan ini dicatat di CLAUDE.md. |

## Keputusan dari Baim (2 Des 2026, fitur tampilan)
- Lokasi: tampil sebagai blok lokasi dengan peta ("lokasi saya"); sebelum peta dibuka ada catatan bahwa Baim bisa bekerja remote.
- Tema: mode gelap/terang diatur dari admin + tombol tema untuk pengunjung (tanpa pengaturan warna aksen/font).
- Gambar: dipotong otomatis + titik fokus bisa dipilih; ada opsi hapus latar untuk foto profil (fitur baru), gambar proyek, dan gambar pratinjau link; diproses di browser admin, gratis.

## Keputusan dari Baim (2 Des 2026)
- Deploy ditunda karena Render meminta kartu kredit. Konten diisi lokal dulu (Task 8); saat hosting tersedia, database lokal (termasuk file) dipindah ke produksi dengan `pg_dump`/`psql`. Kandidat hosting tanpa kartu: Azure for Students (email kampus) + Neon; syarat dicek ulang saat itu.

## Keputusan dari Baim (1 Des 2026)
- Figur laci mengikuti jumlah proyek (Task 11b), "dibuat sebagus mungkin": judul proyek di caption, klik kartu membuka detail.
- `contoh.svg` tidak di-seed; kartu tanpa gambar sampai Baim upload lewat admin.
