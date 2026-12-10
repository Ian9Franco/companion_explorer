namespace CompanionExplorer.Core.Search;

/// <summary>
/// Modelos ONNX viven junto a la instalación portable (<c>{install}/models/</c>),
/// no mezclados con <see cref="AppDataPaths"/> (catálogo y miniaturas).
/// </summary>
public static class ModelPaths
{
    public const string ModelsFolderName = "models";

    /// <summary>
    /// Raíz del release (carpeta del ZIP) o override explícito.
    /// </summary>
    public static string ResolveInstallRoot()
    {
        var configured = Environment.GetEnvironmentVariable("COMPANION_INSTALL_DIR");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            var full = Path.GetFullPath(configured.Trim());
            if (!Directory.Exists(full))
                throw new DirectoryNotFoundException("COMPANION_INSTALL_DIR no existe.");

            return full;
        }

        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (var depth = 0; current is not null && depth < 8; depth++, current = current.Parent)
        {
            if (LooksLikeInstallRoot(current.FullName))
                return current.FullName;
        }

        return AppDataPaths.Resolve();
    }

    public static string ModelsDirectory => Path.Combine(ResolveInstallRoot(), ModelsFolderName);

    public static string ManifestPath => Path.Combine(ModelsDirectory, "manifest.json");

    public static string BundleDirectory(string bundleId)
    {
        if (!ModelDownloadRules.IsSafeSegment(bundleId))
            throw new ArgumentException("Id de bundle inválido.", nameof(bundleId));

        var root = Path.GetFullPath(ModelsDirectory);
        var dir = Path.GetFullPath(Path.Combine(root, bundleId.Trim()));
        var prefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!dir.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("El bundle se sale de models/.", nameof(bundleId));

        return dir;
    }

    private static bool LooksLikeInstallRoot(string directory)
    {
        if (File.Exists(Path.Combine(directory, "Start-Companion.bat")))
            return true;
        if (File.Exists(Path.Combine(directory, "CompanionExplorer.Host.exe")))
            return true;
        return File.Exists(Path.Combine(directory, "CompanionExplorer.sln")) &&
            File.Exists(Path.Combine(directory, ModelsFolderName, "manifest.json"));
    }
}