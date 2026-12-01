using Npgsql;

namespace Portofolio.Data;

public static class ConnectionString
{
    /// <summary>
    /// Mengambil connection string "Default". Menerima format Npgsql (<c>Host=...;Username=...</c>)
    /// maupun URI seperti yang diberikan Neon (<c>postgresql://user:pass@host/db?sslmode=require</c>).
    /// </summary>
    public static string Resolve(IConfiguration config)
    {
        var raw = config.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new InvalidOperationException(
                "Connection string 'Default' belum diisi. Lokal: jalankan `docker compose up -d` (lihat appsettings.Development.json). " +
                "Render: isi variabel ConnectionStrings__Default dengan connection string dari Neon.");
        }

        var cs = raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            ? FromUri(raw)
            : raw;

        // Kerberos/GSS tidak dipakai; tanpa ini Npgsql mencoba memuat libgssapi (tidak ada di image) dan mencatat error.
        return new NpgsqlConnectionStringBuilder(cs) { GssEncryptionMode = GssEncryptionMode.Disable }.ConnectionString;
    }

    public static string FromUri(string uri)
    {
        var u = new Uri(uri);
        var userInfo = u.UserInfo.Split(':', 2);
        var b = new NpgsqlConnectionStringBuilder
        {
            Host = u.Host,
            Port = u.IsDefaultPort || u.Port <= 0 ? 5432 : u.Port,
            Database = Uri.UnescapeDataString(u.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
        };

        foreach (var pair in u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            var key = Uri.UnescapeDataString(kv[0]);
            var value = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "";
            switch (key.ToLowerInvariant())
            {
                case "sslmode":
                    b.SslMode = Enum.Parse<SslMode>(value, ignoreCase: true);
                    break;
                case "channel_binding":
                    b.ChannelBinding = Enum.Parse<ChannelBinding>(value, ignoreCase: true);
                    break;
                // Parameter lain dari URI (mis. options=endpoint=...) tidak dibutuhkan Npgsql modern.
            }
        }

        return b.ConnectionString;
    }
}
