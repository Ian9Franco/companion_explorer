# Frontend (Next.js)

Ruta: `frontend/`

Stack: **Next.js 15** (App Router), **React 19**, **TypeScript**, **motion** para animaciones, **lucide-react** para iconos.

Build: `output: "export"` en `next.config.ts` → carpeta `frontend/out/` para release embebido.

## Rutas

| Archivo | Rol |
|---------|-----|
| `app/layout.tsx` | Fuente Poppins, metadata estática, CSS global |
| `app/page.tsx` | Toda la aplicación (`ExplorerPage`) |
| `app/globals.css` | Design system (shell, grilla, visor, cerebro) |

No hay router multi-página: la navegación es estado interno (`View`).

## Contrato con el núcleo

`lib/api.ts`:

- `API_URL` desde `process.env.NEXT_PUBLIC_API_URL`.
- Tipos TypeScript alineados con JSON del API.
- Objeto `api` con métodos async (`api.libraries()`, `api.catalogFiles()`, etc.).
- Helpers: `catalogParams`, `thumbUrl`, `fileUrl`, `brandLogoUrl`.

Comentario de archivo: el front **no lee el disco**.

## Fuentes de datos (`lib/sources.ts`)

Abstracción **`MediaSource`** para grilla y visor:

| Implementación | Cuándo |
|----------------|--------|
| `useCatalogSource` | Vistas all / library / collection |
| `useFolderSource` | Vista folder |

Catálogo:

- Páginas de **240** ítems, caché por número de página en ref.
- Mantiene datos previos mientras carga el siguiente filtro (sin parpadeo vacío).

Carpeta:

- Un solo listado del API; filtros de extensión/fecha en cliente.

`messageOf()` traduce errores a copy de UI.

## Estado en `page.tsx`

Documentado en el comentario inicial del archivo.

### Pantallas lógicas

1. **connecting** — splash hasta `GET /health` + bootstrap.
2. **Welcome** — online, sin bibliotecas/colecciones y sin carpeta abierta.
3. **Shell** — sidebar + toolbar + grilla + opcional timeline + visor.

### Persistido (`usePersistentState`)

Vista, recientes, densidad de grilla, layout de carpeta, sidebar colapsado, rail de timeline, orden, modo cerebro.

### Volátil

Tipo de medio, extensiones, rango de fechas, búsqueda (debounce ~180 ms), recursivo en carpeta, selección, visor abierto, audio mini player.

### `refreshToken`

Counter que fuerza recarga del `MediaSource` actual sin resetear scroll (post-escaneo, colección actualizada).

### Bridge WebView2

`window.chrome.webview.postMessage`:

- `pick-folder` / escucha `folder-picked`
- `brain-mode:on|off`
- `quit-for-update`

## Componentes

### Shell

| Componente | Función |
|------------|---------|
| `Sidebar.tsx` | Navegación, bibliotecas, colecciones, recientes, actualizaciones |
| `Toolbar.tsx` | Filtros, búsqueda, modo cerebro, resumen |
| `Welcome.tsx` | Onboarding, atajos a carpetas del sistema |
| `TimelineRail.tsx` | Selección por mes |
| `SelectionBar.tsx` | Acciones sobre selección |
| `RevealFooter.tsx` | Créditos / enlaces |
| `BrainSettingsMenu.tsx` | Ajustes de cerebro |
| `Toasts.tsx` | Notificaciones |

### Contenido

| Componente | Función |
|------------|---------|
| `MediaGrid.tsx` | Virtualización, densidad, layout carpeta |
| `MediaGridSkeleton.tsx` | Placeholder |
| `MediaViewer.tsx` | Imagen/video fullscreen con motion desde tarjeta |
| `AudioMiniPlayer.tsx` | Reproducción audio fuera del visor |

### Diálogos

`FolderPicker`, `CollectionDialog`, `ConfirmDialog`, `Modal`, `Popover`.

## Marca y favicon

Al cargar `brand` y al cambiar `brainMode`, un `useEffect` actualiza `document.title` y el `<link rel="icon">` con `brandLogoUrl()`.

La sidebar muestra el logo PNG del API con fallback si falla la imagen.

## Estilos y modo cerebro

`document.documentElement.classList.toggle("is-brain", brainMode)` — temas en `globals.css` (acentos distintos en cerebro).

## Desarrollo

```bash
cd frontend
npm install
npm run dev          # puerto 3000
npm run dev -- -p 3001
npm run lint         # tsc --noEmit
```

Variables: `.env.local` con `NEXT_PUBLIC_API_URL`.

## Relación con release

`build-release.ps1` ejecuta `npm run build` y copia `out/` al paquete portable. El Host no usa el servidor Next en producción.

## Guía para cambios

| Cambio | Archivos típicos |
|--------|------------------|
| Nuevo filtro catálogo | `api.ts`, `catalogParams`, `Toolbar`, `CatalogStore` en backend |
| Nueva vista | tipo `View` en `api.ts`, `page.tsx`, `Sidebar` |
| Nueva acción masiva | `SelectionBar`, endpoints en backend |
| Animación de visor | `MediaViewer.tsx`, `motion.ts` |

Arquitectura global: [ARQUITECTURA.md](ARQUITECTURA.md). Rutas HTTP: [API.md](API.md).