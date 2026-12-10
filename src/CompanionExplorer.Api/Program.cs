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

var apiToken = ApiTokenMiddleware.ResolveToken(builder);

var brandId = builder.Configuration["COMPANION_BRAND"]
    ?? Environment.GetEnvironmentVariable("COMPANION_BRAND");
var brands = BrandStore.Load(AppContext.BaseDirectory, brandId);
builder.Services.AddSingleton(brands);
builder.Services.AddSingleton<FolderExplorer>();
builder.Services.AddSingleton<ModelInstaller>();

// Un solo directorio de datos, fuera de las carpetas del usuario: catalog.db y cache/thumbs.
var dataDirectory = AppDataPaths.Resolve(builder.Configuration["COMPANION_DATA_DIR"]);
DataDirectoryGuard.EnsureLocal(dataDirectory);
Directory.CreateDirectory(dataDirectory);
DataDirectoryGuard.Tighten(dataDirectory);
builder.Services.AddSingleton(_ => new BrainSettingsStore(dataDirectory));
builder.Services.AddSingleton(_ => new BrainSecretStore(dataDirectory));
builder.Services.AddSingleton<BrainCredentialResolver>();
builder.Services.AddSingleton<EmbedderRegistry>();
builder.Services.AddSingleton<IEmbedder>(sp => sp.GetRequiredService<EmbedderRegistry>());
builder.Services.AddSingleton<BrainSearchService>();
builder.Services.AddSingleton<BrainConfigurationService>();
builder.Services.AddSingleton<IInstallerTrust, WindowsInstallerTrust>();
builder.Services.AddSingleton<AppUpdateService>();
builder.Services.AddSingleton<MediaAccessGate>();
builder.Services.AddHostedService<ModelBootstrapWorker>();
builder.Services.AddSingleton<IThumbnailSource>(_ =>
    new ThumbnailService(Path.Combine(dataDirectory, "cache", "thumbs")));
builder.Services.AddSingleton(_ => new CatalogStore(Path.Combine(dataDirectory, "catalog.db")));
builder.Services.AddSingleton<CatalogScanner>();
builder.Services.AddSingleton<CatalogScanWorker>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<CatalogScanWorker>());

var app = builder.Build();
app.UseCors();
app.UseApiToken(apiToken);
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
    logoBrainUrl = "/brand/logo/brain",
    logoManualAnimatedUrl = store.LogoManualAnimatedPath is null ? null : "/brand/logo/manual/animated",
    logoManualAnimatedMs = store.LogoManualAnimatedMs,
    logoBrainAnimatedUrl = store.LogoBrainAnimatedPath is null ? null : "/brand/logo/brain/animated",
    logoBrainAnimatedMs = store.LogoBrainAnimatedMs
}));

app.MapGet("/brand/logo", (HttpContext http, BrandStore store) => ServeBrandLogo(http, store.LogoManualPath));

app.MapGet("/brand/logo/manual", (HttpContext http, BrandStore store) => ServeBrandLogo(http, store.LogoManualPath));

app.MapGet("/brand/logo/brain", (HttpContext http, BrandStore store) => ServeBrandLogo(http, store.LogoBrainPath));

app.MapGet("/brand/logo/manual/animated", (HttpContext http, BrandStore store) => ServeBrandLogo(http, store.LogoManualAnimatedPath));

app.MapGet("/brand/logo/brain/animated", (HttpContext http, BrandStore store) => ServeBrandLogo(http, store.LogoBrainAnimatedPath));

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

