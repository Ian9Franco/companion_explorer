using System.Security.Cryptography;
using System.Text;

namespace CompanionExplorer.Core.Search;

/// <summary>
/// API key del proveedor cifrada con DPAPI (usuario de Windows) y una entropía de la app.
/// Vive en el directorio de datos. Fuera de Windows no se persiste.
/// </summary>
public sealed class BrainSecretStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("CompanionExplorer.BrainSecret.v1");

    private readonly string _apiKeyPath;

    public BrainSecretStore(string dataDirectory)
    {
        if (string.IsNullOrWhiteSpace(dataDirectory))
            throw new ArgumentException("El directorio de datos es obligatorio.", nameof(dataDirectory));

        _apiKeyPath = Path.Combine(dataDirectory, "brain.provider.key");
    }

    public bool HasApiKey() => TryReadApiKey(out var key) && !string.IsNullOrWhiteSpace(key);

    public bool TryReadApiKey(out string? apiKey)
    {
        apiKey = null;
        if (!OperatingSystem.IsWindows() || !File.Exists(_apiKeyPath))
            return false;

        try
        {
            var protectedBytes = File.ReadAllBytes(_apiKeyPath);
            var plain = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            apiKey = Encoding.UTF8.GetString(plain);
            return !string.IsNullOrWhiteSpace(apiKey);
        }
        catch
        {
            return false;
        }
    }

    public void SaveApiKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("La API key no puede estar vacía.", nameof(apiKey));

        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("La clave del proveedor solo se guarda en Windows, cifrada con DPAPI.");

        var plain = Encoding.UTF8.GetBytes(apiKey.Trim());
        var protectedBytes = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(Path.GetDirectoryName(_apiKeyPath)!);
        File.WriteAllBytes(_apiKeyPath, protectedBytes);
        DataDirectoryGuard.Tighten(_apiKeyPath);
    }

    public void ClearApiKey()
    {
        if (File.Exists(_apiKeyPath))
            File.Delete(_apiKeyPath);

        var leftover = _apiKeyPath + ".aes";
        if (File.Exists(leftover))
            File.Delete(leftover);
    }
}
