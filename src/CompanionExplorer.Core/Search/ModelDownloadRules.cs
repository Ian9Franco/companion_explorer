namespace CompanionExplorer.Core.Search;

/// <summary>
/// Un archivo de modelo es un solo segmento de ruta, baja por HTTPS y trae SHA-256.
/// </summary>
public static class ModelDownloadRules
{
    public const long MaxBytes = 2L * 1024 * 1024 * 1024;

    private static readonly string[] RedirectHosts =
    [
        "github.com",
        "objects.githubusercontent.com",
        "release-assets.githubusercontent.com",
        "huggingface.co",
        "cdn-lfs.huggingface.co"
    ];

    public static bool IsSafeSegment(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        var trimmed = name.Trim();
        if (trimmed is "." or "..")
            return false;

        if (trimmed != Path.GetFileName(trimmed))
            return false;

        return trimmed.IndexOfAny(['/', '\\', ':', '\0']) < 0;
    }

    public static bool IsSha256(string? value) =>
        value is { Length: 64 } && value.All(Uri.IsHexDigit);

    public static bool IsAllowedUrl(string? url, string? originalHost = null)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return false;

        if (!string.IsNullOrEmpty(uri.UserInfo))
            return false;

        if (!string.IsNullOrEmpty(originalHost) &&
            uri.IdnHost.Equals(originalHost, StringComparison.OrdinalIgnoreCase))
            return true;

        return RedirectHosts.Contains(uri.IdnHost, StringComparer.OrdinalIgnoreCase);
    }
}
