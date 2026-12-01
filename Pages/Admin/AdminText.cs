using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Portofolio.Pages.Admin;

/// <summary>Aturan teks bersama untuk form admin: paragraf, URL, tag, slug.</summary>
public static partial class AdminText
{
    /// <summary>Paragraf dipisah baris kosong; spasi di tepi dibuang; paragraf kosong diabaikan.</summary>
    public static List<string> SplitParagraphs(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : [.. BlankLine().Split(text.Replace("\r\n", "\n").Trim())
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)];

    /// <summary>URL absolut http/https dengan host. <c>javascript:</c>, <c>data:</c>, URL relatif ditolak.</summary>
    public static bool IsHttpUrl(string? value) =>
        Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var u)
        && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp)
        && !string.IsNullOrEmpty(u.Host);

    /// <summary>Tag dipisah koma; spasi dan tanda # di depan dibuang; duplikat (tanpa peduli huruf besar-kecil) dibuang.</summary>
    public static List<string> SplitTags(string? text) => SplitList(text, stripHash: true);

    /// <summary>
    /// Daftar dipisah koma (mis. item skill); duplikat dibuang. Tanda # hanya dibuang bila <paramref name="stripHash"/>,
    /// supaya "C#" atau "F#" tetap utuh.
    /// </summary>
    public static List<string> SplitList(string? text, bool stripHash = false) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : [.. text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(t => stripHash ? t.TrimStart('#').Trim() : t)
                .Where(t => t.Length > 0)
                .DistinctBy(t => t.ToLowerInvariant())];

    /// <summary>Satu poin per baris; tanda daftar di depan ("- ", "• ", "* ") dan baris kosong dibuang.</summary>
    public static List<string> SplitLines(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : [.. text.Replace("\r\n", "\n").Split('\n')
                .Select(l => BulletPrefix().Replace(l, "").Trim())
                .Where(l => l.Length > 0)];

    /// <summary>Slug URL: huruf kecil, angka, tanda hubung tunggal; tanpa tanda hubung di tepi.</summary>
    public static bool IsValidSlug(string? slug) => slug is not null && SlugPattern().IsMatch(slug);

    /// <summary>"Sistem Kasir Toko Ü!" → "sistem-kasir-toko-u". Kosong → "proyek". Maks. 100 karakter.</summary>
    public static string Slugify(string? text)
    {
        var plain = new string([.. (text ?? "").Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)]);
        var slug = NonAlnum().Replace(plain.ToLowerInvariant(), "-").Trim('-');
        if (slug.Length > 100) slug = slug[..100].TrimEnd('-');
        return slug.Length == 0 ? "proyek" : slug;
    }

    [GeneratedRegex(@"\n[ \t]*\n\s*")]
    private static partial Regex BlankLine();

    [GeneratedRegex(@"^\s*(?:[-•*–]\s+)?")]
    private static partial Regex BulletPrefix();

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlnum();
}
