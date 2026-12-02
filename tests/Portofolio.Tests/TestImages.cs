using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;

namespace Portofolio.Tests;

/// <summary>Gambar asli (bisa didekode) untuk test, dibuat dengan ImageSharp.</summary>
public static class TestImages
{
    public static byte[] Png(int width = 400, int height = 300, string hex = "e5484d") =>
        Save(new Image<Rgba32>(width, height, Color.ParseHex(hex).ToPixel<Rgba32>()), png: true);

    /// <summary>Kiri merah, kanan biru: untuk menguji arah potongan titik fokus.</summary>
    public static byte[] SplitPng(int width = 1000, int height = 300) =>
        Save(Split(width, height), png: true);

    /// <summary>PNG dengan latar transparan dan kotak merah di tengah (seperti hasil hapus latar).</summary>
    public static byte[] TransparentPng(int width = 800, int height = 450)
    {
        var img = new Image<Rgba32>(width, height, new Rgba32(0, 0, 0, 0));
        FillRect(img, width / 4, height / 4, width / 2, height / 2, Color.Red.ToPixel<Rgba32>());
        return Save(img, png: true);
    }

    /// <summary>JPEG 200×100 dengan EXIF: orientasi 6 (diputar 90°) dan koordinat GPS.</summary>
    public static byte[] JpegWithGpsAndRotation()
    {
        var img = new Image<Rgba32>(200, 100, Color.Green.ToPixel<Rgba32>());
        var exif = new ExifProfile();
        exif.SetValue(ExifTag.Orientation, (ushort)6);
        exif.SetValue(ExifTag.GPSLatitudeRef, "N");
        exif.SetValue(ExifTag.GPSLatitude, [new Rational(0, 1), new Rational(30, 1), new Rational(0, 1)]);
        exif.SetValue(ExifTag.GPSLongitudeRef, "E");
        exif.SetValue(ExifTag.GPSLongitude, [new Rational(101, 1), new Rational(26, 1), new Rational(0, 1)]);
        exif.SetValue(ExifTag.Make, "HP Uji");
        img.Metadata.ExifProfile = exif;
        using var ms = new MemoryStream();
        img.SaveAsJpeg(ms);
        return ms.ToArray();
    }

    private static Image<Rgba32> Split(int width, int height)
    {
        var img = new Image<Rgba32>(width, height, Color.Blue.ToPixel<Rgba32>());
        FillRect(img, 0, 0, width / 2, height, Color.Red.ToPixel<Rgba32>());
        return img;
    }

    private static void FillRect(Image<Rgba32> img, int x0, int y0, int w, int h, Rgba32 color)
    {
        for (var y = y0; y < y0 + h; y++)
            for (var x = x0; x < x0 + w; x++)
                img[x, y] = color;
    }

    private static byte[] Save(Image<Rgba32> img, bool png)
    {
        using (img)
        using (var ms = new MemoryStream())
        {
            if (png) img.SaveAsPng(ms); else img.SaveAsJpeg(ms);
            return ms.ToArray();
        }
    }
}
