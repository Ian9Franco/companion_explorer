using CompanionExplorer.Api;
using CompanionExplorer.Core;
using CompanionExplorer.Core.Catalog;
using CompanionExplorer.Core.Search;

var builder = WebApplication.CreateBuilder(args);

// launchSettings no aplica al .exe publicado: fijamos 5080 para que coincida con el front y el launcher.
builder.WebHost.UseUrls("http://127.0.0.1:5080");

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",
                "http://127.0.0.1:3000",
                "http://localhost:3001",
                "http://127.0.0.1:3001",
                "https://companion.local")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var brandId = builder.Configuration["COMPANION_BRAND"]
    ?? Environment.GetEnvironmentVariable("COMPANION_BRAND");
var brands = BrandStore.Load(AppContext.BaseDirectory, brandId);
builder.Services.AddSingleton(brands);
builder.Services.AddSingleton<FolderExplorer>();
builder.Services.AddSingleton<ModelInstaller>();

// Un solo directorio de datos, fuera de las carpetas del usuario: catalog.db y cache/thumbs.
var dataDirectory = AppDataPaths.Resolve(builder.Configuration["COMPANION_DATA_DIR"]);
builder.Services.AddSingleton(_ => new BrainSettingsStore(dataDirectory));
builder.Services.AddSingleton(_ => new BrainSecretStore(dataDirectory));
builder.Services.AddSingleton<BrainCredentialResolver>();
builder.Services.AddSingleton<EmbedderRegistry>();
builder.Services.AddSingleton<IEmbedder>(sp => sp.GetRequiredService<EmbedderRegistry>());
builder.Services.AddSingleton<BrainSearchService>();
builder.Services.AddSingleton<BrainConfigurationService>();
builder.Services.AddSingleton<AppUpdateService>();
builder.Services.AddHostedService<ModelBootstrapWorker>();
builder.Services.AddSingleton<IThumbnailSource>(_ =>
    new ThumbnailService(Path.Combine(dataDirectory, "cache", "thumbs")));
builder.Services.AddSingleton(_ => new CatalogStore(Path.Combine(dataDirectory, "catalog.db")));
builder.Services.AddSingleton<CatalogScanner>();
builder.Services.AddSingleton<CatalogScanWorker>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<CatalogScanWorker>());

var app = builder.Build();
app.UseCors();
app.MapCatalogEndpoints();
app.MapBrainEndpoints();
app.MapAppEndpoints();

app.MapGet("/health", (BrandStore store) => Results.Ok(new
{
    status = "ok",
    product = store.Current.ProductName
}));

app.MapGet("/brand", (BrandStore store) => Results.Ok(new
{
    store.Current.Id,
    store.Current.ProductName,
    store.Current.WindowTitle,
    store.Current.PreloadTitle,
    logoUrl = "/brand/logo/manual",
    logoManualUrl = "/brand/logo/manual",
    logoBrainUrl = "/brand/logo/brain"
}));

app.MapGet("/brand/logo", (BrandStore store) => ServeBrandLogo(store.LogoManualPath));

app.MapGet("/brand/logo/manual", (BrandStore store) => ServeBrandLogo(store.LogoManualPath));

app.MapGet("/brand/logo/brain", (BrandStore store) => ServeBrandLogo(store.LogoBrainPath));

app.MapGet("/brand/icon/manual", (BrandStore store) => ServeBrandIcon(store.IconManualPath));

app.MapGet("/brand/icon/brain", (BrandStore store) => ServeBrandIcon(store.IconBrainPath));

app.MapGet("/roots", (FolderExplorer explorer) =>
{
    var extraRoot = Environment.GetEnvironmentVariable("COMPANION_DEFAULT_FOLDER");
    return Results.Ok(new
    {
        roots = explorer.GetRoots(extraRoot)
    });
});

app.MapGet("/folders", (
    string? path,
    string? kind,
    string? search,
    string? sort,
    bool? desc,
    bool? recursive,
    FolderExplorer explorer) =>
{
    if (string.IsNullOrWhiteSpace(path))
        return Results.BadRequest(new { error = "El parámetro 'path' es obligatorio." });

    try
    {
        var listing = explorer.ListFolder(path, new FolderQuery(
            Kind: kind,
            Search: search,
            SortBy: sort ?? "date",
            Descending: desc,
            Recursive: recursive ?? false));

        return Results.Ok(listing);
    }
    catch (DirectoryNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (UnauthorizedAccessException ex)
    {
        return Results.Json(new { error = $"Sin acceso a esa carpeta. {ex.Message}" }, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (IOException ex)
    {
        return Results.BadRequest(new { error = $"No se pudo leer la carpeta. {ex.Message}" });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapMethods("/thumb", ["GET", "HEAD"], async (
    string? path,
    int? size,
    HttpContext httpContext,
    IThumbnailSource thumbnailSource,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(path))
        return Results.BadRequest(new { error = "El parámetro 'path' es obligatorio." });

    var fullPath = FolderExplorer.NormalizePath(path);
    if (!File.Exists(fullPath) || !MediaTypes.TryGetKind(fullPath, out _))
        return Results.NotFound(new { error = "No existe el archivo multimedia solicitado." });

    var result = await thumbnailSource.GetThumbnailAsync(fullPath, size ?? 256, cancellationToken);
    if (result is null)
        return Results.NoContent();

    if (httpContext.Request.Headers.IfNoneMatch.Contains(result.ETag))
        return Results.StatusCode(StatusCodes.Status304NotModified);

    httpContext.Response.Headers.ETag = result.ETag;
    httpContext.Response.Headers.CacheControl = "public, max-age=86400";
    return Results.Bytes(result.Bytes, result.ContentType);
});

app.MapMethods("/file", ["GET", "HEAD"], (string? path) =>
{
    if (string.IsNullOrWhiteSpace(path))
        return Results.BadRequest(new { error = "El parámetro 'path' es obligatorio." });

    var fullPath = FolderExplorer.NormalizePath(path);
    var fileInfo = new FileInfo(fullPath);
    if (!fileInfo.Exists || !MediaTypes.TryGetKind(fileInfo.Extension, out _))
        return Results.NotFound(new { error = "No existe el archivo multimedia solicitado." });

    var contentType = MediaTypes.GetContentType(fileInfo.Extension);
    var lastModified = new DateTimeOffset(fileInfo.LastWriteTimeUtc, TimeSpan.Zero);

    return Results.File(
        fullPath,
        contentType: contentType,
        lastModified: lastModified,
        enableRangeProcessing: true);
});

app.Run();

static IResult ServeBrandLogo(string path)
{
    if (!File.Exists(path))
        return Results.NotFound();

    var contentType = path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)
        ? "image/svg+xml"
        : "image/png";
    return Results.File(path, contentType);
}

static IResult ServeBrandIcon(string path)
{
    if (!File.Exists(path))
        return Results.NotFound();
    return Results.File(path, "image/x-icon");
}

public partial class Program;
