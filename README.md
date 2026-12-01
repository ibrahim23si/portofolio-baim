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

## Mengubah konten

Konten disimpan di database PostgreSQL dan (setelah panel admin selesai) diubah lewat `/admin`, bukan lewat kode. Lihat `CLAUDE.md` untuk struktur dan perintah lainnya.
