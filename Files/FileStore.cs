using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Portofolio.Data;

namespace Portofolio.Files;

/// <summary>Jenis file yang boleh diupload lewat admin.</summary>
public enum FileKind
{
    /// <summary>Gambar proyek / gambar OG: JPG, PNG, WebP, maks. 2 MB.</summary>
    Image,
    /// <summary>CV: PDF, maks. 5 MB.</summary>
    Pdf,
}

/// <summary>Hasil upload: file yang siap disimpan, atau pesan error berbahasa Indonesia.</summary>
public sealed record UploadResult(StoredFile? File, string? Error)
{
    public bool Ok => File is not null;
}

/// <summary>
/// Hasil upload gambar: <see cref="Master"/> (sumber, metadata sudah dibuang) dan <see cref="Display"/> (versi tampil),
/// atau pesan error. Upload kosong: keduanya null, Error null.
/// </summary>
public sealed record ImageUploadResult(StoredFile? Master, StoredFile? Display, string? Error)
{
    public bool Ok => Display is not null;
}

/// <summary>Gambar yang dipakai sebuah entitas: versi tampil, master (sumber), dan titik fokus (0–1).</summary>
public sealed record ImageSlot(Guid? DisplayId, Guid? MasterId, float FocusX, float FocusY)
{
    public static readonly ImageSlot Empty = new(null, null, 0.5f, 0.5f);

    /// <summary>
    /// Titik fokus dari form (teks "0.25", selalu titik desimal, apa pun culture server). Dijepit ke 0–1.
    /// Null jika salah satu kosong atau tidak bisa dibaca: dianggap tidak berubah.
    /// </summary>
    public static (float X, float Y)? ParseFocus(string? x, string? y)
    {
        static float? One(string? s) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && float.IsFinite(v)
                ? MathF.Round(Math.Clamp(v, 0f, 1f), 4)
                : null;
        return One(x) is { } fx && One(y) is { } fy ? (fx, fy) : null;
    }

    /// <summary>Titik fokus untuk field form ("0.25").</summary>
    public static string FormatFocus(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
}

/// <summary>Hasil <see cref="FileStore.UpdateImageAsync"/>: gambar yang harus disimpan di entitas, atau pesan error.</summary>
public sealed record ImageUpdate(ImageSlot Slot, string? Error);

/// <summary>
/// Validasi dan simpan upload ke tabel <c>files</c>. Tipe file ditentukan dari isi (signature byte),
/// bukan dari nama atau Content-Type kiriman browser. Method di sini hanya menambah/menghapus di
/// DbContext; pemanggil yang memanggil SaveChanges, sehingga file dan data yang memakainya tersimpan bersama.
/// </summary>
public sealed partial class FileStore(PortfolioDb db, TimeProvider clock)
{
    /// <summary>Foto HP biasanya 3–8 MB; yang disimpan hanya versi olahan yang jauh lebih kecil.</summary>
    public const long MaxImageBytes = 10 * 1024 * 1024;
    public const long MaxPdfBytes = 5 * 1024 * 1024;
    /// <summary>
    /// Batas body request (multipart) untuk seluruh situs: form profil bisa membawa CV + gambar pratinjau + foto profil
    /// sekaligus, ditambah ruang untuk field form.
    /// </summary>
    public const long MaxRequestBytes = MaxPdfBytes + 2 * MaxImageBytes + 1024 * 1024;

    private sealed record Format(string ContentType, string[] Extensions, Func<byte[], bool> Matches);

    private static readonly Format Jpeg = new("image/jpeg", [".jpg", ".jpeg"], b => b is [0xFF, 0xD8, 0xFF, ..]);
    private static readonly Format Png = new("image/png", [".png"], b => b is [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..]);
    private static readonly Format Webp = new("image/webp", [".webp"],
        b => b.Length >= 12 && b.AsSpan(0, 4).SequenceEqual("RIFF"u8) && b.AsSpan(8, 4).SequenceEqual("WEBP"u8));
    private static readonly Format Pdf = new("application/pdf", [".pdf"], b => b is [0x25, 0x50, 0x44, 0x46, 0x2D, ..]); // %PDF-