app.MapPost("/network/approve", (HostRequest? request, MediaAccessGate access) =>
{
    if (request is null || string.IsNullOrWhiteSpace(request.Host))
        return Results.BadRequest(new { error = "Falta el equipo." });

    try
    {
        access.ApproveHost(request.Host);
        return Results.Ok(new { approved = true });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapGet("/folders", (
    string? path,
    string? kind,
    string? search,
    string? sort,
    bool? desc,
    bool? recursive,
    FolderExplorer explorer,
    MediaAccessGate access) =>
{
    if (string.IsNullOrWhiteSpace(path))
        return Results.BadRequest(new { error = "El parámetro 'path' es obligatorio." });

    if (MediaAccessGate.IsDevicePath(path))
        return Results.BadRequest(new { error = "Esa ruta no se puede abrir." });

    if (access.TryGetBlockedUncHost(path, out _))
        return Results.Json(
            new
            {
                error = "Confirmá el equipo antes de abrirlo. Windows puede identificarte ante ese servidor.",
                code = MediaAccessGate.UncApprovalCode
            },
            statusCode: StatusCodes.Status403Forbidden);

    try
    {
        var listing = explorer.ListFolder(path, new FolderQuery(
            Kind: kind,
            Search: search,
            SortBy: sort ?? "date",
            Descending: desc,
            Recursive: recursive ?? false));

        access.RememberOpened(listing.Path);
        return Results.Ok(listing);
    }
    catch (DirectoryNotFoundException)
    {
        return Results.NotFound(new { error = "No se pudo abrir la carpeta." });
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Json(new { error = "Sin acceso a esa carpeta." }, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (IOException)
    {
        return Results.BadRequest(new { error = "No se pudo leer la carpeta." });
    }
    catch (ArgumentException)
    {
        return Results.BadRequest(new { error = "La ruta no es válida." });
    }
});

app.MapMethods("/thumb", ["GET", "HEAD"], async (
    string? path,
    int? size,
    HttpContext httpContext,
    IThumbnailSource thumbnailSource,
    MediaAccessGate access,
    CatalogStore store,
    CancellationToken cancellationToken) =>
{
    if (!TryResolveMedia(path, access, store, out var fullPath, out var failure))
        return failure!;

    if (fullPath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        return Results.NoContent();

    var result = await thumbnailSource.GetThumbnailAsync(fullPath, size ?? 256, cancellationToken);
    if (result is null)
        return Results.NoContent();

    if (httpContext.Request.Headers.IfNoneMatch.Contains(result.ETag))
        return Results.StatusCode(StatusCodes.Status304NotModified);

    httpContext.Response.Headers.ETag = result.ETag;
    httpContext.Response.Headers.CacheControl = "private, max-age=86400";
    httpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
    return Results.Bytes(result.Bytes, result.ContentType);
});

app.MapMethods("/file", ["GET", "HEAD"], (
    string? path,
    HttpContext httpContext,
    MediaAccessGate access,
    CatalogStore store) =>
{
    if (!TryResolveMedia(path, access, store, out var fullPath, out var failure))
        return failure!;

    var fileInfo = new FileInfo(fullPath);
    if (!fileInfo.Exists || !MediaTypes.TryGetKind(fileInfo.Extension, out _))
        return Results.NotFound(new { error = "No existe el archivo multimedia solicitado." });

    var contentType = MediaTypes.GetContentType(fileInfo.Extension);
    var lastModified = new DateTimeOffset(fileInfo.LastWriteTimeUtc, TimeSpan.Zero);
    var svg = fileInfo.Extension.Equals(".svg", StringComparison.OrdinalIgnoreCase);
    httpContext.Response.OnStarting(() =>
    {
        httpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (svg)
            httpContext.Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'; script-src 'none'";
        return Task.CompletedTask;
    });

    return Results.File(
        fullPath,
        contentType: contentType,
        fileDownloadName: svg ? fileInfo.Name : null,
        lastModified: lastModified,
        enableRangeProcessing: true);
});

app.Run();

static bool TryResolveMedia(
    string? path,
    MediaAccessGate access,
    CatalogStore store,
    out string fullPath,
    out IResult? failure)
{
    fullPath = string.Empty;
    failure = null;
    if (string.IsNullOrWhiteSpace(path))
    {
        failure = Results.BadRequest(new { error = "El parámetro 'path' es obligatorio." });
        return false;
    }

    if (MediaAccessGate.IsDevicePath(path))
    {
        failure = Results.BadRequest(new { error = "Esa ruta no se puede abrir." });
        return false;
    }

    if (access.TryGetBlockedUncHost(path, out _))
    {
        failure = Results.Json(
            new { error = "Ese equipo de red no está confirmado.", code = MediaAccessGate.UncApprovalCode },
            statusCode: StatusCodes.Status403Forbidden);
        return false;
    }

    string requested;
    try
    {
        requested = FolderExplorer.NormalizePath(path);
        fullPath = requested;
    }
    catch (ArgumentException)
    {
        failure = Results.BadRequest(new { error = "La ruta no es válida." });
        return false;
    }

    var info = new FileInfo(requested);
    if (info.Exists && info.Attributes.HasFlag(FileAttributes.ReparsePoint))
    {
        try
        {
            var target = info.ResolveLinkTarget(returnFinalTarget: false);
            if (target is not null)
            {
                if (MediaAccessGate.IsDevicePath(target.FullName) || access.TryGetBlockedUncHost(target.FullName, out _))
                {
                    failure = Results.Json(
                        new { error = "Ese equipo de red no está confirmado.", code = MediaAccessGate.UncApprovalCode },
                        statusCode: StatusCodes.Status403Forbidden);
                    return false;
                }

                fullPath = Path.GetFullPath(target.FullName);
            }
        }
        catch (IOException)
        {
            failure = Results.NotFound(new { error = "No existe el archivo multimedia solicitado." });
            return false;
        }
    }

    if (MediaAccessGate.IsDevicePath(fullPath) || access.TryGetBlockedUncHost(fullPath, out _))
    {
        failure = Results.Json(
            new { error = "Ese equipo de red no está confirmado.", code = MediaAccessGate.UncApprovalCode },
            statusCode: StatusCodes.Status403Forbidden);
        return false;
    }

    if (!MediaTypes.TryGetKind(path, out _) || !MediaTypes.TryGetKind(fullPath, out _))
    {
        failure = Results.NotFound(new { error = "No existe el archivo multimedia solicitado." });
        return false;
    }

    var sameFile = string.Equals(
        fullPath,
        requested,
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    var cataloged = store.ContainsFile(fullPath) || (sameFile && store.ContainsFile(requested));
    var libraries = store.ListLibraries().Select(library => library.Path);
    if (!access.CanReadMedia(fullPath, libraries, cataloged))
    {
        failure = Results.Json(
            new { error = "Ese archivo no está en una carpeta abierta ni en el catálogo." },
            statusCode: StatusCodes.Status403Forbidden);
        return false;
    }

    if (!File.Exists(fullPath))
    {
        failure = Results.NotFound(new { error = "No existe el archivo multimedia solicitado." });
        return false;
    }

    return true;
}

static IResult ServeBrandLogo(HttpContext http, string? path)
{
    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        return Results.NotFound();

    var svg = path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase);
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    if (svg)
        http.Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'; script-src 'none'";

    var contentType = path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)
        ? "image/gif"
        : svg ? "image/svg+xml" : "image/png";
    return Results.File(path, contentType);
}

static IResult ServeBrandIcon(string path)
{
    if (!File.Exists(path))
        return Results.NotFound();
    return Results.File(path, "image/x-icon");
}

sealed record HostRequest(string? Host);

public partial class Program;
