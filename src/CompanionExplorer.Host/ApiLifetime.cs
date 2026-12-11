using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using CompanionExplorer.Core;

namespace CompanionExplorer.Host;

/// <summary>
/// Levanta el API publicado al lado de la ventana, sin consola.
/// En desarrollo, si no hay exe, asume que ya corre en el puerto 5080.
/// No se engancha a un proceso que no conoce el token.
/// </summary>
public static class ApiLifetime
{
    public const string LoopbackHealth = "http://127.0.0.1:5080/health";

    private static Process? _api;

    public static string? Token { get; private set; }

    public static async Task EnsureRunningAsync(CancellationToken cancellationToken = default)
    {
        var brandId = BrandSelection.ResolveId(Environment.GetEnvironmentVariable("COMPANION_BRAND"));
        Token = ApiTokenFile.LoadOrCreate();

        var probe = await ProbeAsync(Token, cancellationToken);
        if (probe == LoopbackProbe.Ours)
            return;

        if (probe == LoopbackProbe.Foreign)
            throw new InvalidOperationException("127.0.0.1:5080 está ocupado por un proceso que no es este Companion. Cerralo y volvé a abrir.");

        var apiExe = FindApiExecutable();
        if (apiExe is null)
            return;

        var apiDir = Path.GetDirectoryName(apiExe)!;
        var start = new ProcessStartInfo
        {
            FileName = apiExe,
            WorkingDirectory = apiDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        ApiProcessEnvironment.Apply(start, Token, brandId);

        _api = Process.Start(start);
        if (_api is null)
            throw new InvalidOperationException("No se pudo iniciar el núcleo.");

        var deadline = DateTime.UtcNow.AddSeconds(45);
        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_api.HasExited)
                throw new InvalidOperationException($"El núcleo se cerró (código {_api.ExitCode}). Revisá companion-api.err.log.");

            if (await ProbeAsync(Token, cancellationToken) == LoopbackProbe.Ours)
                return;

            await Task.Delay(250, cancellationToken);
        }

        throw new TimeoutException("El núcleo no respondió en 127.0.0.1:5080.");
    }

    public static void Stop()
    {
        if (_api is null || _api.HasExited)
            return;

        try
        {
            _api.Kill(entireProcessTree: false);
        }
        catch
        {
            // The window is already closing.
        }
    }

    internal static async Task<LoopbackProbe> ProbeAsync(string token, CancellationToken cancellationToken)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using var request = new HttpRequestMessage(HttpMethod.Get, LoopbackHealth);
            request.Headers.Authorization = new AuthenticationHeaderValue(ApiAccessToken.Scheme, token);
            using var response = await http.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
                return LoopbackProbe.Ours;
            return LoopbackProbe.Foreign;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return LoopbackProbe.Down;
        }
    }

    private static string? FindApiExecutable()
    {
        var direct = Path.Combine(AppContext.BaseDirectory, "api", "CompanionExplorer.Api.exe");
        return File.Exists(direct) ? direct : null;
    }
}

internal enum LoopbackProbe
{
    Down,
    Ours,
    Foreign
}
