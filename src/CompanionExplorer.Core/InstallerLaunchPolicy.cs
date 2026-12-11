namespace CompanionExplorer.Core;

/// <summary>
/// Decisión de lanzar el instalador descargado: hash publicado en el release o firma Authenticode.
/// </summary>
public static class InstallerLaunchPolicy
{
    public static bool MayLaunch(
        string? publishedChecksum,
        bool fileMatchesPublishedChecksum,
        bool authenticodeTrusted,
        out string error)
    {
        if (!string.IsNullOrWhiteSpace(publishedChecksum))
        {
            if (!fileMatchesPublishedChecksum)
            {
                error = "El instalador no coincide con el SHA-256 publicado.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        if (authenticodeTrusted)
        {
            error = string.Empty;
            return true;
        }

        error =
            "El release no publica CompanionExplorer-Setup.exe.sha256 y el instalador no tiene una firma Authenticode válida del publicador esperado.";
        return false;
    }
}