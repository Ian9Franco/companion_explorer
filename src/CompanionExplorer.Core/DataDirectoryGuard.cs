using System.Runtime.Versioning;

namespace CompanionExplorer.Core;

/// <summary>
/// El directorio de datos guarda el catálogo, las miniaturas y el token del API.
/// Tiene que ser local y legible solo por el usuario que corre Companion.
/// </summary>
public static class DataDirectoryGuard
{
    public static void EnsureLocal(string fullPath, string? publicRoot = null)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            throw new InvalidOperationException("El directorio de datos es obligatorio.");

        if (UncPaths.IsUnc(fullPath))
            throw new InvalidOperationException("El directorio de datos no puede ser una ruta de red.");

        var shared = publicRoot ?? DefaultPublicRoot();
        if (!string.IsNullOrWhiteSpace(shared) && IsUnder(fullPath, shared))
            throw new InvalidOperationException("El directorio de datos no puede estar en el perfil público.");
    }

    public static void Tighten(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) && !Directory.Exists(path))
            return;

        if (OperatingSystem.IsWindows())
            TightenWindows(path);
        else
            TightenUnix(path);
    }

    public static string DefaultPublicRoot()
    {
        if (OperatingSystem.IsWindows())
        {
            var system = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var drive = Path.GetPathRoot(system);
            if (!string.IsNullOrWhiteSpace(drive))
                return Path.Combine(drive, "Users", "Public");
        }

        return string.Empty;
    }

    private static bool IsUnder(string candidate, string root)
    {
        var left = Path.GetFullPath(candidate);
        var right = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar;
        return left.StartsWith(right, StringComparison.OrdinalIgnoreCase)
            || string.Equals(left, Path.TrimEndingDirectorySeparator(right), StringComparison.OrdinalIgnoreCase);
    }

    [SupportedOSPlatform("windows")]
    private static void TightenWindows(string path)
    {
        var identity = System.Security.Principal.WindowsIdentity.GetCurrent().User
            ?? throw new InvalidOperationException("No se pudo identificar al usuario de Windows.");
        var isDirectory = Directory.Exists(path);
        var rights = System.Security.AccessControl.FileSystemRights.FullControl;
        var inheritance = isDirectory
            ? System.Security.AccessControl.InheritanceFlags.ContainerInherit | System.Security.AccessControl.InheritanceFlags.ObjectInherit
            : System.Security.AccessControl.InheritanceFlags.None;
        var rule = new System.Security.AccessControl.FileSystemAccessRule(
            identity,
            rights,
            inheritance,
            System.Security.AccessControl.PropagationFlags.None,
            System.Security.AccessControl.AccessControlType.Allow);

        if (isDirectory)
        {
            var info = new DirectoryInfo(path);
            var security = info.GetAccessControl();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            security.AddAccessRule(rule);
            info.SetAccessControl(security);
            return;
        }

        var file = new FileInfo(path);
        var fileSecurity = file.GetAccessControl();
        fileSecurity.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        fileSecurity.AddAccessRule(rule);
        file.SetAccessControl(fileSecurity);
    }

    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    private static void TightenUnix(string path)
    {
        var mode = Directory.Exists(path)
            ? UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
            : UnixFileMode.UserRead | UnixFileMode.UserWrite;
        File.SetUnixFileMode(path, mode);
    }
}
