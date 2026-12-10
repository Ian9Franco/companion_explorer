using System.Diagnostics;

namespace CompanionExplorer.Core;

/// <summary>
/// Cómo se lanza el instalador ya verificado. Sin shell y sin los secretos del proceso.
/// </summary>
public static class InstallerProcess
{
    public static readonly string[] SecretNames =
    [
        ApiAccessToken.EnvironmentVariable,
        "COMPANION_BRAIN_PROVIDER_API_KEY",
        "COMPANION_BRAIN_PROVIDER_ENDPOINT",
        "COMPANION_DATA_DIR",
        "COMPANION_INSTALL_DIR",
        "COMPANION_WEB_URL",
        "COMPANION_DEV_WEB"
    ];

    public static ProcessStartInfo Create(string installerPath)
    {
        var start = new ProcessStartInfo
        {
            FileName = installerPath,
            Arguments = "/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS",
            UseShellExecute = false,
            WorkingDirectory = Path.GetTempPath()
        };

        foreach (var name in SecretNames)
            start.Environment.Remove(name);

        return start;
    }
}