    private static Format[] Allowed(FileKind kind) => kind == FileKind.Image ? [Jpeg, Png, Webp] : [Pdf];

    public static string Describe(FileKind kind) =>
        kind == FileKind.Image ? "gambar JPG, PNG, atau WebP maksimal 10 MB" : "PDF maksimal 5 MB";

    /// <summary>Validasi lalu tambahkan ke DbContext (belum disimpan). Upload kosong (null) bukan error: hasilnya File = null, Error = null.</summary>
    public async Task<UploadResult> AddAsync(IFormFile? upload, FileKind kind, CancellationToken ct = default)
    {
        if (upload is null)
        {
            return new(null, null);
        }

        var (bytes, format, error) = await ReadValidatedAsync(upload, kind, ct);
        if (error is not null)
        {
            return new(null, error);
        }

        var file = NewFile(SafeName(upload.FileName, format!.Extensions[0]), format.ContentType, bytes!);
        db.Files.Add(file);
        return new(file, null);
    }

    /// <summary>
    /// Gambar: validasi, lalu buat master (diputar sesuai EXIF, metadata/GPS dibuang, maks. 2560px) dan versi tampil untuk
    /// <paramref name="usage"/> dengan titik fokus. Keduanya ditambahkan ke DbContext (belum disimpan). File asli tidak disimpan.
    /// </summary>
    public async Task<ImageUploadResult> AddImageAsync(
        IFormFile? upload, ImageUsage usage, float focusX = 0.5f, float focusY = 0.5f, CancellationToken ct = default)
    {
        if (upload is null)
        {
            return new(null, null, null);
        }

        var (bytes, _, error) = await ReadValidatedAsync(upload, FileKind.Image, ct);
        if (error is not null)
        {
            return new(null, null, error);
        }

        try
        {
            var stem = Path.GetFileNameWithoutExtension(SafeName(upload.FileName, ".img"));
            var master = ImagePipeline.CreateMaster(bytes!);
            var display = ImagePipeline.CreateDisplay(master.Bytes, usage, focusX, focusY);
            var masterFile = NewFile($"{stem}-master{master.Extension}", master.ContentType, master.Bytes);
            var displayFile = NewFile(stem + display.Extension, display.ContentType, display.Bytes);
            db.Files.AddRange(masterFile, displayFile);
            return new(masterFile, displayFile, null);
        }
        catch (InvalidImageException ex)
        {
            return new(null, null, ex.Message);
        }
    }

    /// <summary>
    /// Buat ulang versi tampil dari master dengan titik fokus baru (tanpa upload ulang). Versi baru ditambahkan ke DbContext;
    /// pemanggil menghapus versi lama. Null jika master tidak ada.
    /// </summary>
    public async Task<StoredFile?> RecropAsync(Guid? masterId, ImageUsage usage, float focusX, float focusY, CancellationToken ct = default)
    {
        if (masterId is not { } id || await db.Files.FindAsync([id], ct) is not { } master)
        {
            return null;
        }

        var display = ImagePipeline.CreateDisplay(master.Content, usage, focusX, focusY);
        var name = master.FileName.Replace("-master", "", StringComparison.Ordinal);
        var file = NewFile(Path.ChangeExtension(name, display.Extension), display.ContentType, display.Bytes);
        db.Files.Add(file);
        return file;
    }

