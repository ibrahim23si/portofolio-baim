using Portofolio.Files;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Portofolio.Tests;

/// <summary>Pengolahan gambar di server (Task 18).</summary>
public sealed class ImagePipelineTests
{
    private static Image<Rgba32> Load(byte[] bytes) => Image.Load<Rgba32>(bytes);

    [Theory]
    [InlineData(4000, 3000, ImageUsage.ProjectCard, 1600, 900)]   // foto HP lanskap
    [InlineData(3000, 4000, ImageUsage.ProjectCard, 1600, 900)]   // foto HP potret
    [InlineData(5000, 1000, ImageUsage.OgImage, 1200, 630)]       // panorama
    [InlineData(3000, 4000, ImageUsage.ProfilePhoto, 800, 1000)]  // potret 4:5
    [InlineData(640, 480, ImageUsage.ProjectCard, 640, 360)]      // kecil: dipotong, tidak diperbesar
    public void Display_has_target_ratio_and_is_never_upscaled(int w, int h, ImageUsage usage, int ew, int eh)
    {
        var master = ImagePipeline.CreateMaster(TestImages.Png(w, h));
        var display = ImagePipeline.CreateDisplay(master.Bytes, usage);

        Assert.Equal((ew, eh), (display.Width, display.Height));
        using var img = Load(display.Bytes);
        Assert.Equal((ew, eh), (img.Width, img.Height));
        Assert.Equal(usage == ImageUsage.OgImage ? "image/jpeg" : "image/webp", display.ContentType);
    }

    [Theory]
    [InlineData(6000, 3000, 2560, 1280)] // dikecilkan: sisi terpanjang 2560
    [InlineData(5000, 1000, 5000, 1000)] // panorama: sisi pendek sudah < 1080, tidak dikecilkan
    [InlineData(8000, 2000, 4320, 1080)] // panorama besar: berhenti di sisi pendek 1080
    [InlineData(800, 600, 800, 600)]     // kecil: tidak diubah
    public void Master_is_limited_but_keeps_enough_detail(int w, int h, int ew, int eh)
    {
        var master = ImagePipeline.CreateMaster(TestImages.Png(w, h));
        Assert.Equal((ew, eh), (master.Width, master.Height));
        Assert.Equal("image/webp", master.ContentType);
    }

    [Theory]
    [InlineData(0f, 255, 0)]   // fokus kiri → potongan merah
    [InlineData(1f, 0, 255)]   // fokus kanan → potongan biru
    public void Focus_point_decides_which_part_is_kept(float focusX, int red, int blue)
    {
        // 1000×300 → potongan 16:9 dari gambar selebar 1000 hanya 533 piksel: kiri (merah) atau kanan (biru).
        var display = ImagePipeline.CreateDisplay(TestImages.SplitPng(1000, 300), ImageUsage.ProjectCard, focusX, 0.5f);
        using var img = Load(display.Bytes);
        var middle = img[img.Width / 2, img.Height / 2];
        Assert.InRange(middle.R, red - 30, red + 30);
        Assert.InRange(middle.B, blue - 30, blue + 30);
    }

    [Fact]
    public void Crop_rectangle_stays_inside_the_image()
    {
        var r = ImagePipeline.CropRectangle(1000, 300, 16 / 9.0, 0.95f, 0.5f);
        Assert.Equal(new Rectangle(467, 0, 533, 300), r);
        Assert.Equal(new Rectangle(0, 0, 533, 300), ImagePipeline.CropRectangle(1000, 300, 16 / 9.0, -5f, 9f));
    }

    [Fact]
    public void Exif_orientation_is_applied_and_all_metadata_including_gps_is_removed()
    {
        var upload = TestImages.JpegWithGpsAndRotation();
        Assert.NotNull(Image.Identify(upload).Metadata.ExifProfile); // pastikan input memang punya EXIF

        var master = ImagePipeline.CreateMaster(upload);
        var display = ImagePipeline.CreateDisplay(master.Bytes, ImageUsage.OgImage);

        Assert.Equal((100, 200), (master.Width, master.Height)); // 200×100 orientasi 6 → tegak 100×200
        foreach (var bytes in new[] { master.Bytes, display.Bytes })
        {
            var meta = Image.Identify(bytes).Metadata;
            Assert.Null(meta.ExifProfile);
            Assert.Null(meta.XmpProfile);
            Assert.Null(meta.IptcProfile);
        }
        Assert.DoesNotContain("HP Uji", System.Text.Encoding.Latin1.GetString(master.Bytes));
    }

    [Fact]
    public void Transparency_is_kept_in_webp_and_flattened_in_jpeg()
    {
        var master = ImagePipeline.CreateMaster(TestImages.TransparentPng(800, 450));

        using (var card = Load(ImagePipeline.CreateDisplay(master.Bytes, ImageUsage.ProjectCard).Bytes))
        {
            Assert.Equal(0, card[2, 2].A);                         // sudut tetap transparan
            Assert.Equal(255, card[card.Width / 2, card.Height / 2].A);
        }

        using var og = Load(ImagePipeline.CreateDisplay(master.Bytes, ImageUsage.OgImage).Bytes);
        var corner = og[2, 2];
        Assert.Equal(255, corner.A);
        Assert.InRange(corner.R, 0, 25); // diratakan ke latar gelap #0b0d10
    }

    [Fact]
    public void Corrupt_or_fake_image_is_rejected_with_a_readable_message()
    {
        byte[] fakePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5];
        var ex = Assert.Throws<InvalidImageException>(() => ImagePipeline.CreateMaster(fakePng));
        Assert.Contains("tidak bisa dibaca", ex.Message);
    }
}
