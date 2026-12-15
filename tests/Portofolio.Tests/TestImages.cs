using System.Buffers.Binary;
using System.Text;
using SkiaSharp;

namespace Portofolio.Tests;

/// <summary>Gambar asli (bisa didekode) untuk test, dibuat dengan SkiaSharp, plus pembaca piksel dan metadata.</summary>
public static class TestImages
{
    public static byte[] Png(int width = 400, int height = 300, string hex = "e5484d") =>
        Save(Filled(width, height, SKColor.Parse(hex)));

    /// <summary>Kiri merah, kanan biru: untuk menguji arah potongan titik fokus.</summary>
    public static byte[] SplitPng(int width = 1000, int height = 300)
    {
        var bmp = Filled(width, height, SKColors.Blue);
        FillRect(bmp, 0, 0, width / 2, height, SKColors.Red);
        return Save(bmp);
    }

    /// <summary>PNG dengan latar transparan dan kotak merah di tengah (seperti hasil hapus latar).</summary>
    public static byte[] TransparentPng(int width = 800, int height = 450)
    {
        var bmp = Filled(width, height, SKColors.Transparent);
        FillRect(bmp, width / 4, height / 4, width / 2, height / 2, SKColors.Red);
        return Save(bmp);
    }

    /// <summary>JPEG 200×100 dengan EXIF: orientasi 6 (diputar 90°), merek kamera "HP Uji", dan koordinat GPS.</summary>
    public static byte[] JpegWithGpsAndRotation()
    {
        using var bmp = Filled(200, 100, SKColors.Green);
        using var pixmap = bmp.PeekPixels();
        using var data = pixmap.Encode(new SKJpegEncoderOptions(90, SKJpegEncoderDownsample.Downsample420, SKJpegEncoderAlphaOption.Ignore))
            ?? throw new InvalidOperationException("Gagal membuat JPEG uji.");
        var jpeg = data.ToArray();

        var app1 = ExifSegment();
        // Sisipkan APP1 (EXIF) tepat setelah SOI (FF D8).
        return [.. jpeg[..2], .. app1, .. jpeg[2..]];
    }

    /// <summary>Dekode untuk membaca piksel (GetPixel memberi warna tanpa premultiply).</summary>
    public static SKBitmap Decode(byte[] bytes) =>
        SKBitmap.Decode(bytes) ?? throw new InvalidOperationException("Bukan gambar.");

    public static (int Width, int Height) Size(byte[] bytes)
    {
        using var codec = SKCodec.Create(new MemoryStream(bytes)) ?? throw new InvalidOperationException("Bukan gambar.");
        return (codec.Info.Width, codec.Info.Height);
    }

    /// <summary>
    /// Blok metadata di file JPEG (APP1 = EXIF/XMP, APP2 = ICC, APP13 = IPTC) atau WebP (chunk EXIF, XMP, ICCP).
    /// Kosong = tidak ada metadata.
    /// </summary>
    public static IReadOnlyList<string> MetadataBlocks(byte[] bytes)
    {
        var found = new List<string>();
        if (bytes is [0xFF, 0xD8, ..])
        {
            var i = 2;
            while (i + 4 <= bytes.Length && bytes[i] == 0xFF)
            {
                var marker = bytes[i + 1];
                if (marker == 0xDA) break; // awal data gambar
                var length = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(i + 2));
                if (marker is 0xE1 or 0xE2 or 0xED) found.Add($"APP{marker - 0xE0}");
                i += 2 + length;
            }
            return found;
        }

        if (bytes.Length >= 12 && Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" && Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP")
        {
            var i = 12;
            while (i + 8 <= bytes.Length)
            {
                var fourcc = Encoding.ASCII.GetString(bytes, i, 4);
                var size = (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i + 4));
                if (fourcc is "EXIF" or "XMP " or "ICCP") found.Add(fourcc.Trim());
                i += 8 + size + (size & 1);
            }
            return found;
        }

        throw new InvalidOperationException("Bukan JPEG atau WebP.");
    }

    /// <summary>
    /// Segmen APP1 berisi TIFF little-endian: IFD0 (Make, Orientation = 6, penunjuk GPS) dan IFD GPS
    /// (0°30'0" N, 101°26'0" E). Offset dihitung dari awal header TIFF.
    /// </summary>
    private static byte[] ExifSegment()
    {
        var tiff = new byte[160];
        void U16(int at, int v) => BinaryPrimitives.WriteUInt16LittleEndian(tiff.AsSpan(at), (ushort)v);
        void U32(int at, uint v) => BinaryPrimitives.WriteUInt32LittleEndian(tiff.AsSpan(at), v);
        void Entry(int at, int tag, int type, uint count, uint value) { U16(at, tag); U16(at + 2, type); U32(at + 4, count); U32(at + 8, value); }
        void Rationals(int at, params uint[] whole) { for (var k = 0; k < whole.Length; k++) { U32(at + k * 8, whole[k]); U32(at + k * 8 + 4, 1); } }

        "II"u8.CopyTo(tiff); U16(2, 42); U32(4, 8);

        // IFD0 di offset 8: 3 entri (2 + 36 byte) + offset IFD berikutnya (4 byte) → berakhir di 50.
        U16(8, 3);
        Entry(10, 0x010F, 2, 7, 50);  // Make (ASCII) → "HP Uji\0" di offset 50
        Entry(22, 0x0112, 3, 1, 6);   // Orientation = 6
        Entry(34, 0x8825, 4, 1, 58);  // GPS IFD di offset 58
        U32(46, 0);
        "HP Uji\0"u8.CopyTo(tiff.AsSpan(50));

        // IFD GPS di offset 58: 4 entri → berakhir di 112; rasional lintang di 112, bujur di 136.
        U16(58, 4);
        Entry(60, 1, 2, 2, 'N');       // GPSLatitudeRef
        Entry(72, 2, 5, 3, 112);       // GPSLatitude
        Entry(84, 3, 2, 2, 'E');       // GPSLongitudeRef
        Entry(96, 4, 5, 3, 136);       // GPSLongitude
        U32(108, 0);
        Rationals(112, 0, 30, 0);
        Rationals(136, 101, 26, 0);

        byte[] payload = [.. "Exif\0\0"u8, .. tiff];
        var length = payload.Length + 2;
        return [0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. payload];
    }

    private static SKBitmap Filled(int width, int height, SKColor color)
    {
        var bmp = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        bmp.Erase(color);
        return bmp;
    }

    private static void FillRect(SKBitmap bmp, int x0, int y0, int w, int h, SKColor color)
    {
        using var canvas = new SKCanvas(bmp);
        using var paint = new SKPaint { Color = color, BlendMode = SKBlendMode.Src };
        canvas.DrawRect(SKRect.Create(x0, y0, w, h), paint);
    }

    private static byte[] Save(SKBitmap bmp)
    {
        using (bmp)
        using (var pixmap = bmp.PeekPixels())
        using (var data = pixmap.Encode(SKPngEncoderOptions.Default))
        {
            return data?.ToArray() ?? throw new InvalidOperationException("Gagal membuat PNG uji.");
        }
    }
}
