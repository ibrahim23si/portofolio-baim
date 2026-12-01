using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Portofolio.Files;

namespace Portofolio.Tests;

/// <summary>Penyimpanan dan penyajian file upload (Task 13).</summary>
public sealed class FileTests(PostgresFixture pg) : AppTest(pg)
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0, 16, 0x4A, 0x46, 0x49, 0x46];
    private static readonly byte[] WebpBytes = [.. "RIFF"u8, 26, 0, 0, 0, .. "WEBPVP8 "u8];
    private static readonly byte[] PdfBytes = [.. "%PDF-1.7\n%âãÏÓ\n1 0 obj\n"u8];

    public static TheoryData<string, byte[], FileKind, string> ValidFiles => new()
    {
        { "screenshot.png", PngBytes, FileKind.Image, "image/png" },
        { "foto.JPG", JpegBytes, FileKind.Image, "image/jpeg" },
        { "foto.jpeg", JpegBytes, FileKind.Image, "image/jpeg" },
        { "gambar.webp", WebpBytes, FileKind.Image, "image/webp" },
        { "cv.pdf", PdfBytes, FileKind.Pdf, "application/pdf" },
    };

    [Theory]
    [MemberData(nameof(ValidFiles))]
    public async Task Valid_upload_is_stored_and_served_with_safe_headers(string name, byte[] bytes, FileKind kind, string type)
    {
        var id = await Save(name, bytes, kind);

        using var client = App.CreateClient();
        var res = await client.GetAsync($"/files/{id:N}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(type, res.Content.Headers.ContentType!.MediaType);
        Assert.Equal(bytes, await res.Content.ReadAsByteArrayAsync());
        Assert.Equal("nosniff", res.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("public, max-age=31536000, immutable", res.Headers.CacheControl!.ToString());
        Assert.Equal($"\"{id:N}\"", res.Headers.ETag!.Tag);
        Assert.Equal("inline", res.Content.Headers.ContentDisposition!.DispositionType);
    }

    [Fact]
    public async Task Same_etag_gets_304_without_body()
    {
        var id = await Save("a.png", PngBytes, FileKind.Image);
        using var client = App.CreateClient();
        using var req = new HttpRequestMessage(HttpMethod.Get, $"/files/{id:N}");
        req.Headers.TryAddWithoutValidation("If-None-Match", $"\"{id:N}\"");

        var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.NotModified, res.StatusCode);
        Assert.Empty(await res.Content.ReadAsByteArrayAsync());
    }

    public static TheoryData<string, byte[], FileKind, string> InvalidFiles => new()
    {
        { "kosong.png", [], FileKind.Image, "File kosong." },
        { "besar.png", [.. PngBytes, .. new byte[FileStore.MaxImageBytes]], FileKind.Image, "File terlalu besar" },
        { "besar.pdf", [.. PdfBytes, .. new byte[FileStore.MaxPdfBytes]], FileKind.Pdf, "File terlalu besar" },
        { "anim.gif", [.. "GIF89a"u8], FileKind.Image, "Jenis file tidak didukung" },
        { "logo.svg", [.. "<svg onload=alert(1)>"u8], FileKind.Image, "Jenis file tidak didukung" },
        { "halaman.html", [.. "<html>"u8], FileKind.Image, "Jenis file tidak didukung" },
        { "tanpa-ekstensi", PngBytes, FileKind.Image, "Jenis file tidak didukung" },
        { "nyamar.png", [.. "<html><script>alert(1)</script>"u8], FileKind.Image, "Isi file tidak cocok" },
        { "nyamar.jpg", PngBytes, FileKind.Image, "Isi file tidak cocok" },
        { "cv.pdf", PdfBytes, FileKind.Image, "Jenis file tidak didukung" },
        { "foto.png", PngBytes, FileKind.Pdf, "Jenis file tidak didukung" },
        { "palsu.pdf", [.. "bukan pdf"u8], FileKind.Pdf, "Isi file tidak cocok" },
    };

    [Theory]
    [MemberData(nameof(InvalidFiles))]
    public async Task Invalid_upload_is_rejected_and_nothing_is_stored(string name, byte[] bytes, FileKind kind, string error)
    {
        var result = await WithStore(async (store, db) =>
        {
            var r = await store.AddAsync(Upload(name, bytes), kind);
            await db.SaveChangesAsync();
            return r;
        });

        Assert.False(result.Ok);
        Assert.Contains(error, result.Error);
        Assert.Equal(0, await App.WithDbAsync(db => db.Files.CountAsync()));
    }

    [Fact]
    public async Task No_upload_is_not_an_error()
    {
        var result = await WithStore((store, _) => store.AddAsync(null, FileKind.Image));
        Assert.Null(result.File);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task Remove_deletes_the_file_and_ignores_unknown_ids()
    {
        var id = await Save("a.png", PngBytes, FileKind.Image);

        await WithStore(async (store, db) =>
        {
            await store.RemoveAsync(id);
            await store.RemoveAsync(Guid.NewGuid());
            await store.RemoveAsync(null);
            return await db.SaveChangesAsync();
        });

        using var client = App.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/files/{id:N}")).StatusCode);
    }

    [Theory]
    [InlineData("/files/00000000000000000000000000000000")]
    [InlineData("/files/bukan-guid")]
    [InlineData("/files/")]
    public async Task Unknown_or_malformed_id_is_404(string path)
    {
        using var client = App.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("Résumé Baim (final).PDF", ".pdf", "Resume-Baim-final.pdf")]
    [InlineData("../../etc/passwd.png", ".png", "passwd.png")]
    [InlineData("tangkapan layar 2026.png", ".png", "tangkapan-layar-2026.png")]
    [InlineData("....png", ".png", "file.png")]
    [InlineData("\"quote\";\r\nX-Evil: 1.jpg", ".jpg", "quote-X-Evil-1.jpg")]
    public void File_names_are_made_safe(string original, string ext, string expected) =>
        Assert.Equal(expected, FileStore.SafeName(original, ext));

    private async Task<Guid> Save(string name, byte[] bytes, FileKind kind) =>
        await WithStore(async (store, db) =>
        {
            var r = await store.AddAsync(Upload(name, bytes), kind);
            Assert.True(r.Ok, r.Error);
            await db.SaveChangesAsync();
            return r.File!.Id;
        });

    private async Task<T> WithStore<T>(Func<FileStore, Portofolio.Data.PortfolioDb, Task<T>> action)
    {
        await using var scope = App.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<FileStore>(),
            scope.ServiceProvider.GetRequiredService<Portofolio.Data.PortfolioDb>());
    }

    private static FormFile Upload(string name, byte[] bytes) =>
        new(new MemoryStream(bytes), 0, bytes.Length, "file", name)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png", // sengaja selalu "image/png": tipe kiriman browser tidak boleh dipercaya
        };
}
