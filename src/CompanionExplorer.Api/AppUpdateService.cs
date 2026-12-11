using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using CompanionExplorer.Core;
using CompanionExplorer.Core.Search;

namespace CompanionExplorer.Api;

public sealed record AppUpdateInfo(
    string Current,
    string? Latest,
    bool UpdateAvailable,
    string? DownloadUrl,
    string? AssetName,
    string? ReleaseNotesUrl,
    string Message);

public sealed class AppUpdateService
{
    public const string Repository = "Ian9Franco/companion_explorer";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IInstallerTrust _trust;

    public AppUpdateService(IInstallerTrust trust)
    {
        _trust = trust;
    }

    public string CurrentVersion { get; } = AppVersion.Read();

    public async Task<AppUpdateInfo> CheckAsync(CancellationToken cancellationToken)
    {
        var current = CurrentVersion;
        try
        {
            using var http = CreateClient();
            using var response = await http.GetAsync(
                $"https://api.github.com/repos/{Repository}/releases/latest",
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new AppUpdateInfo(current, null, false, null, null, null,
                    "No se pudo consultar GitHub.");
            }

            var payload = await response.Content.ReadFromJsonAsync<GitHubRelease>(JsonOptions, cancellationToken);
            var latest = payload?.TagName?.Trim().TrimStart('v', 'V');
            var asset = SelectInstaller(payload);
            var available = !string.IsNullOrWhiteSpace(latest)
                && AppVersion.IsNewer(latest, current)
                && UpdateAssetRules.IsAllowedHttpsUrl(asset?.BrowserDownloadUrl);
            return new AppUpdateInfo(
                current,
                latest,
                available,
                available ? asset?.BrowserDownloadUrl : null,
                available ? asset?.Name : null,
                payload?.HtmlUrl,
                available
                    ? $"Hay una versión nueva: {latest}."
                    : "Companion está al día.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new AppUpdateInfo(current, null, false, null, null, null, "Sin conexión para buscar actualizaciones.");
        }
    }

    public async Task DownloadAndLaunchAsync(CancellationToken cancellationToken)
    {
        var info = await CheckAsync(cancellationToken);
        if (!info.UpdateAvailable || string.IsNullOrWhiteSpace(info.DownloadUrl))
            throw new InvalidOperationException(info.Message);

        if (!UpdateAssetRules.IsInstallerName(info.AssetName) || !UpdateAssetRules.IsAllowedHttpsUrl(info.DownloadUrl))
            throw new InvalidOperationException("El release no publica CompanionExplorer-Setup.exe en un host permitido.");

        var target = Path.Combine(Path.GetTempPath(), "ce-setup-" + Guid.NewGuid().ToString("N") + ".exe");
        var launched = false;
        try
        {
            using var http = CreateClient();
            var source = new Uri(info.DownloadUrl);
            await GuardedDownload.DownloadAsync(
                http,
                source,
                target,
                UpdateAssetRules.MaxBytes,
                UpdateAssetRules.IsAllowed,
                cancellationToken);

            var publishedChecksum = await TryDownloadChecksumAsync(http, cancellationToken);
            var fileHash = Sha256File.Compute(target);
            var matchesPublished = !string.IsNullOrWhiteSpace(publishedChecksum)
                && string.Equals(fileHash, publishedChecksum, StringComparison.OrdinalIgnoreCase);
            var authenticodeOk = _trust.TryVerify(target, out _);

            if (!InstallerLaunchPolicy.MayLaunch(publishedChecksum, matchesPublished, authenticodeOk, out var launchError))
                throw new InvalidOperationException(launchError);

            var start = InstallerProcess.Create(target);
            using var launcher = Process.Start(start) ?? throw new InvalidOperationException("No se pudo iniciar el instalador.");
            // Esperar a que `start` suelte el .cmd. Si volvemos antes, el cierre
            // de la app alcanza a matar el lanzador y el setup nunca corre.
            if (!launcher.WaitForExit(20_000) || launcher.ExitCode != 0)
                throw new InvalidOperationException("No se pudo programar el instalador.");
            launched = true;
        }
        catch
        {
            if (!launched && File.Exists(target))
                File.Delete(target);
            throw;
        }
    }

    internal static GitHubAsset? SelectInstaller(GitHubRelease? payload) =>
        payload?.Assets?.FirstOrDefault(a =>
            UpdateAssetRules.IsInstallerName(a.Name) &&
            UpdateAssetRules.IsAllowedHttpsUrl(a.BrowserDownloadUrl));

    private static async Task<string?> TryDownloadChecksumAsync(HttpClient http, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(
            $"https://api.github.com/repos/{Repository}/releases/latest",
            cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        var payload = await response.Content.ReadFromJsonAsync<GitHubRelease>(JsonOptions, cancellationToken);
        var asset = payload?.Assets?.FirstOrDefault(a =>
            UpdateAssetRules.IsChecksumName(a.Name) &&
            UpdateAssetRules.IsAllowedHttpsUrl(a.BrowserDownloadUrl));
        if (asset?.BrowserDownloadUrl is null)
            return null;

        var temp = Path.Combine(Path.GetTempPath(), "ce-setup-" + Guid.NewGuid().ToString("N") + ".sha256");
        try
        {
            await GuardedDownload.DownloadAsync(
                http,
                new Uri(asset.BrowserDownloadUrl),
                temp,
                4096,
                UpdateAssetRules.IsAllowed,
                cancellationToken);
            var text = await File.ReadAllTextAsync(temp, cancellationToken);
            return UpdateAssetRules.TryParseSha256(text, out var hash) ? hash : throw new InvalidOperationException("El SHA-256 publicado no es válido.");
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    private static HttpClient CreateClient()
    {
        var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromMinutes(10)
        };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("CompanionExplorer", AppVersion.Read()));
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return http;
    }

    internal sealed class GitHubRelease
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("assets")]
        public List<GitHubAsset>? Assets { get; set; }
    }

    internal sealed class GitHubAsset
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("browser_download_url")]
        public string? BrowserDownloadUrl { get; set; }
    }
}
