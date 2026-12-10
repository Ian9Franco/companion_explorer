# Desarrollo en local

## Requisitos

| Herramienta | Versión |
|-------------|---------|
| [.NET SDK](https://dotnet.microsoft.com/download) | 9 |
| [Node.js](https://nodejs.org/) | 22 (recomendado) |
| SO | Windows para compilar **Host** y miniaturas Shell; Core y Api corren también en otros OS con limitaciones de thumbnails |

Opcional: WebView2 Runtime si probás el Host empaquetado.

## Arranque rápido (dos terminales)

Desde la raíz del repositorio:

**Terminal 1 — núcleo HTTP**

```bash
dotnet run --project src/CompanionExplorer.Api
```

Escucha en `http://127.0.0.1:5080`. La primera compilación puede tardar si el disco o la RAM están justos.

**Terminal 2 — interfaz**

```bash
cd frontend
cp .env.example .env.local   # Windows: copy .env.example .env.local
npm install
npm run dev
```

Por defecto Next usa el puerto **3000**. Si ya tenés otro proyecto ahí:

```bash
npm run dev -- -p 3001
```

Abrí la URL que imprima Next (por ejemplo `http://localhost:3001`).

El front llama al API con `NEXT_PUBLIC_API_URL` (por defecto `http://127.0.0.1:5080` en `.env.example`).

## Comprobar que el núcleo responde

En Development el API escribe el token en `%LocalAppData%\CompanionExplorer\api.token` la primera vez que arranca. Sin ese token, `/health` responde 401. No lo pongas en el front ni en `NEXT_PUBLIC_*`.

```powershell
$tok = Get-Content "$env:LOCALAPPDATA\CompanionExplorer\api.token"
Invoke-RestMethod http://127.0.0.1:5080/health -Headers @{ Authorization = "Bearer $tok" }
Invoke-RestMethod http://127.0.0.1:5080/brand -Headers @{ Authorization = "Bearer $tok" }
```

`npm run dev` levanta un proxy en `127.0.0.1:5081` que lee ese archivo y agrega el encabezado. El navegador habla con el proxy; el token no queda en el bundle.

## Tests

```bash
dotnet test
```

```bash
cd frontend && npm run lint
```

CI en `.github/workflows/ci.yml` ejecuta ambos.

## Marca en desarrollo

```powershell
$env:COMPANION_BRAND = "fanger"
dotnet run --project src/CompanionExplorer.Api
```

También podés definirlo en `src/CompanionExplorer.Api/Properties/launchSettings.json` (`COMPANION_BRAND`).

## Datos locales

Sin `COMPANION_DATA_DIR`, el catálogo y las miniaturas van a:

`%LocalAppData%\CompanionExplorer\`

Ahí aparecen `catalog.db`, `cache/thumbs/`, `brain.settings.json`, etc. No se mezclan con tus carpetas de fotos.

Para empezar de cero en dev, cerrá el API y borrá esa carpeta (o apuntá otra ruta con `COMPANION_DATA_DIR`).

## Ventana nativa (Host)

Solo en Windows, con el front ya exportado o en dev:

```bash
dotnet run --project src/CompanionExplorer.Host
```

En desarrollo el Host asume que el API **ya corre** en 5080 si no encuentra `api/CompanionExplorer.Api.exe` al lado del ejecutable.

## Estructura mental del repo

Consultá [README de documentación](README.md) para el mapa de carpetas y enlaces a arquitectura, API y frontend.

## Problemas frecuentes

### “Espacio en disco insuficiente” al compilar

MSBuild y npm usan `%TEMP%`. Liberá espacio en el volumen de Windows y vaciá temporales antes de `dotnet run`.

### El front muestra “No llega el núcleo”

El API no está en marcha o el puerto 5080 está bloqueado. Revisá firewall y que no haya otro proceso escuchando.

### Puerto 3000 ocupado

Usá `-p 3001` u otro puerto libre; el CORS del API ya incluye `3001`.

### Advertencia de lockfiles múltiples (Next)

Hay `package-lock.json` en la raíz y en `frontend/`. Next puede inferir mal el workspace root. Para silenciarlo, configurá `outputFileTracingRoot` en `frontend/next.config.ts` si molesta en build.

### Modelos ONNX ausentes en dev

Es normal ver un log de “Faltan archivos ONNX” al arrancar el API. La exploración sin cerebro no los necesita. Ver [CEREBRO.md](CEREBRO.md).

## Publicar un ZIP de prueba

Ver [RELEASE.md](RELEASE.md) y `scripts/build-release.ps1`.