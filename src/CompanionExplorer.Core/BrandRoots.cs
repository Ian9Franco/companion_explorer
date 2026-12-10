namespace CompanionExplorer.Core;

/// <summary>
/// Dónde está brands/. El directorio de arranque vale si ya contiene companion.
/// Un padre solo vale si además es el repo o la instalación, para no quedarnos
/// con un brands/ suelto más arriba en el disco.
/// </summary>
public static class BrandRoots
{
    public static string Find(string startDirectory)
    {
        var start = new DirectoryInfo(Path.GetFullPath(startDirectory));
        if (HasCompanionBrand(start.FullName))
            return start.FullName;

        var current = start.Parent;
        for (var depth = 0; current is not null && depth < 8; depth++, current = current.Parent)
        {
            if (HasCompanionBrand(current.FullName) && LooksLikeInstallOrRepo(current.FullName))
                return current.FullName;
        }

        throw new DirectoryNotFoundException(
            "No se encontró brands/companion junto a la instalación. Ejecutá el API desde el repositorio o desde el release.");
    }

    public static bool IsInside(string brandDirectory, string root)
    {
        var full = Path.GetFullPath(brandDirectory);
        var baseDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar;
        return full.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasCompanionBrand(string directory) =>
        File.Exists(Path.Combine(directory, "brands", BrandSelection.DefaultId, "brand.json"));

    private static bool LooksLikeInstallOrRepo(string directory) =>
        File.Exists(Path.Combine(directory, "CompanionExplorer.sln")) ||
        File.Exists(Path.Combine(directory, "CompanionExplorer.Host.exe")) ||
        File.Exists(Path.Combine(directory, "Start-Companion.bat"));
}
