using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Portofolio.Files;

/// <summary>Tempat gambar ditampilkan; menentukan ukuran dan format versi tampil.</summary>
public enum ImageUsage
{
    /// <summary>Kartu & halaman proyek: 1600×900 (16:9), WebP (transparansi dipertahankan).</summary>
    ProjectCard,
    /// <summary>Pratinjau link (Open Graph): 1200×630, JPEG (aplikasi chat tidak selalu mendukung WebP).</summary>
    OgImage,
    /// <summary>Foto profil: 800×1000 (4:5), WebP (transparansi dipertahankan).</summary>
    ProfilePhoto,
}

/// <summary>Hasil olahan: isi file, Content-Type, ekstensi, ukuran piksel.</summary>
public sealed record ProcessedImage(byte[] Bytes, string ContentType, string Extension, int Width, int Height);

/// <summary>
/// Pengolahan gambar upload: dekode ulang (sekaligus validasi), putar sesuai EXIF, buang semua metadata
/// (termasuk lokasi GPS dari foto HP), potong ke rasio tujuan di sekitar titik fokus, kecilkan, kompres.
/// </summary>
public static class ImagePipeline
{
    /// <summary>Sisi terpanjang file master (sumber untuk semua versi tampil).</summary>
    public const int MasterMaxSide = 2560;

    /// <summary>Sisi terpendek master minimal ini (jika gambar asli cukup besar), agar semua versi tampil tetap tajam.</summary>
    public const int MasterMinShortSide = 1080;

    /// <summary>Batas piksel sebelum didekode, mencegah "bom dekompresi" menghabiskan memori server.</summary>
    public const long MaxPixels = 40_000_000;

    /// <summary>Warna latar untuk meratakan transparansi di JPEG (sama dengan --color-bg tema gelap).</summary>
    public static readonly Color DefaultFlatten = Color.ParseHex("0b0d10");

    public static (int Width, int Height) TargetSize(ImageUsage usage) => usage switch
    {
        ImageUsage.ProjectCard => (1600, 900),
        ImageUsage.OgImage => (1200, 630),
        ImageUsage.ProfilePhoto => (800, 1000),
        _ => throw new ArgumentOutOfRangeException(nameof(usage)),
    };

    /// <summary>
    /// Buat master dari upload: diputar sesuai EXIF, metadata dibuang, sisi terpanjang ≤ <see cref="MasterMaxSide"/>, WebP
    /// kualitas tinggi. Melempar <see cref="InvalidImageException"/> jika bukan gambar yang bisa dibaca atau terlalu besar.
    /// </summary>
    public static ProcessedImage CreateMaster(byte[] upload)
    {
        using var image = Load(upload);
        // Sisi terpanjang ≤ 2560, tetapi sisi terpendek jangan sampai < 1080 (panorama tetap cukup tajam untuk 1200×630).
        var longest = Math.Max(image.Width, image.Height);
        var shortest = Math.Min(image.Width, image.Height);
        var scale = Math.Min(1.0, MasterMaxSide / (double)longest);
        if (shortest * scale < MasterMinShortSide)
        {
            scale = Math.Min(1.0, MasterMinShortSide / (double)shortest);
        }
        if (scale < 1.0)
        {
            image.Mutate(x => x.Resize((int)Math.Round(image.Width * scale), (int)Math.Round(image.Height * scale), KnownResamplers.Lanczos3));
        }
        return Encode(image, webp: true, quality: 90, flatten: null);
    }

    /// <summary>
    /// Buat versi tampil dari master: potong ke rasio tujuan dengan titik fokus (0–1; 0,5 = tengah) sedekat mungkin
    /// dengan tengah potongan, lalu kecilkan (tidak pernah diperbesar).
    /// </summary>
    public static ProcessedImage CreateDisplay(byte[] master, ImageUsage usage, float focusX = 0.5f, float focusY = 0.5f, Color? flatten = null)
    {
        using var image = Load(master);
        var (tw, th) = TargetSize(usage);
        var crop = CropRectangle(image.Width, image.Height, tw / (double)th, focusX, focusY);
        image.Mutate(x =>
        {
            x.Crop(crop);
            if (crop.Width > tw)
            {
                x.Resize(tw, th, KnownResamplers.Lanczos3);
            }
        });

        return usage == ImageUsage.OgImage
            ? Encode(image, webp: false, quality: 85, flatten: flatten ?? DefaultFlatten)
            : Encode(image, webp: true, quality: 82, flatten: null);
    }

    /// <summary>
    /// Potongan terbesar dengan rasio <paramref name="ratio"/> (lebar/tinggi) yang muat di gambar, digeser agar titik fokus
    /// sedekat mungkin dengan tengahnya tanpa keluar dari gambar.
    /// </summary>
    public static Rectangle CropRectangle(int width, int height, double ratio, float focusX, float focusY)
    {
        int cw, ch;
        if (width / (double)height > ratio)
        {
            ch = height;
            cw = Math.Min(width, (int)Math.Round(height * ratio));
        }
        else
        {
            cw = width;
            ch = Math.Min(height, (int)Math.Round(width / ratio));
        }

        var fx = Math.Clamp(focusX, 0f, 1f) * width;
        var fy = Math.Clamp(focusY, 0f, 1f) * height;
        var x = (int)Math.Round(Math.Clamp(fx - cw / 2.0, 0, width - cw));
        var y = (int)Math.Round(Math.Clamp(fy - ch / 2.0, 0, height - ch));
        return new Rectangle(x, y, cw, ch);
    }

    private static Image<Rgba32> Load(byte[] bytes)
    {
        ImageInfo info;
        try
        {
            info = Image.Identify(bytes);
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
        {
            throw new InvalidImageException("File tidak bisa dibaca sebagai gambar.", ex);
        }
        if ((long)info.Width * info.Height > MaxPixels)
        {
            throw new InvalidImageException($"Gambar terlalu besar ({info.Width}×{info.Height} piksel). Maksimal 40 megapiksel.");
        }

        Image<Rgba32> image;
        try
        {
            image = Image.Load<Rgba32>(bytes);
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
        {
            throw new InvalidImageException("File tidak bisa dibaca sebagai gambar (mungkin rusak).", ex);
        }

        // Putar sesuai EXIF dulu (foto HP sering tersimpan miring), baru buang semua metadata.
        image.Mutate(x => x.AutoOrient());
        image.Metadata.ExifProfile = null;
        image.Metadata.IptcProfile = null;
        image.Metadata.XmpProfile = null;
        image.Metadata.IccProfile = null;
        image.Metadata.CicpProfile = null;
        return image;
    }

    private static ProcessedImage Encode(Image<Rgba32> image, bool webp, int quality, Color? flatten)
    {
        if (flatten is { } bg)
        {
            image.Mutate(x => x.BackgroundColor(bg));
        }

        using var ms = new MemoryStream();
        if (webp)
        {
            image.SaveAsWebp(ms, new WebpEncoder { Quality = quality, FileFormat = WebpFileFormatType.Lossy, SkipMetadata = true });
            return new(ms.ToArray(), "image/webp", ".webp", image.Width, image.Height);
        }

        image.SaveAsJpeg(ms, new JpegEncoder { Quality = quality, SkipMetadata = true });
        return new(ms.ToArray(), "image/jpeg", ".jpg", image.Width, image.Height);
    }
}

/// <summary>Upload yang tidak bisa diproses sebagai gambar; pesan untuk ditampilkan ke admin.</summary>
public sealed class InvalidImageException(string message, Exception? inner = null) : Exception(message, inner);
