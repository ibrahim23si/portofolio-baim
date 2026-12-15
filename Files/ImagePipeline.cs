using SkiaSharp;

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

/// <summary>Area potongan dalam piksel.</summary>
public readonly record struct CropBox(int X, int Y, int Width, int Height);

/// <summary>
/// Pengolahan gambar upload (SkiaSharp, MIT): dekode ulang (sekaligus validasi), putar sesuai EXIF, buang semua metadata
/// (termasuk lokasi GPS dari foto HP), potong ke rasio tujuan di sekitar titik fokus, kecilkan, kompres.
/// Metadata hilang karena gambar ditulis ulang dari piksel saja: encoder Skia tidak menulis EXIF/XMP/IPTC, dan bitmap
/// keluaran tidak membawa profil warna (piksel sudah dikonversi ke sRGB saat dekode).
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
    public static readonly SKColor DefaultFlatten = new(0x0b, 0x0d, 0x10);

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

        using var result = scale < 1.0
            ? Resize(image, (int)Math.Round(image.Width * scale), (int)Math.Round(image.Height * scale))
            : Copy(image);
        return EncodeWebp(result, quality: 90);
    }

    /// <summary>
    /// Buat versi tampil dari master: potong ke rasio tujuan dengan titik fokus (0–1; 0,5 = tengah) sedekat mungkin
    /// dengan tengah potongan, lalu kecilkan (tidak pernah diperbesar).
    /// </summary>
    public static ProcessedImage CreateDisplay(byte[] master, ImageUsage usage, float focusX = 0.5f, float focusY = 0.5f, SKColor? flatten = null)
    {
        using var image = Load(master);
        var (tw, th) = TargetSize(usage);
        var crop = CropRectangle(image.Width, image.Height, tw / (double)th, focusX, focusY);
        using var cropped = new SKBitmap();
        if (!image.ExtractSubset(cropped, SKRectI.Create(crop.X, crop.Y, crop.Width, crop.Height)))
        {
            throw new InvalidOperationException("Potongan gambar di luar batas.");
        }
        using var result = crop.Width > tw ? Resize(cropped, tw, th) : Copy(cropped);

        return usage == ImageUsage.OgImage
            ? EncodeJpeg(result, quality: 85, flatten ?? DefaultFlatten)
            : EncodeWebp(result, quality: 82);
    }

    /// <summary>
    /// Potongan terbesar dengan rasio <paramref name="ratio"/> (lebar/tinggi) yang muat di gambar, digeser agar titik fokus
    /// sedekat mungkin dengan tengahnya tanpa keluar dari gambar.
    /// </summary>
    public static CropBox CropRectangle(int width, int height, double ratio, float focusX, float focusY)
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
        return new CropBox(x, y, cw, ch);
    }

    /// <summary>Dekode ke RGBA sRGB, lalu putar sesuai orientasi EXIF. Hasilnya tidak membawa metadata apa pun.</summary>
    private static SKBitmap Load(byte[] bytes)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data)
            ?? throw new InvalidImageException("File tidak bisa dibaca sebagai gambar.");
        var (w, h) = (codec.Info.Width, codec.Info.Height);
        if (w <= 0 || h <= 0)
        {
            throw new InvalidImageException("File tidak bisa dibaca sebagai gambar.");
        }
        if ((long)w * h > MaxPixels)
        {
            throw new InvalidImageException($"Gambar terlalu besar ({w}×{h} piksel). Maksimal 40 megapiksel.");
        }

        // Profil warna (mis. Display P3 dari iPhone) dikonversi ke sRGB di sini, lalu dibuang.
        var info = new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul, SKColorSpace.CreateSrgb());
        var decoded = new SKBitmap(info);
        var result = codec.GetPixels(info, decoded.GetPixels());
        if (result != SKCodecResult.Success)
        {
            decoded.Dispose();
            throw new InvalidImageException("File tidak bisa dibaca sebagai gambar (mungkin rusak).");
        }

        using (decoded)
        {
            return Orient(decoded, codec.EncodedOrigin);
        }
    }

    /// <summary>
    /// Salin ke bitmap baru tanpa profil warna sambil menerapkan orientasi EXIF (foto HP sering tersimpan miring).
    /// x' = ScaleX·x + SkewX·y + TransX; y' = SkewY·x + ScaleY·y + TransY.
    /// </summary>
    private static SKBitmap Orient(SKBitmap src, SKEncodedOrigin origin)
    {
        float w = src.Width, h = src.Height;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),     // cermin horizontal
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1), // putar 180°
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),   // cermin vertikal
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),       // transpose
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),     // putar 90° searah jarum jam
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1), // transverse
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),   // putar 90° berlawanan arah
            _ => SKMatrix.Identity,
        };

        var output = NewBitmap(swap ? src.Height : src.Width, swap ? src.Width : src.Height);
        using var canvas = new SKCanvas(output);
        canvas.SetMatrix(matrix);
        using var image = SKImage.FromBitmap(src);
        using var paint = new SKPaint { BlendMode = SKBlendMode.Src };
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), paint);
        return output;
    }

    /// <summary>
    /// Kecilkan dengan kualitas tinggi: dibagi dua berulang (linear) sampai skala ≥ 0,5, lalu satu langkah kubik (Mitchell).
    /// Satu langkah kubik saja dari gambar yang jauh lebih besar akan bergerigi (aliasing).
    /// </summary>
    private static SKBitmap Resize(SKBitmap src, int width, int height)
    {
        var current = src;
        while (current.Width / 2 >= width && current.Height / 2 >= height)
        {
            var half = Draw(current, current.Width / 2, current.Height / 2, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
            if (!ReferenceEquals(current, src)) current.Dispose();
            current = half;
        }

        var result = Draw(current, width, height, new SKSamplingOptions(SKCubicResampler.Mitchell));
        if (!ReferenceEquals(current, src)) current.Dispose();
        return result;
    }

    private static SKBitmap Copy(SKBitmap src) =>
        Draw(src, src.Width, src.Height, new SKSamplingOptions(SKFilterMode.Nearest));

    private static SKBitmap Draw(SKBitmap src, int width, int height, SKSamplingOptions sampling)
    {
        var output = NewBitmap(width, height);
        using var canvas = new SKCanvas(output);
        using var image = SKImage.FromBitmap(src);
        using var paint = new SKPaint { BlendMode = SKBlendMode.Src };
        canvas.DrawImage(image, SKRect.Create(width, height), sampling, paint);
        return output;
    }

    /// <summary>Bitmap kosong (transparan) tanpa profil warna, supaya encoder tidak menulis ICC.</summary>
    private static SKBitmap NewBitmap(int width, int height) =>
        new(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));

    private static ProcessedImage EncodeWebp(SKBitmap bitmap, int quality)
    {
        using var pixmap = bitmap.PeekPixels();
        using var data = pixmap.Encode(new SKWebpEncoderOptions(SKWebpEncoderCompression.Lossy, quality))
            ?? throw new InvalidOperationException("Gagal menyimpan WebP.");
        return new(data.ToArray(), "image/webp", ".webp", bitmap.Width, bitmap.Height);
    }

    /// <summary>JPEG tidak punya transparansi: ratakan di atas <paramref name="background"/> dulu.</summary>
    private static ProcessedImage EncodeJpeg(SKBitmap bitmap, int quality, SKColor background)
    {
        using var flat = new SKBitmap(new SKImageInfo(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        using (var canvas = new SKCanvas(flat))
        using (var image = SKImage.FromBitmap(bitmap))
        {
            canvas.Clear(background);
            canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
        }

        using var pixmap = flat.PeekPixels();
        using var data = pixmap.Encode(new SKJpegEncoderOptions(quality, SKJpegEncoderDownsample.Downsample420, SKJpegEncoderAlphaOption.Ignore))
            ?? throw new InvalidOperationException("Gagal menyimpan JPEG.");
        return new(data.ToArray(), "image/jpeg", ".jpg", bitmap.Width, bitmap.Height);
    }
}

/// <summary>Upload yang tidak bisa diproses sebagai gambar; pesan untuk ditampilkan ke admin.</summary>
public sealed class InvalidImageException(string message, Exception? inner = null) : Exception(message, inner);
