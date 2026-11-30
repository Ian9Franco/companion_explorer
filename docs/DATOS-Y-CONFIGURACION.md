# Datos en disco y configuración

Companion guarda **estado propio** aparte de las carpetas de fotos del usuario. Toda escritura relevante va al directorio de datos o a la carpeta de instalación (modelos).

## Directorio de datos de la aplicación

Resolución: `AppDataPaths.Resolve()` en Core.

**Por defecto:** `%LocalAppData%\CompanionExplorer\`

Override: variable o configuración `COMPANION_DATA_DIR`.

| Archivo / carpeta | Descripción |
|-------------------|-------------|
| `catalog.db` | SQLite con bibliotecas, archivos, colecciones (modo WAL) |
| `cache/thumbs/*.jpg` | Miniaturas generadas o cacheadas por `ThumbnailService` |
| `brain.settings.json` | Preferencias del modo cerebro |
| `brain.provider.key` | API key de proveedor cifrada (DPAPI, usuario Windows) |

**Nunca** se escriben archivos multimedia dentro de las bibliotecas del usuario por acciones normales del catálogo.

## Modelos e instalación

| Concepto | Ubicación |
|----------|-----------|
| Manifest en repo | `models/manifest.json` |
| Bundles descargados | `{installRoot}/models/{bundleId}/` (ONNX, vocab, merges, etc.) |

`ModelPaths` determina `installRoot` buscando `CompanionExplorer.Host.exe`, `Start-Companion.bat` o `manifest.json` hacia arriba desde el ejecutable; si no encuentra, puede caer en app data.

Override de raíz de instalación: `COMPANION_INSTALL_DIR`.

## Logs en release portable

Junto al directorio del ZIP (según `Start-Companion.ps1`):

- `companion-api.log`
- `companion-api.err.log`
- `version.txt` (raíz y `api/`)

## Variables de entorno

### Núcleo (`COMPANION_*`)

| Variable | Efecto |
|----------|--------|
| `COMPANION_BRAND` | Marca a cargar (`companion` por defecto) |
| `COMPANION_DATA_DIR` | Carpeta de `catalog.db`, caché, brain |
| `COMPANION_INSTALL_DIR` | Raíz donde vive `models/` |
| `COMPANION_DEFAULT_FOLDER` | Entrada extra en `GET /roots` |
| `COMPANION_SCAN_ON_START` | `false` para no reescanear al arrancar |
| `COMPANION_WEB_URL` | URL que carga WebView2 (override de `out/` o localhost) |
| `COMPANION_BRAIN_PROVIDER_API_KEY` | Clave proveedor (override; no persiste sola) |
| `COMPANION_BRAIN_PROVIDER_ENDPOINT` | Endpoint personalizado de proveedor |

También se pueden definir en `appsettings.json` del proyecto Api (claves con prefijo estándar de configuración ASP.NET).

### Front (`NEXT_PUBLIC_*`)

| Variable | Efecto |
|----------|--------|
| `NEXT_PUBLIC_API_URL` | Base del API (default `http://127.0.0.1:5080`) |

Archivo de ejemplo: `frontend/.env.example` → copiar a `.env.local` en dev.

## Persistencia en el navegador

`usePersistentState` en el front guarda en `localStorage` (no en el núcleo):

- Vista actual, recientes, densidad de grilla, sidebar colapsado
- Línea de tiempo visible, criterio de orden
- Modo cerebro

Los filtros de tipo, extensión, rango de fechas y búsqueda **no** persisten entre sesiones (decisión de UX en `page.tsx`).

## Seguridad y alcance de red

- El API escucha solo en **127.0.0.1:5080** — no está pensado para exponerse a la LAN.
- CORS permite orígenes locales conocidos + `https://companion.local`.
- `/file` y `/thumb` aceptan paths que el proceso puede leer en Windows; no hay autenticación (app de escritorio de un solo usuario).

## Respaldo y migración

Para mover una instalación:

1. Cerrar Companion.
2. Copiar `%LocalAppData%\CompanionExplorer` (o tu `COMPANION_DATA_DIR`) al nuevo equipo.
3. Opcional: copiar `models/` si querés evitar re-descargas.

Para resetear catálogo en dev: borrar `catalog.db` con el API detenido.