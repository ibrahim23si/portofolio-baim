using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration.UserSecrets;

namespace Portofolio.Auth;

/// <summary>
/// Menulis ke penyimpanan user-secrets .NET (file secrets.json di folder profil user, di luar repo),
/// sama seperti <c>dotnet user-secrets set</c>.
/// </summary>
public static class UserSecrets
{
    public static string Write(Dictionary<string, string> values, string? path = null)
    {
        path ??= DefaultPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var root = File.Exists(path) && JsonNode.Parse(File.ReadAllText(path)) is JsonObject existing ? existing : [];
        foreach (var (key, value) in values)
        {
            root[key] = value;
        }

        File.WriteAllText(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return path;
    }

    public static string DefaultPath()
    {
        var id = typeof(UserSecrets).Assembly.GetCustomAttribute<UserSecretsIdAttribute>()?.UserSecretsId
            ?? throw new InvalidOperationException("UserSecretsId tidak ada di Portofolio.csproj.");
        return PathHelper.GetSecretsPathFromSecretsId(id);
    }
}
