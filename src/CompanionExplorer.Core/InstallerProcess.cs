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
        // El .cmd espera unos segundos y recién ahí abre el setup. `start` lo
        // suelta del árbol del núcleo: si no, al cerrar Companion ese árbol
        // mata el instalador antes de copiar los archivos.
        var launcher = WriteDelayedLauncher(installerPath);
        var directory = Path.GetDirectoryName(launcher) ?? Path.GetTempPath();
        var start = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/c start \"\" /D \"" + directory + "\" \"" + launcher + "\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = directory
        };

        foreach (var name in SecretNames)
            start.Environment.Remove(name);

        return start;
    }

    public static string WriteDelayedLauncher(string installerPath)
    {
        var launcher = installerPath + ".cmd";
        var script = "@echo off\r\n" +
                     "timeout /t 4 /nobreak >nul\r\n" +
                     "start \"\" \"" + installerPath + "\" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS\r\n";
        File.WriteAllText(launcher, script);
        return launcher;
    }
}
