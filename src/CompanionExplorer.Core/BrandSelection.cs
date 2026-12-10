namespace CompanionExplorer.Core;

/// <summary>
/// companion es el default. fanger solo entra si COMPANION_BRAND es exactamente fanger.
/// Cualquier otro texto, barras incluidas, no se usa para armar una ruta.
/// </summary>
public static class BrandSelection
{
    public const string DefaultId = "companion";
    public const string FangerId = "fanger";

    public static string ResolveId(string? brandId)
    {
        if (string.IsNullOrWhiteSpace(brandId))
            return DefaultId;

        var id = brandId.Trim().ToLowerInvariant();
        if (id is not (DefaultId or FangerId))
            throw new ArgumentException($"Marca no permitida: '{brandId.Trim()}'. Usá companion, o fanger con COMPANION_BRAND.", nameof(brandId));

        return id;
    }
}
