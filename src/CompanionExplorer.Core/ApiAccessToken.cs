using System.Security.Cryptography;
using System.Text;

namespace CompanionExplorer.Core;

/// <summary>
/// Secreto que el Host le pasa al núcleo. No es una configuración del usuario:
/// quien no lo tiene no habla con 127.0.0.1:5080.
/// </summary>
public static class ApiAccessToken
{
    public const string EnvironmentVariable = "COMPANION_API_TOKEN";
    public const string CookieName = "ce_media";
    public const string Scheme = "Bearer";

    public static string Generate() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    public static bool IsWellFormed(string? token) =>
        token is { Length: 64 } && token.All(static c => Uri.IsHexDigit(c));

    /// <summary>
    /// Compara en tiempo constante. Un token mal formado nunca es válido,
    /// pero igual se hashea para no cortar antes por el largo.
    /// </summary>
    public static bool EqualsConstantTime(string? provided, string? expected)
    {
        var actual = SHA256.HashData(Encoding.UTF8.GetBytes(provided ?? string.Empty));
        var wanted = SHA256.HashData(Encoding.UTF8.GetBytes(expected ?? string.Empty));
        var same = CryptographicOperations.FixedTimeEquals(actual, wanted);
        return same && IsWellFormed(provided) && IsWellFormed(expected);
    }

    public static string? ReadBearer(string? authorization)
    {
        if (string.IsNullOrWhiteSpace(authorization))
            return null;

        const string prefix = "Bearer ";
        if (!authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var token = authorization[prefix.Length..].Trim();
        return token.Length == 0 ? null : token;
    }
}
