# Referencia HTTP del núcleo

Base URL por defecto: **`http://127.0.0.1:5080`**

En el front, `NEXT_PUBLIC_API_URL` apunta acá. Todas las respuestas de error usan problemas en JSON o códigos HTTP estándar según el endpoint.

## Salud y marca

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/health` | El núcleo responde; incluye marca activa |
| GET | `/brand` | Metadatos: nombres, URLs de los PNG y, si existen, del GIF de una pasada (`logoManualAnimatedUrl` / `logoBrainAnimatedUrl` + duración en ms) |
| GET | `/brand/logo/manual/animated` | GIF del modo manual (`image/gif`). 404 si la marca no lo trae |
| GET | `/brand/logo/brain/animated` | GIF del modo cerebro |
| GET | `/brand/logo` | Logo modo manual (alias) |
| GET | `/brand/logo/manual` | Logo explorador |
| GET | `/brand/logo/brain` | Logo modo cerebro |
| GET | `/brand/icon/manual` | Icono ventana/bandeja manual |
| GET | `/brand/icon/brain` | Icono ventana/bandeja cerebro |

## Sistema de archivos (sin catálogo)

| Método | Ruta | Query / cuerpo | Respuesta |
|--------|------|----------------|-----------|
| GET | `/roots` | — | Carpetas conocidas (usuario, Imágenes, etc.) + `COMPANION_DEFAULT_FOLDER` |
| GET | `/folders` | `path`, `kind`, `search`, `sort`, `desc`, `recursive` | Listado de carpetas/archivos bajo `path` |
| GET, HEAD | `/thumb` | `path`, `size` (px) | Imagen JPEG cacheada; `204` si no hay miniatura |
| GET, HEAD | `/file` | `path` | Bytes del archivo; soporta `Range` → `206` |

## Bibliotecas y catálogo

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/libraries` | Lista bibliotecas y estado de escaneo |
| POST | `/libraries` | Cuerpo `{ "path": "...", "confirm": false }`. La raíz de un disco o un UNC sin `confirm: true` responde 409 y no escanea. `201` nueva, `200` existente, `409` anidada o pendiente de confirmación |
| POST | `/network/approve` | `{ "host": "servidor" }`. Habilita ese equipo UNC en la sesión. No abre la red por sí solo |
| POST | `/libraries/{id}/scan` | Encola rescan — `202` |
| DELETE | `/libraries/{id}` | Quita del catálogo; disco intacto |
| GET | `/catalog/files` | Página de medios (ver abajo) |
| GET | `/catalog/summary` | Conteos + línea de tiempo (ver abajo) |

### `GET /catalog/files`

Parámetros:

| Parámetro | Significado |
|-----------|-------------|
| `library` | Id de biblioteca |
| `collection` | Id de colección |
| `kind` | `image` \| `video` \| `audio` (u omitido) |
| `ext` | Extensiones separadas por coma |
| `search` | Texto en nombre/ruta |
| `from`, `to` | Filtro por fecha modificación (UTC) |
| `sort` | Campo de orden (ej. fecha, nombre, tamaño) |
| `desc` | `true` / `false` |
| `offset`, `limit` | Paginación |

### `GET /catalog/summary`

Mismos filtros de contexto que el listado **excepto**:

- Los conteos por tipo **ignoran** `kind` y `ext`.
- La línea de tiempo **ignora** `from` y `to`.

## Colecciones

| Método | Ruta | Cuerpo |
|--------|------|--------|
| GET | `/collections` | Lista con conteos |
| POST | `/collections` | `{ "name": "..." }` |
| PATCH | `/collections/{id}` | `{ "name": "..." }` |
| DELETE | `/collections/{id}` | Borra colección |
| POST | `/collections/{id}/items` | `{ "paths": ["C:\\..."] }` — agrega |
| POST | `/collections/{id}/items/remove` | `{ "paths": [...] }` — quita |

## Cerebro

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/brain/status` | Fase, readiness, vectores indexados, mensajes |
| GET | `/brain/settings` | Vista segura de configuración |
| PUT | `/brain/settings` | Parche (`BrainSettingsPatch`): embedder, bundle, clave API (write-only) |
| GET | `/brain/search` | `q`, `limit` — búsqueda semántica |

Detalle de campos: tipos en `frontend/lib/api.ts` (`BrainStatus`, `BrainSettingsView`, etc.).

## Actualizaciones de la app

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/app/version` | Versión embebida |
| GET | `/app/update` | Compara con GitHub Releases |
| POST | `/app/update/download` | Descarga `CompanionExplorer-Setup.exe`, verifica SHA-256 publicado **o** firma Authenticode del publicador esperado, y lo lanza. Responde `{ "started": true }` sin la ruta local |

Usado por el panel “Actualizar” en la sidebar en builds de release.

## CORS

Orígenes permitidos incluyen:

- `http://localhost:3000`, `http://localhost:3001`
- `http://127.0.0.1:3000`, `http://127.0.0.1:3001`
- `https://companion.local` (WebView release)

## Contrato en TypeScript

El objeto `api` en `frontend/lib/api.ts` envuelve todas las rutas anteriores y comparte tipos con la UI. Mantener este archivo alineado con cambios en `Program.cs`, `CatalogEndpoints.cs`, `BrainEndpoints.cs` y `AppEndpoints.cs`.

## Token

Todas las rutas, `/health` incluido, exigen `Authorization: Bearer`. La cookie `ce_media` (`SameSite=Strict`) vale para `GET` y `HEAD`, no para `POST`. El token lo genera el Host; en desarrollo está en `%LocalAppData%\CompanionExplorer\api.token`. No es un ajuste del usuario.

## Ejemplos rápidos

```powershell
$tok = Get-Content "$env:LOCALAPPDATA\CompanionExplorer\api.token"
$h = @{ Authorization = "Bearer $tok" }

# Marca
Invoke-RestMethod http://127.0.0.1:5080/brand -Headers $h

# Logo manual (guardar a archivo)
Invoke-WebRequest "http://127.0.0.1:5080/brand/logo/manual" -Headers $h -OutFile logo.png

# Bibliotecas
Invoke-RestMethod http://127.0.0.1:5080/libraries -Headers $h
```