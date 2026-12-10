namespace CompanionExplorer.Core;

/// <summary>
/// Qué documentos puede cargar la ventana. El puente nativo y el token
/// solo valen para estos orígenes.
/// </summary>
public static class WebViewNavigation
{
    public static bool IsAllowed(string? raw, bool allowDevLocal)
    {
        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri))
            return false;

        if (string.Equals(uri.Scheme, "about", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(uri.AbsolutePath, "blank", StringComparison.OrdinalIgnoreCase))
            return true;

        if (IsCompanionLocal(uri))
            return true;

        return allowDevLocal && IsDevLocalhost(uri);
    }

    public static bool IsQuitOrigin(string? raw, bool allowDevLocal)
    {
        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri))
            return false;

        if (IsCompanionLocal(uri))
            return true;

        return allowDevLocal && IsDevLocalhost(uri);
    }

    public static bool IsDevOverride(string? raw) =>
        Uri.TryCreate(raw, UriKind.Absolute, out var uri) && IsDevLocalhost(uri);

    private static bool IsCompanionLocal(Uri uri) =>
        string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(uri.Host, "companion.local", StringComparison.OrdinalIgnoreCase);

    private static bool IsDevLocalhost(Uri uri) =>
        string.Equals(uri.Scheme, "http", StringComparison.OrdinalIgnoreCase) &&
        uri.Host is "localhost" or "127.0.0.1";
}
