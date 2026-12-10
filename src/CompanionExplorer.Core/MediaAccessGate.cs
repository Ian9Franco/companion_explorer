namespace CompanionExplorer.Core;

/// <summary>
/// Qué rutas de medios puede tocar el núcleo en esta sesión.
/// Un GET no alcanza para hablar con un servidor UNC nuevo: antes tiene que haber un POST.
/// </summary>
public sealed class MediaAccessGate
{
    public const string UncApprovalCode = "unc-approval-required";
    public const string ConfirmCode = "confirm-required";

    private readonly object _gate = new();
    private readonly HashSet<string> _uncHosts = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _opened = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGetBlockedUncHost(string? rawPath, out string host)
    {
        host = string.Empty;
        if (string.IsNullOrWhiteSpace(rawPath) || !UncPaths.IsUnc(rawPath) || UncPaths.IsRoot(rawPath))
            return false;

        var segments = UncPaths.Segments(rawPath);
        if (segments.Count == 0 || string.IsNullOrWhiteSpace(segments[0]))
            return false;

        host = segments[0];
        lock (_gate)
            return !_uncHosts.Contains(host);
    }

    public void ApproveHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host) || host.IndexOfAny(['\\', '/', ':']) >= 0)
            throw new ArgumentException("El equipo de red no es válido.", nameof(host));

        lock (_gate)
            _uncHosts.Add(host.Trim());
    }

    public void RememberOpened(string normalizedDirectory)
    {
        if (string.IsNullOrWhiteSpace(normalizedDirectory))
            return;

        lock (_gate)
            _opened.Add(Path.TrimEndingDirectorySeparator(normalizedDirectory));
    }

    public bool CanReadMedia(string normalizedFile, IEnumerable<string> libraryRoots, bool cataloged)
    {
        if (cataloged)
            return true;

        if (libraryRoots.Any(root => IsUnder(normalizedFile, root)))
            return true;

        lock (_gate)
            return _opened.Any(opened => IsUnder(normalizedFile, opened));
    }

    public static bool IsDevicePath(string? rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
            return false;

        var trimmed = rawPath.Trim().Trim('"').Replace('/', '\\');
        return trimmed.StartsWith(@"\\.\", StringComparison.Ordinal)
            || trimmed.StartsWith(@"\\?\", StringComparison.Ordinal);
    }

    public static bool IsDriveRoot(string normalizedPath)
    {
        if (string.IsNullOrWhiteSpace(normalizedPath) || UncPaths.IsUnc(normalizedPath))
            return false;

        var root = Path.GetPathRoot(normalizedPath);
        if (string.IsNullOrEmpty(root))
            return false;

        return string.Equals(
            Path.TrimEndingDirectorySeparator(normalizedPath),
            Path.TrimEndingDirectorySeparator(root),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    public static bool IsUnder(string candidate, string root)
    {
        if (string.IsNullOrWhiteSpace(candidate) || string.IsNullOrWhiteSpace(root))
            return false;

        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var baseDir = Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar;
        return candidate.StartsWith(baseDir, comparison);
    }
}
