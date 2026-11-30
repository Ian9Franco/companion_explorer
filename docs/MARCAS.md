# Marcas y sabores

Companion Explorer se empaqueta **una vez** y se personaliza con carpetas bajo `brands/`. No hay forks de código por compañía.

## Marcas incluidas

| Id | Uso |
|----|-----|
| `companion` | Producto genérico de la familia Companion (por defecto) |
| `fanger` | Mismo programa, identidad Fanger Design (preload, logos) |

Activar en runtime:

```powershell
$env:COMPANION_BRAND = "fanger"
```

O en `launchSettings.json` / instalador / variables del usuario.

## Estructura de una marca

```
brands/{id}/
  brand.json           # Metadatos
  logo.svg             # Legacy / fallback
  logo-manual.png      # Modo explorador (opcional; cae en logo.svg)
  logo-brain.png       # Modo cerebro (opcional)
  app-icon-manual.ico  # Ventana y bandeja, modo manual
  app-icon-brain.ico   # Ventana y bandeja, modo cerebro
```

### `brand.json`

Campos esperados (ver `Brand.cs`):

| Campo | Ejemplo | Uso |
|-------|---------|-----|
| `id` | `companion` | Debe coincidir con el nombre de carpeta |
| `productName` | `Companion Explorer` | Texto en sidebar |
| `windowTitle` | `Companion Explorer` | Título del documento / ventana |
| `preloadTitle` | `Companion` | Splash del Host |

Ejemplo companion: `brands/companion/brand.json`.

## Resolución de assets

`BrandStore` (`src/CompanionExplorer.Core/BrandStore.cs`):

1. Localiza la raíz del repo o instalación con `RepoRoot.Find`.
2. Lee `brands/{id}/brand.json`.
3. Para cada asset, si el archivo específico no existe, usa fallback (`logo.svg` o `logo-manual.png`).

## Lo que expone el API

| Ruta | Contenido |
|------|-----------|
| `GET /brand` | JSON con `logoUrl`, `logoManualUrl`, `logoBrainUrl` (paths relativos) |
| `GET /brand/logo/manual` | PNG/SVG manual |
| `GET /brand/logo/brain` | PNG cerebro |
| `GET /brand/icon/manual` | ICO título de ventana |
| `GET /brand/icon/brain` | ICO cerebro |
| `GET /brand/logo` | Alias al logo manual (compatibilidad) |

El front construye URLs absolutas con `NEXT_PUBLIC_API_URL` (`brandLogoUrl()` en `api.ts`).

## Interfaz

- **Welcome** y **Sidebar**: imagen de marca según `brainMode`.
- **Favicon**: `page.tsx` inserta `<link rel="icon">` apuntando al logo activo.
- **Host**: `MainWindow` y `BrandIcons` cambian icono de ventana al recibir `brain-mode:*` por WebView.

## Añadir una marca nueva

1. Crear `brands/mimarca/brand.json` con `id` coherente.
2. Añadir `logo.svg` como mínimo; opcionalmente PNG e ICO por modo.
3. Copiar `brands/` en el stage de release (`build-release.ps1` ya lo hace para las existentes).
4. Arrancar con `COMPANION_BRAND=mimarca`.

No hace falta recompilar el front: los assets los sirve el API.

## Herramientas

`scripts/process-mode-logos.py` — utilidad para generar variantes manual/cerebro a partir de arte fuente (consultar script para uso).

## Pruebas

`tests/CompanionExplorer.Core.Tests/BrandStoreTests.cs` valida carga y fallbacks.