    /// <summary>
    /// Satu langkah untuk field gambar di form admin: upload baru (dengan titik fokus), hapus, atau titik fokus baru untuk
    /// gambar yang sudah ada (dipotong ulang dari master, tanpa upload ulang). File lama ditandai untuk dihapus. Seperti
    /// method lain, belum disimpan; jika form ditolak, pemanggil membuang perubahan dengan ChangeTracker.Clear().
    /// </summary>
    public async Task<ImageUpdate> UpdateImageAsync(
        ImageSlot current, IFormFile? upload, bool remove, (float X, float Y)? focus, ImageUsage usage, CancellationToken ct = default)
    {
        if (upload is not null)
        {
            var (x, y) = focus ?? (0.5f, 0.5f);
            var added = await AddImageAsync(upload, usage, x, y, ct);
            if (added.Error is not null)
            {
                return new(current, added.Error);
            }
            await RemoveAsync(current.DisplayId, ct);
            await RemoveAsync(current.MasterId, ct);
            return new(new(added.Display!.Id, added.Master!.Id, x, y), null);
        }

        if (remove)
        {
            await RemoveAsync(current.DisplayId, ct);
            await RemoveAsync(current.MasterId, ct);
            return new(ImageSlot.Empty, null);
        }

        if (focus is { } f && current.MasterId is not null
            && (MathF.Abs(f.X - current.FocusX) > 0.0005f || MathF.Abs(f.Y - current.FocusY) > 0.0005f)
            && await RecropAsync(current.MasterId, usage, f.X, f.Y, ct) is { } display)
        {
            await RemoveAsync(current.DisplayId, ct);
            return new(current with { DisplayId = display.Id, FocusX = f.X, FocusY = f.Y }, null);
        }

        return new(current, null);
    }

    private StoredFile NewFile(string name, string contentType, byte[] bytes) => new()
    {
        Id = Guid.NewGuid(),
        FileName = name,
        ContentType = contentType,
        Content = bytes,
        Length = bytes.LongLength,
        CreatedAt = clock.GetUtcNow(),
    };

    /// <summary>Baca upload dan cek ukuran, ekstensi, dan isi (signature byte). Mengembalikan isi + format, atau pesan error.</summary>
    private static async Task<(byte[]? Bytes, Format? Format, string? Error)> ReadValidatedAsync(
        IFormFile upload, FileKind kind, CancellationToken ct)
    {
        var max = kind == FileKind.Image ? MaxImageBytes : MaxPdfBytes;
        if (upload.Length == 0)
        {
            return (null, null, "File kosong.");
        }
        if (upload.Length > max)
        {
            return (null, null, $"File terlalu besar ({upload.Length / 1024.0 / 1024.0:0.0} MB). Gunakan {Describe(kind)}.");
        }

        var ext = Path.GetExtension(upload.FileName).ToLowerInvariant();
        var format = Allowed(kind).FirstOrDefault(f => f.Extensions.Contains(ext));
        if (format is null)
        {
            return (null, null, $"Jenis file tidak didukung. Gunakan {Describe(kind)}.");
        }

        using var buffer = new MemoryStream((int)upload.Length);
        await upload.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        if (!format.Matches(bytes))
        {
            return (null, null, $"Isi file tidak cocok dengan ekstensinya ({ext}). Gunakan {Describe(kind)}.");
        }

        return (bytes, format, null);
    }

    /// <summary>Tandai file untuk dihapus (belum disimpan). Aman dipanggil dengan null atau id yang tidak ada.</summary>
    public async Task RemoveAsync(Guid? id, CancellationToken ct = default)
    {
        if (id is { } x && await db.Files.FindAsync([x], ct) is { } file)
        {
            db.Files.Remove(file);
        }
    }

    /// <summary>Nama file yang aman untuk header: huruf/angka/tanda hubung/garis bawah, maks. 80 karakter + ekstensi.</summary>
    public static string SafeName(string original, string fallbackExt)
    {
        var ext = Path.GetExtension(original).ToLowerInvariant();
        // "Résumé" → "Resume": pisahkan aksen (FormD) lalu buang tanda aksennya, bukan diganti tanda hubung.
        var stem = new string([.. Path.GetFileNameWithoutExtension(original).Normalize(NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)]);
        var cleaned = UnsafeChars().Replace(stem, "-").Trim('-', '.', '_');
        if (cleaned.Length > 80) cleaned = cleaned[..80].TrimEnd('-');
        if (cleaned.Length == 0) cleaned = "file";
        return cleaned + (string.IsNullOrEmpty(ext) ? fallbackExt : ext);
    }

    [GeneratedRegex(@"[^A-Za-z0-9_-]+")]
    private static partial Regex UnsafeChars();
}
