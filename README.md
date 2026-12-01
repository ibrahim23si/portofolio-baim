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

Konten dikelola di `/admin` (satu akun). Username dan **hash** password dibaca dari konfigurasi, tidak pernah dari repo.

1. Buat hash password (minimal 12 karakter; password tidak tampil saat diketik):

   ```bash
   dotnet run -- hash-password
   ```

2. Simpan di laptop (disimpan di folder profil user, di luar repo):

   ```bash
   dotnet user-secrets set "Admin:Username" "baim"
   dotnet user-secrets set "Admin:PasswordHash" "<hash dari langkah 1>"
   ```

3. Di Render: isi variabel lingkungan `Admin__Username` dan `Admin__PasswordHash` dengan nilai yang sama.

Lupa password? Ulangi langkah 1, ganti `Admin:PasswordHash` (lokal) atau `Admin__PasswordHash` (Render), lalu restart.
Login dibatasi 5 percobaan per menit per IP.

## Mengubah konten

Konten disimpan di database PostgreSQL dan (setelah panel admin selesai) diubah lewat `/admin`, bukan lewat kode. Lihat `CLAUDE.md` untuk struktur dan perintah lainnya.
