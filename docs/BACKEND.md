# Backend (.NET)

El backend se divide en una biblioteca de dominio y dos ejecutables que la consumen.

## CompanionExplorer.Core

Ruta: `src/CompanionExplorer.Core/`

Target: `net9.0`. Sin dependencia de ASP.NET. Referenciado por Api, Host y tests.

### Paquetes destacados

SQLite, SkiaSharp, OnnxRuntime (+ DirectML en Windows), ML.Tokenizers, ProtectedData (DPAPI).

### Módulos

| Carpeta / área | Responsabilidad |
|----------------|-----------------|
| `Catalog/` | `CatalogStore`, modelos, scanner, consultas y colecciones |
| Raíz / paths | `FolderExplorer`, `UncPaths`, `WindowsNetworkCatalog`, `AppDataPaths`, `RepoRoot` |
| Thumbnails | `ThumbnailService`, `IThumbnailSource`, `WindowsShellThumbnailExtractor` |
| `Search/` | Cerebro: embeddings, ONNX, settings, secretos, búsqueda |
| Marca | `Brand`, `BrandStore` |
| Medios | `MediaTypes` (MIME, kind por extensión) |
| Utilidades | `AppVersion`, `SearchText` |

### CatalogStore

Punto central de persistencia:

- Abre `catalog.db` en el data dir.
- Migra con `user_version`.
- Expone consultas paginadas, resúmenes, CRUD de bibliotecas y colecciones.

### FolderExplorer

Lectura directa del disco para vista “carpeta”:

- Raíces del sistema.
- Breadcrumbs, ordenación, filtro por `kind`, búsqueda simple.
- Tope de archivos enumerados para evitar bloqueos en árboles enormes.

### ThumbnailService

- Clave de caché: path + tamaño + mtime.
- Windows: extrae del shell cuando se puede.
- Fallback: Skia u origen sin miniatura (`204` en API).

## CompanionExplorer.Api

Ruta: `src/CompanionExplorer.Api/`

Host Kestrel fijo: **`http://127.0.0.1:5080`** (`Program.cs` y `appsettings.json`).

### Archivos de entrada

| Archivo | Rol |
|---------|-----|
| `Program.cs` | DI, CORS, rutas de marca, filesystem, thumb/file |
| `CatalogEndpoints.cs` | Bibliotecas, catálogo, colecciones |
| `BrainEndpoints.cs` | Status, settings, search |
| `AppEndpoints.cs` | Updates desde GitHub |
| `CatalogScanWorker.cs` | Cola de escaneos en `BackgroundService` |
| `ModelBootstrapWorker.cs` | Verifica/descarga modelos ONNX al inicio |
| `AppUpdateService.cs` | Consulta releases y descarga instalador |

### Inyección habitual

En startup se construye `BrandStore.Load`, `CatalogStore` con data dir, `FolderExplorer`, `ThumbnailService`, servicios brain y workers.

### Workers

- **CatalogScanWorker** — serializa scans; opcional rescans al start (`COMPANION_SCAN_ON_START`).
- **ModelBootstrapWorker** — no bloquea exploración si faltan ONNX; log informativo.

## CompanionExplorer.Host

Ruta: `src/CompanionExplorer.Host/`

Target: `net9.0-windows`, WPF, WebView2.

### Flujo de arranque

`App.xaml.cs`:

1. Splash con título de marca (`preloadTitle`).
2. `ApiLifetime.EnsureRunningAsync` — health check o lanza `api/CompanionExplorer.Api.exe`.
3. Abre `MainWindow` con WebView2.

### MainWindow

- URL: `COMPANION_WEB_URL` \| virtual host `companion.local` → carpeta `out/` \| dev `http://localhost:3000`.
- Escucha mensajes de la página WebView:
  - `pick-folder` → `OpenFolderDialog` → postMessage `folder-picked`
  - `brain-mode:on|off` → iconos de ventana
  - `quit-for-update` → cierre coordinado tras update

### ApiLifetime

En **desarrollo**, si no encuentra el exe publicado al lado, **no** inicia proceso: asume API manual en 5080.

## Tests

`tests/CompanionExplorer.Core.Tests/` — xUnit sobre Core únicamente (catálogo, carpetas, thumbnails, brand, brain, embeddings).

Ejecutar: `dotnet test` desde la raíz.

## Solution vs release

`CompanionExplorer.sln` incluye Core, Api y Tests. El Host se publica con `scripts/build-release.ps1` junto al API self-contained en `api/`.

## Dónde extender

| Necesidad | Lugar |
|-----------|-------|
| Nueva regla de catálogo | `CatalogStore` + endpoint en `CatalogEndpoints` |
| Nuevo filtro de carpeta | `FolderExplorer` + query en `Program.cs` |
| Nuevo embedder | `Search/EmbedderRegistry` + settings |
| Nueva marca | Solo `brands/` (sin cambiar Core) |

Rutas HTTP documentadas en [API.md](API.md). Datos en [DATOS-Y-CONFIGURACION.md](DATOS-Y-CONFIGURACION.md).