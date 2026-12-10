using System.Text.Json;
using System.Text.Json.Serialization;

namespace CompanionExplorer.Core.Search;

public sealed record ModelFileSpec(
    string Name,
    string? Url,
    string? Sha256);

public sealed record ModelBundleSpec(
    string Id,
    string Label,
    int Dimensions,
    IReadOnlyList<ModelFileSpec> Files);

public sealed record ModelManifest(
    string DefaultModelId,
    IReadOnlyList<ModelBundleSpec> Bundles);

public static class ModelManifestIO
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static ModelManifest? TryRead(string manifestPath)
    {
        if (!File.Exists(manifestPath))
            return null;

        try
        {
            var json = File.ReadAllText(manifestPath);
            return JsonSerializer.Deserialize<ModelManifest>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    public static bool BundleIsComplete(ModelBundleSpec bundle)
    {
        var dir = ModelPaths.BundleDirectory(bundle.Id);
        if (!Directory.Exists(dir))
            return false;

        foreach (var file in bundle.Files)
        {
            var path = Path.Combine(dir, file.Name);
            if (!File.Exists(path))
                return false;
        }

        return bundle.Files.Count > 0;
    }

    public static bool HashesMatch(ModelBundleSpec bundle)
    {
        if (!ModelDownloadRules.IsSafeSegment(bundle.Id) || bundle.Files.Count == 0)
            return false;

        string dir;
        try
        {
            dir = ModelPaths.BundleDirectory(bundle.Id);
        }
        catch (ArgumentException)
        {
            return false;
        }

        foreach (var file in bundle.Files)
        {
            if (!ModelDownloadRules.IsSafeSegment(file.Name) || !ModelDownloadRules.IsSha256(file.Sha256))
                return false;

            var path = Path.Combine(dir, file.Name);
            if (!File.Exists(path))
                return false;

            if (!string.Equals(Sha256File.Compute(path), file.Sha256, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }
}

public static class Sha256File
{
    public static string Compute(string filePath)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexString(sha.ComputeHash(stream));
    }
}