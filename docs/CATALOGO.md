# Catálogo, bibliotecas y colecciones

El catálogo es una base **SQLite** (`catalog.db`) que describe archivos multimedia conocidos por Companion. **No** es una copia de los archivos: solo metadatos y relaciones.

## Bibliotecas

Una **biblioteca** es una carpeta raíz registrada por el usuario (`POST /libraries` con una ruta).

- El escaneo recorre esa carpeta y subcarpetas (según configuración del scanner) y upserta filas en `files`.
- Múltiples bibliotecas pueden coexistir; las rutas anidadas entre bibliotecas se rechazan con `409`.
- `DELETE /libraries/{id}` **solo** quita registros del catálogo; no borra archivos en disco.
- `POST /libraries/{id}/scan` encola un **rescan**; el worker procesa de a una biblioteca.

### Ciclo de vida del escaneo

1. `CatalogScanWorker` toma la biblioteca de la cola.
2. `CatalogScanner` asigna un `scan_id` y marca archivos vistos.
3. Al finalizar **con éxito**, elimina filas no vistas en ese escaneo (archivos que ya no existen).
4. Si se **cancela**, no se elimina nada (evita borrar medio catálogo por un error).

`GET /libraries` devuelve el estado de escaneo por biblioteca (útil para el polling del front, ~900 ms).

### Arranque

Con `COMPANION_SCAN_ON_START=true` (por defecto), al iniciar el API se pueden reencolar rescans. Usá `COMPANION_SCAN_ON_START=false` en dev si querés evitar trabajo al abrir.

## Tabla mental del esquema

Implementación: `src/CompanionExplorer.Core/Catalog/`.

| Entidad | Rol |
|---------|-----|
| `libraries` | Raíz catalogada, ruta absoluta, metadatos |
| `files` | Un archivo multimedia: path, kind, size, fechas, biblioteca, etc. |
| `collections` | Agrupación nombrada creada por el usuario |
| `collection_items` | Pertenece a una colección; apunta a un path o fila catalogada |

Las migraciones usan `PRAGMA user_version` en apertura de la base.

## Vistas en la interfaz

| Vista | Qué muestra |
|-------|----------------|
| **Todo** | Archivos catalogados **excepto** los que solo existen en una colección sin estar en una biblioteca “general” (regla producto: “Todo” no mezcla ítems exclusivos de colección) |
| **Biblioteca** | Filas de una biblioteca concreta |
| **Colección** | Ítems de la colección |
| **Carpeta** | Modo directo vía `FolderExplorer`, sin usar `catalog/files` |

## Filtros y resumen

### Listado paginado

`GET /catalog/files` acepta:

- `library`, `collection`, `kind`, `ext`, `search`
- rango de fechas `from` / `to` (timestamp UTC)
- `sort`, `desc`, `offset`, `limit`

El front arma estos parámetros con `catalogParams()` en `frontend/lib/api.ts`.

### Resumen y línea de tiempo

`GET /catalog/summary` devuelve conteos por tipo/extensión y **buckets mensuales** para la línea de tiempo.

Reglas importantes (comportamiento visible):

- Los **conteos por tipo** ignoran el filtro `kind`/`ext` del usuario, para que al filtrar “solo JPG” sigan visibles los contadores de PNG, MP4, etc.
- La **línea de tiempo ignora** `from`/`to`. Si no, al elegir un mes desaparecerían los demás meses del carril.

## Colecciones

Operaciones CRUD vía API (`/collections`, ver [API.md](API.md)).

- Crear, renombrar, borrar colección.
- Agregar rutas (`/items`): si un archivo no estaba catalogado, se **ficha en el momento**.
- Quitar rutas (`/items/remove`) sin borrar el archivo del disco.

En la UI: diálogos en `CollectionDialog`, selección múltiple y barra de selección.

## Modo carpeta (sin catalogar)

`GET /folders` lista una ruta concreta:

- Parámetros: `path`, `kind`, `search`, `sort`, `desc`, `recursive`
- Límite de enumeración (protección ante carpetas enormes): ver `FolderExplorer` en Core.

El filtro por extensión y fechas en vista carpeta se aplica **en el cliente** (`sources.ts`), porque ese endpoint no replica todos los filtros del catálogo.

## Miniaturas y apertura

- Grilla: `GET /thumb?path=&size=` — caché en `{dataDir}/cache/thumbs/`.
- Visor / reproductor: `GET /file?path=` — archivo real, con `206 Partial Content` cuando corresponde.

## Red UNC

Rutas de red y bibliotecas en shares pasan por utilidades UNC (`UncPaths`, `WindowsNetworkCatalog`). La exploración de red puede tener restricciones de permisos Windows; el front usa las mismas rutas absolutas que el API.

## Dónde profundizar en código

| Clase | Responsabilidad |
|-------|-----------------|
| `CatalogStore` | Consultas, colecciones, migraciones |
| `CatalogScanner` | Recorrido y coherencia post-escaneo |
| `CatalogScanWorker` | Cola y una biblioteca a la vez |
| `FolderExplorer` | Listado directo sin SQLite |
| `ThumbnailService` | Caché y generación de miniaturas |

Tests: `tests/CompanionExplorer.Core.Tests/CatalogTests.cs`.