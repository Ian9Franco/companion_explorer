namespace CompanionExplorer.Core;

/// <summary>
/// El único instalador que Companion acepta bajar y ejecutar.
/// </summary>
public static class UpdateAssetRules
{
    public const string InstallerName = "CompanionExplorer-Setup.exe";
    public const string ChecksumName = "CompanionExplorer-Setup.exe.sha256";
    public const long MaxBytes = 512L * 1024 * 1024;
    public const string ExpectedPublisher = "Ian9Franco";

    private static readonly string[] AllowedHosts =
    [
        "github.com",
        "objects.githubusercontent.com",
        "release-assets.githubusercontent.com"
    ];

    public static bool IsInstallerName(string? assetName) =>
        string.Equals(assetName, InstallerName, StringComparison.Ordinal);

    public static bool IsChecksumName(string? assetName) =>
        string.Equals(assetName, ChecksumName, StringComparison.Ordinal);

    public static bool IsAllowedHttpsUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && IsAllowed(uri);

    public static bool IsAllowed(Uri uri) =>
        string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
        AllowedHosts.Contains(uri.IdnHost, StringComparer.OrdinalIgnoreCase) &&
        string.IsNullOrEmpty(uri.UserInfo);

    public static bool TryParseSha256(string? text, out string hash)
    {
        hash = string.Empty;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var token = text.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (token is not { Length: 64 } || !token.All(Uri.IsHexDigit))
            return false;

        hash = token.ToLowerInvariant();
        return true;
    }
}
