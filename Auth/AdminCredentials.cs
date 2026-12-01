using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Portofolio.Auth;

/// <summary>
/// Konfigurasi <c>Admin</c>. Tidak pernah ditulis di repo: lokal lewat <c>dotnet user-secrets</c>,
/// di Render lewat variabel <c>Admin__Username</c> dan <c>Admin__PasswordHash</c>.
/// </summary>
public sealed class AdminOptions
{
    public string? Username { get; set; }

    /// <summary>Hash PBKDF2 dari <see cref="PasswordHasher{TUser}"/>; buat dengan <c>dotnet run -- hash-password</c>.</summary>
    public string? PasswordHash { get; set; }
}

/// <summary>Satu akun admin: verifikasi username + password terhadap konfigurasi.</summary>
public sealed class AdminCredentials(IOptions<AdminOptions> options)
{
    private static readonly PasswordHasher<AdminOptions> Hasher = new();

    // Hash tiruan agar waktu respons sama saat username salah (tidak membocorkan username yang benar).
    private static readonly string DummyHash = Hasher.HashPassword(new AdminOptions(), Guid.NewGuid().ToString());

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(options.Value.Username) && !string.IsNullOrWhiteSpace(options.Value.PasswordHash);

    public string? Username => options.Value.Username;

    /// <summary>
    /// False jika PasswordHash terisi tapi bukan hash dari <see cref="Hash"/> (mis. password asli yang tertempel).
    /// Hash v3 ASP.NET Core: base64, byte pertama 0x01.
    /// </summary>
    public bool HashLooksValid
    {
        get
        {
            var h = options.Value.PasswordHash;
            if (string.IsNullOrWhiteSpace(h)) return false;
            var bytes = new byte[h.Length];
            return Convert.TryFromBase64String(h, bytes, out var n) && n > 13 && bytes[0] == 0x01;
        }
    }

    public bool Verify(string? username, string? password)
    {
        if (!IsConfigured || string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            return false;
        }

        var o = options.Value;
        var userOk = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(username.Trim().ToLowerInvariant()),
            Encoding.UTF8.GetBytes(o.Username!.Trim().ToLowerInvariant()));

        PasswordVerificationResult result;
        try
        {
            result = Hasher.VerifyHashedPassword(o, userOk ? o.PasswordHash! : DummyHash, password);
        }
        catch (FormatException)
        {
            // PasswordHash bukan hash yang valid (mis. salah tempel): perlakukan sebagai gagal.
            return false;
        }

        return userOk && result != PasswordVerificationResult.Failed;
    }

    public static string Hash(string password) => Hasher.HashPassword(new AdminOptions(), password);
}
