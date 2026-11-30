# Arquitectura

Companion Explorer divide responsabilidades en tres ejecutables (o procesos) cooperando por HTTP en loopback.

## Vista general

```
┌─────────────────────────────────────────────────────────────┐
│  CompanionExplorer.Host (WPF + WebView2) — solo release/dev │
│  Carga la UI (dev: localhost, release: companion.local)    │
│  Mensajes: pick-folder, brain-mode, quit-for-update         │
└───────────────────────────┬─────────────────────────────────┘
                            │ HTTP + postMessage
                            ▼
┌─────────────────────────────────────────────────────────────┐
│  Frontend (Next.js, export estático en release)             │
│  Estado en page.tsx · Contrato en lib/api.ts                │
│  Grilla/visor consumen MediaSource (lib/sources.ts)         │
└───────────────────────────┬─────────────────────────────────┘
                            │ fetch → 127.0.0.1:5080
                            ▼
┌─────────────────────────────────────────────────────────────┐
│  CompanionExplorer.Api (ASP.NET Core, Kestrel)              │
│  Rutas REST · CORS para dev · Workers en background         │
└───────────────────────────┬─────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│  CompanionExplorer.Core (biblioteca .NET)                   │
│  Catálogo SQLite · FolderExplorer · Thumbnails · Brain      │
│  BrandStore · Rutas UNC · Tipos MIME                        │
└─────────────────────────────────────────────────────────────┘
```

El **Host** no es obligatorio en desarrollo: alcanza con API + `npm run dev` en el navegador.

## Principios de diseño

### El front no toca el disco

Listados, conteos, miniaturas y archivos originales salen del API. El front serializa filtros en query strings y pagina el catálogo en bloques de 240 ítems (`useCatalogSource`).

### Miniatura ≠ archivo original

Las celdas de la grilla piden `/thumb` (caché + extractor de Windows `IShellItemImageFactory` cuando está disponible). El visor pide `/file` con soporte de rangos (`206`) para streaming. Así una miniatura lenta no bloquea ver la foto a tamaño real.

### Catálogo vs carpeta

| Modo | Fuente | Persistencia |
|------|--------|----------------|
| Vista de biblioteca / colección / todo catalogado | `GET /catalog/files` | SQLite |
| Vista de carpeta | `GET /folders` | Ninguna en el catálogo |

La grilla y el visor hablan con un **`MediaSource`** común; no saben de dónde vienen los ítems.

### Escaneo seguro

`CatalogScanner` marca filas vistas en un `scan_id` y, al terminar bien, borra las que no se vieron. Si el escaneo se **cancela**, no se borra nada. `CatalogScanWorker` procesa **una biblioteca a la vez**.

### Cero escritura en medios del usuario

Solo se escribe en el directorio de datos de la app (base, caché, ajustes de cerebro). Ver [DATOS-Y-CONFIGURACION.md](DATOS-Y-CONFIGURACION.md).

## Proyectos .NET

| Proyecto | Rol |
|----------|-----|
| **Core** | Dominio reutilizable: sin ASP.NET |
| **Api** | Hosting HTTP, registro de endpoints, `CatalogScanWorker`, `ModelBootstrapWorker`, actualizaciones |
| **Host** | `net9.0-windows`, WebView2, arranque del `.exe` del API en portable |
| **Core.Tests** | Pruebas unitarias del dominio |

La solution incluye Core, Api y Tests. El Host se compila desde `scripts/build-release.ps1`.

Detalle por carpetas y clases en [BACKEND.md](BACKEND.md).

## Frontend

Una sola ruta de aplicación (`app/page.tsx`) con tres “pantallas” lógicas: conectando, bienvenida y shell principal. Componentes en `components/shell`, `components/grid`, `components/viewer`.

Ver [FRONTEND.md](FRONTEND.md).

## Arranque en release portable

1. El usuario ejecuta `Start-Companion.bat` o `CompanionExplorer.Host.exe`.
2. `ApiLifetime` comprueba `/health`; si falla, lanza `api/CompanionExplorer.Api.exe` oculto.
3. WebView2 sirve `out/` bajo el host virtual `https://companion.local` (o `COMPANION_WEB_URL`).
4. Al cerrar la ventana, se detiene el árbol de procesos del API.

## CORS y orígenes permitidos

El API permite orígenes de desarrollo (`localhost:3000`, `3001`, etc.) y `https://companion.local` para el host embebido.

## Marca y multi-tenant ligero

`BrandStore` resuelve `brands/{id}/` desde la raíz del repo o del directorio de instalación. El API expone metadatos y archivos de logo/icono. Ver [MARCAS.md](MARCAS.md).

## Búsqueda visual (capas)

El dominio `Search` en Core define embeddings, manifiestos ONNX, configuración y un servicio de búsqueda. El índice sobre `files` es evolutivo; el contrato HTTP ya existe para no acoplar el front al estado interno. Ver [CEREBRO.md](CEREBRO.md).

## Qué aprendimos de Smart Scan

El monolito Python servía UI y procesamiento en un hilo; Pillow y la grilla competían. Acá la UI puede ir en otra máquina (solo dev) y el núcleo escala workers sin bloquear React.

Lista explícita de lo que **no** se portó: [CAMINO.md — Qué no entra](CAMINO.md#qué-no-entra-desde-smart-scan).