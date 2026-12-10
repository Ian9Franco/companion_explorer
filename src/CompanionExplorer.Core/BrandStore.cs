using System.Text.Json;

namespace CompanionExplorer.Core;

public sealed class BrandStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public BrandStore(string repoRoot, string? brandId)
    {
        var id = BrandSelection.ResolveId(brandId);
        var dir = Path.GetFullPath(Path.Combine(repoRoot, "brands", id));
        if (!BrandRoots.IsInside(dir, Path.Combine(repoRoot, "brands")))
            throw new ArgumentException($"Marca no permitida: '{id}'.", nameof(brandId));
        BrandDirectory = dir;
        var manifest = Path.Combine(dir, "brand.json");
        if (!File.Exists(manifest))
            throw new ArgumentException($"No existe la marca '{id}' en brands/{id}/brand.json.", nameof(brandId));

        var json = File.ReadAllText(manifest);
        var brand = JsonSerializer.Deserialize<Brand>(json, JsonOptions)
            ?? throw new InvalidOperationException($"brands/{id}/brand.json está vacío.");
        if (!string.Equals(brand.Id, id, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"brands/{id}/brand.json declara id '{brand.Id}'.");

        Current = brand;
        LogoPath = Path.Combine(dir, "logo.svg");
        LogoManualPath = ResolveAsset(dir, "logo-manual.png", LogoPath);
        LogoBrainPath = ResolveAsset(dir, "logo-brain.png", LogoPath);
        IconManualPath = ResolveAsset(dir, "app-icon-manual.ico", LogoManualPath);
        IconBrainPath = ResolveAsset(dir, "app-icon-brain.ico", LogoBrainPath);
        (LogoManualAnimatedPath, LogoManualAnimatedMs) = TryAnimated(dir, "logo-manual-v2.gif");
        (LogoBrainAnimatedPath, LogoBrainAnimatedMs) = TryAnimated(dir, "logo-brain-animado-v2.gif");
    }

    public Brand Current { get; }

    public string BrandDirectory { get; }

    /// <summary>Marca legacy (<c>logo.svg</c>).</summary>
    public string LogoPath { get; }

    public string LogoManualPath { get; }

    public string LogoBrainPath { get; }

    public string IconManualPath { get; }

    public string IconBrainPath { get; }

    /// <summary>GIF de una sola pasada del modo manual, si la marca lo trae.</summary>
    public string? LogoManualAnimatedPath { get; }

    public int? LogoManualAnimatedMs { get; }

    /// <summary>GIF de una sola pasada del modo cerebro, si la marca lo trae.</summary>
    public string? LogoBrainAnimatedPath { get; }

    public int? LogoBrainAnimatedMs { get; }

    private static string ResolveAsset(string brandDir, string fileName, string fallback)
    {
        var candidate = Path.Combine(brandDir, fileName);
        return File.Exists(candidate) ? candidate : fallback;
    }

    private static (string? Path, int? Milliseconds) TryAnimated(string brandDir, string fileName)
    {
        var candidate = Path.Combine(brandDir, fileName);
        if (!File.Exists(candidate))
            return (null, null);

        return (candidate, GifPlayDuration.ReadMilliseconds(candidate));
    }

    public static BrandStore Load(string startDirectory, string? brandId = null)
    {
        return new BrandStore(BrandRoots.Find(startDirectory), brandId);
    }
}
