using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using CompanionExplorer.Core;

namespace CompanionExplorer.Api;

public interface IInstallerTrust
{
    bool TryVerify(string path, out string error);
}

public sealed class WindowsInstallerTrust : IInstallerTrust
{
    public bool TryVerify(string path, out string error)
    {
        error = string.Empty;
        if (!OperatingSystem.IsWindows())
        {
            error = "La firma del instalador solo se comprueba en Windows.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            error = "No está el instalador descargado.";
            return false;
        }

        try
        {
#pragma warning disable SYSLIB0057
            using var cert = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
#pragma warning restore SYSLIB0057
            using var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = X509RevocationMode.Online;
            chain.ChainPolicy.RevocationFlag = X509RevocationFlag.ExcludeRoot;
            if (!chain.Build(cert))
            {
                error = "La cadena de firma del instalador no es de confianza.";
                return false;
            }

            var simple = cert.GetNameInfo(X509NameType.SimpleName, false) ?? string.Empty;
            if (simple.Contains(UpdateAssetRules.ExpectedPublisher, StringComparison.OrdinalIgnoreCase) ||
                cert.Subject.Contains(UpdateAssetRules.ExpectedPublisher, StringComparison.OrdinalIgnoreCase))
                return true;

            error = "El publicador de la firma no es el esperado.";
            return false;
        }
        catch (CryptographicException)
        {
            error = "El instalador no tiene una firma Authenticode válida.";
            return false;
        }
    }
}
