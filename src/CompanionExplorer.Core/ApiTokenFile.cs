namespace CompanionExplorer.Core;

/// <summary>
/// Copia en disco del token, con permiso solo para el usuario.
/// El Host y el proxy de desarrollo leen este archivo. El front publicado no.
/// </summary>
public static class ApiTokenFile
{
    public const string FileName = "api.token";

    public static string PathFor(string? dataDirectory = null)
    {
        var root = AppDataPaths.Resolve(dataDirectory);
        DataDirectoryGuard.EnsureLocal(root);
        return Path.Combine(root, FileName);
    }

    public static string LoadOrCreate(string? dataDirectory = null)
    {
        var path = PathFor(dataDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        DataDirectoryGuard.Tighten(Path.GetDirectoryName(path)!);

        if (File.Exists(path))
        {
            var existing = File.ReadAllText(path).Trim();
            if (ApiAccessToken.IsWellFormed(existing))
            {
                DataDirectoryGuard.Tighten(path);
                return existing;
            }
        }

        var created = ApiAccessToken.Generate();
        File.WriteAllText(path, created);
        DataDirectoryGuard.Tighten(path);
        return created;
    }
}
