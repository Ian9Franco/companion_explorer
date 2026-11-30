# Cerebro — búsqueda visual e IA local

El **modo cerebro** en la interfaz cambia marca visual (logo/favicon), ajustes y endpoints de búsqueda. La capa de dominio vive en `CompanionExplorer.Core/Search` y se expone desde `BrainEndpoints.cs`.

## Objetivo de producto

Permitir **buscar por significado** (“atardecer en la playa”) sobre el mismo catálogo que ya lista fotos y video, sin reemplazar filtros clásicos. La búsqueda visual se suma **después** de que explorar y catalogar ya se sientan mejor que el Explorador de Windows.

## Estado actual (honesto)

| Pieza | Estado |
|-------|--------|
| Modelo de datos `Embedding` | Implementado en Core |
| Configuración JSON + API key cifrada (DPAPI) | Implementado |
| Manifiesto de bundles ONNX + instalador | Implementado (`ModelInstaller`, worker al arrancar) |
| Endpoints `/brain/status`, `/brain/settings`, `/brain/search` | Expuestos |
| Índice vectorial persistente sobre todos los medios | En roadmap |
| Embedder productivo con índice lleno | Parcial / placeholders según bundle |

Al arrancar el API en dev sin ONNX en `models/`, es normal ver logs de modelos faltantes; el explorador sigue funcionando.

## Componentes en Core

| Área | Archivos / tipos |
|------|------------------|
| Ajustes | `BrainSettingsStore`, `BrainSettings`, DTOs |
| Secretos | `BrainSecretStore` (DPAPI en Windows) |
| Credenciales proveedor | `BrainProviderCredentials`, `BrainCredentialResolver` |
| Embedders | `IEmbedder`, `EmbedderRegistry`, `OnnxBundleEmbedder`, `LocalBundleEmbedder`, `NullEmbedder`, `ProviderEmbedderPlaceholder` |
| Búsqueda | `BrainSearchService`, `BrainConfigurationService` |
| ONNX | `ModelPaths`, `ModelManifest`, `OnnxEmbeddingMath`, `OnnxClipImagePreprocessor` |

El tipo `Embedding` almacena id de modelo, dimensiones y vector; valida longitud, NaN e infinitos al construirse.

## HTTP

Ver [API.md](API.md#cerebro).

- **GET `/brain/status`** — fase, si el índice/embedder están listos, conteo de vectores, mensaje para UI.
- **GET/PUT `/brain/settings`** — preferencias de embedder local vs proveedor, bundle, clave API (escritura no devuelve secretos).
- **GET `/brain/search?q=&limit=`** — búsqueda semántica cuando el servicio está listo.

## Modelos en disco

En el repositorio: `models/manifest.json` describe bundles (archivos `image.onnx`, `text.onnx`, vocabulario, etc.).

En runtime, `ModelPaths` busca la carpeta `models/` junto al instalador (`Start-Companion.bat`, `Host.exe`) o usa `COMPANION_INSTALL_DIR` / app data.

`ModelBootstrapWorker` en el API verifica presencia y puede descargar según URLs del manifest (release puede hacer **prefetch** en el build).

## Configuración y secretos

| Ubicación | Contenido |
|-----------|-----------|
| `{dataDir}/brain.settings.json` | Preferencias editables en UI |
| `{dataDir}/brain.provider.key` | API key cifrada con DPAPI (usuario Windows) |
| Variables `COMPANION_BRAIN_PROVIDER_*` | Overrides puntuales (ver [DATOS-Y-CONFIGURACION.md](DATOS-Y-CONFIGURACION.md)) |

Companion **no** distribuye claves de proveedores cloud; el usuario las configura si en el futuro elige embedder “proveedor”.

## Integración en el front

Archivo: `frontend/app/page.tsx` y `BrainSettingsMenu.tsx`.

- `brainMode` se persiste en `localStorage` vía `usePersistentState`.
- Al activar cerebro, se limpia la búsqueda textual del catálogo (evita mezclar paradigmas).
- Polling de `brain/status` y carga de `brain/settings` mientras el API está online.
- Mensajes al Host: `brain-mode:on` / `brain-mode:off` para cambiar icono de ventana y bandeja (`BrandIcons`).

Logos servidos: `/brand/logo/brain` y `/brand/icon/brain`.

## Roadmap técnico (fase 3)

Resumen de [CAMINO.md](CAMINO.md):

1. Índice con id de modelo por vector (sin pisar índice viejo al cambiar modelo).
2. Worker de embedding en background (imagen; video multi-frame con deduplicación en resultados).
3. ONNX + DirectML en Windows; alternativa proceso externo si un modelo no exporta bien.
4. Pantalla de resultados brain-first integrada en toolbar/búsqueda.

## Tests relacionados

`BrainSearchServiceTests`, `BrainConfigurationServiceTests`, `BrainSecretStoreTests`, `EmbeddingTests`, `OnnxEmbeddingMathTests`.