using System.Net.Http;

namespace CompanionExplorer.Core.Search;

/// <summary>
/// Deja el modelo por defecto en <see cref="ModelPaths.ModelsDirectory"/>.
/// La descarga la hace Companion; el usuario no elige carpetas sueltas en el disco.
/// </summary>
public sealed class ModelInstaller
{
    private readonly object _gate = new();
    private ModelInstallStatus _status;

    public ModelInstaller()
    {
        _status = BuildStatus(ModelInstallPhase.NotConfigured, null, "Sin manifest de modelos.");
    }

    public ModelInstallStatus CurrentStatus
    {
        get
        {
            lock (_gate)
                return _status;
        }
    }

    public Task<ModelInstallStatus> EnsureDefaultBundleAsync(CancellationToken cancellationToken = default)
    {
        var manifest = ModelManifestIO.TryRead(ModelPaths.ManifestPath);
        var bundleId = manifest?.DefaultModelId;
        if (string.IsNullOrWhiteSpace(bundleId))
        {
            var missing = BuildStatus(
                ModelInstallPhase.NotConfigured,
                null,
                "No hay manifest de modelos. El release debe incluir models/manifest.json.");
            SetStatus(missing);
            return Task.FromResult(missing);
        }

        return EnsureBundleAsync(bundleId, cancellationToken);
    }

    public async Task<ModelInstallStatus> EnsureBundleAsync(string bundleId, CancellationToken cancellationToken = default)
    {
        if (!ModelDownloadRules.IsSafeSegment(bundleId))
        {
            var badId = BuildStatus(ModelInstallPhase.NotConfigured, null, "Id de bundle inválido.");
            SetStatus(badId);
            return badId;
        }

        lock (_gate)
        {
            if (_status.Phase is ModelInstallPhase.Downloading)
                return _status;
            if (_status.Phase is ModelInstallPhase.Ready &&
                string.Equals(_status.ActiveBundleId, bundleId, StringComparison.OrdinalIgnoreCase))
                return _status;
        }

        var manifest = ModelManifestIO.TryRead(ModelPaths.ManifestPath);
        if (manifest is null)
        {
            var missing = BuildStatus(
                ModelInstallPhase.NotConfigured,
                null,
                "No hay manifest de modelos.");
            SetStatus(missing);
            return missing;
        }

        var bundle = manifest.Bundles.FirstOrDefault(b =>
            string.Equals(b.Id, bundleId, StringComparison.OrdinalIgnoreCase));
        if (bundle is null)
        {
            var bad = BuildStatus(
                ModelInstallPhase.NotConfigured,
                bundleId,
                $"El manifest no define el bundle «{bundleId}».");
            SetStatus(bad);
            return bad;
        }

        string bundleDir;
        try
        {
            bundleDir = ModelPaths.BundleDirectory(bundle.Id);
        }
        catch (ArgumentException)
        {
            var badDir = BuildStatus(ModelInstallPhase.NotConfigured, null, "Id de bundle inválido.");
            SetStatus(badDir);
            return badDir;
        }

        if (ModelManifestIO.HashesMatch(bundle))
        {
            var ready = BuildStatus(
                ModelInstallPhase.Ready,
                bundle.Id,
                "Modelo local listo (junto a la instalación).");
            SetStatus(ready);
            return ready;
        }

        var filesNeedingDownload = bundle.Files
            .Where(f => !FileMatches(bundleDir, f))
            .ToList();

        if (filesNeedingDownload.Any(f =>
                !ModelDownloadRules.IsSafeSegment(f.Name) ||
                !ModelDownloadRules.IsSha256(f.Sha256) ||
                !ModelDownloadRules.IsAllowedUrl(f.Url)))
        {
            var missing = BuildStatus(
                ModelInstallPhase.Missing,
                bundle.Id,
                "Faltan archivos ONNX con URL https y SHA-256. El release debe completar manifest.json.");
            SetStatus(missing);
            return missing;
        }

        SetStatus(BuildStatus(ModelInstallPhase.Downloading, bundle.Id, "Descargando modelo visual…"));
        Directory.CreateDirectory(bundleDir);

        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromMinutes(30)
        };
        foreach (var file in filesNeedingDownload)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var target = Path.Combine(bundleDir, file.Name);
            var temp = target + ".download";
            var source = new Uri(file.Url!);

            try
            {
                await GuardedDownload.DownloadAsync(
                    http,
                    source,
                    temp,
                    ModelDownloadRules.MaxBytes,
                    uri => ModelDownloadRules.IsAllowedUrl(uri.AbsoluteUri, source.IdnHost),
                    cancellationToken);

                if (!string.Equals(Sha256File.Compute(temp), file.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(temp);
                    var corrupt = BuildStatus(ModelInstallPhase.Missing, bundle.Id, $"Checksum inválido en {file.Name}.");
                    SetStatus(corrupt);
                    return corrupt;
                }

                if (File.Exists(target))
                    File.Delete(target);
                File.Move(temp, target);
            }
            catch
            {
                if (File.Exists(temp))
                    File.Delete(temp);
                throw;
            }
        }

        if (!ModelManifestIO.HashesMatch(bundle))
        {
            var partial = BuildStatus(ModelInstallPhase.Missing, bundle.Id, "La descarga no completó todos los archivos.");
            SetStatus(partial);
            return partial;
        }

        var done = BuildStatus(ModelInstallPhase.Ready, bundle.Id, "Modelo local listo (junto a la instalación).");
        SetStatus(done);
        return done;
    }

    private static ModelInstallStatus BuildStatus(ModelInstallPhase phase, string? bundleId, string message) =>
        new(
            ModelsDirectory: ModelPaths.ModelsDirectory,
            DefaultModelId: bundleId,
            Phase: phase,
            ActiveBundleId: bundleId,
            Message: message);

    private static bool FileMatches(string bundleDir, ModelFileSpec file)
    {
        if (!ModelDownloadRules.IsSafeSegment(file.Name) || !ModelDownloadRules.IsSha256(file.Sha256))
            return false;

        var path = Path.Combine(bundleDir, file.Name);
        return File.Exists(path) &&
            string.Equals(Sha256File.Compute(path), file.Sha256, StringComparison.OrdinalIgnoreCase);
    }

    private void SetStatus(ModelInstallStatus status)
    {
        lock (_gate)
            _status = status;
    }

}