using System.Diagnostics;
using CompanionExplorer.Core;

namespace CompanionExplorer.Host;

/// <summary>
/// Entorno del proceso del API: lo que .NET y Companion necesitan, no el bloque entero del usuario.
/// </summary>
internal static class ApiProcessEnvironment
{
    private static readonly string[] Inherited =
    [
        "PATH", "PATHEXT", "SYSTEMROOT", "WINDIR", "COMSPEC",
        "TEMP", "TMP", "LOCALAPPDATA", "APPDATA", "USERPROFILE",
        "HOMEDRIVE", "HOMEPATH", "PROGRAMDATA",
        "COMPUTERNAME", "USERNAME", "USERDOMAIN",
        "PROCESSOR_ARCHITECTURE", "PROCESSOR_IDENTIFIER", "PROCESSOR_LEVEL", "PROCESSOR_REVISION",
        "NUMBER_OF_PROCESSORS", "OS",
        "COMPANION_DEFAULT_FOLDER", "COMPANION_SCAN_ON_START", "COMPANION_INSTALL_DIR", "COMPANION_DATA_DIR",
        "COMPANION_BRAIN_PROVIDER_API_KEY", "COMPANION_BRAIN_PROVIDER_ENDPOINT",
        "ASPNETCORE_ENVIRONMENT"
    ];

    public static void Apply(ProcessStartInfo start, string token, string brandId)
    {
        var keep = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in Inherited)
        {
            var value = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrEmpty(value))
                keep[name] = value;
        }

        start.Environment.Clear();
        foreach (var (name, value) in keep)
            start.Environment[name] = value;

        start.Environment[ApiAccessToken.EnvironmentVariable] = token;
        start.Environment["COMPANION_BRAND"] = brandId;
    }
}
