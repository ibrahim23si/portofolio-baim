namespace Portofolio.Pages.Admin;

/// <summary>Model untuk partial _RowActions: tombol ↑/↓ (handler Move di halaman daftar), Ubah, Hapus.</summary>
public sealed record RowActions(int Id, string Title, int Index, int Count, string EditPage, string DeletePage);

/// <summary>
/// Model untuk partial _ImageField (gambar + editor titik fokus/hapus latar). Nama field form diturunkan dari
/// <see cref="Prefix"/>: <c>{Prefix}Upload</c>, <c>Remove{Prefix}</c>, <c>{Prefix}FocusX</c>, <c>{Prefix}FocusY</c>.
/// </summary>
public sealed record ImageField(
    string Prefix, string Label, Portofolio.Files.ImageUsage Usage, Portofolio.Files.ImageSlot Current,
    string? FocusX, string? FocusY, bool RemoveChecked, string RemoveLabel, string EmptyText, string? FallbackSrc, string Hint);

/// <summary>Kelas Tailwind bersama untuk form admin (dipindai Tailwind karena ada di folder Pages).</summary>
public static class AdminUi
{
    public const string Label = "block text-sm font-medium";
    public const string Hint = "mt-1 block text-xs text-muted";
    public const string Field = "mt-1 block w-full rounded-md border border-line bg-bg px-3 py-2 text-fg outline-none focus:border-accent";
    public const string Error = "mt-1 block text-sm text-accent";
    public const string File = "mt-1 block w-full text-sm text-muted file:mr-3 file:rounded-md file:border-0 file:bg-line file:px-3 file:py-2 file:text-fg hover:file:bg-card";
    public const string Section = "rounded-lg border border-line bg-card p-5 md:p-6";
    public const string SectionTitle = "text-sm font-semibold uppercase tracking-widest text-accent";
    public const string Primary = "rounded-md bg-accent px-5 py-2.5 font-medium text-white hover:opacity-90";
    public const string Secondary = "rounded-md border border-line px-3 py-2 text-sm hover:bg-bg";
}
