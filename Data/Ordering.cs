using Microsoft.EntityFrameworkCore;

namespace Portofolio.Data;

/// <summary>Entitas yang urutannya diatur admin (urutan di admin = urutan di situs).</summary>
public interface ISortable
{
    int Id { get; }
    int SortOrder { get; set; }
}

public static class Ordering
{
    /// <summary>Tulis ulang SortOrder menjadi 0..n-1 sesuai urutan daftar.</summary>
    public static void Renumber<T>(IList<T> ordered) where T : ISortable
    {
        for (var k = 0; k < ordered.Count; k++)
        {
            ordered[k].SortOrder = k;
        }
    }

    /// <summary>Semua baris, terurut seperti di situs (SortOrder, lalu Id).</summary>
    public static Task<List<T>> OrderedAsync<T>(this DbSet<T> set, CancellationToken ct = default) where T : class, ISortable =>
        set.OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct);

    /// <summary>
    /// Geser satu baris ke atas (dir = "up") atau bawah ("down") lalu simpan.
    /// False jika id tidak ada; di ujung daftar tidak terjadi apa-apa.
    /// </summary>
    public static async Task<bool> MoveAsync<T>(DbContext db, DbSet<T> set, int id, string? dir, CancellationToken ct = default)
        where T : class, ISortable
    {
        var list = await set.OrderedAsync(ct);
        var i = list.FindIndex(x => x.Id == id);
        if (i < 0)
        {
            return false;
        }

        var j = dir == "up" ? i - 1 : i + 1;
        if (j >= 0 && j < list.Count)
        {
            (list[i], list[j]) = (list[j], list[i]);
            Renumber(list);
            await db.SaveChangesAsync(ct);
        }
        return true;
    }
}
