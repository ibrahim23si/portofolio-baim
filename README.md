# Portofolio Baim

Website portofolio pribadi dengan ASP.NET Core (Razor Pages, C#) + Tailwind CSS, dengan figur garis isometrik interaktif (Hairline) di bagian Hero.

## Menjalankan

Butuh .NET SDK 10, Node.js (hanya untuk Tailwind), dan Docker (untuk PostgreSQL lokal dan test).

```bash
npm install
docker compose up -d     # PostgreSQL lokal di port 5433
dotnet watch
```

Saat pertama dijalankan, aplikasi membuat tabel dan mengisi konten awal sendiri.

Test: `dotnet test tests/Portofolio.Tests`

Buka http://localhost:3000. Saat mengubah class Tailwind, jalankan juga `npm run css:watch`.

## Panel admin

Konten dikelola di `/admin` (satu akun). Username dan **hash** password dibaca dari konfigurasi, tidak pernah dari repo. Jangan pernah menulis password di file atau di chat.

**Di laptop** (sekali saja; disimpan di folder profil user, di luar repo):

```bash
dotnet run -- set-admin
```

Ketik username (Enter = `baim`) lalu password minimal 12 karakter dua kali. Huruf tidak tampil saat diketik, itu normal. Setelah itu restart `dotnet watch` dan login di http://localhost:3000/admin.

**Di Render:** buat hash dengan `dotnet run -- hash-password`, lalu isi variabel lingkungan `Admin__Username` dan `Admin__PasswordHash` (isi dengan **hash**-nya, bukan password).

Lupa password? Jalankan lagi perintah di atas (lokal) atau ganti `Admin__PasswordHash` (Render), lalu restart.
Login dibatasi 5 percobaan per menit per IP. Jika yang terisi ternyata bukan hash, aplikasi menulis peringatan di log saat start.

## Mengubah konten

Konten disimpan di database PostgreSQL dan (setelah panel admin selesai) diubah lewat `/admin`, bukan lewat kode. Lihat `CLAUDE.md` untuk struktur dan perintah lainnya.

## Deploy (Render + Neon)

1. **Neon** (database, gratis): daftar di neon.tech → buat project, region **AWS Asia Pacific (Singapore)** → salin connection string (**matikan "Connection pooling"**; bentuknya `postgresql://…@ep-….ap-southeast-1.aws.neon.tech/neondb?sslmode=require`).
2. **Hash password admin**: `dotnet run -- hash-password` (simpan hasilnya; jangan pernah kirim password-nya ke siapa pun).
3. **Render**: New → **Blueprint** → pilih repo ini. Render membaca `render.yaml` dan menanyakan:
   - `ConnectionStrings__Default`: connection string Neon (tempel apa adanya)
   - `Admin__Username`: mis. `baim`
   - `Admin__PasswordHash`: hasil langkah 2
   - `Site__Url`: `https://portofolio-baim.onrender.com` (sesuaikan jika Render memberi nama lain; bisa diubah setelah deploy)
4. Tunggu status **Live** (build pertama 5–10 menit). Saat pertama jalan, aplikasi membuat tabel dan mengisi konten awal sendiri.
5. Buka `https://…onrender.com/admin`, login, isi konten asli.

Setiap `git push` ke `main` memicu deploy ulang otomatis. Paket gratis Render tidur setelah ~15 menit sepi; kunjungan pertama sesudahnya butuh ~30–60 detik.

## Lisensi pihak ketiga

- **SixLabors.ImageSharp** (pengolahan gambar): Six Labors Split License. Gratis dengan syarat Apache-2.0 untuk perorangan/usaha dengan omzet < 1 juta USD per tahun (atau software open source). Periksa ulang jika dipakai untuk usaha yang lebih besar.
- **Transformers.js** (Apache-2.0) dan model **ormbg** (`onnx-community/ormbg-ONNX`, Apache-2.0): penghapus latar di browser admin (Fase 5).

