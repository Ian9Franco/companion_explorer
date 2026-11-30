# Companion Explorer

Explorador de archivos locales de la familia **Companion**. La interfaz es **Next.js**; el núcleo es **C# / .NET 9**.

Sin IA tiene que ser mejor que el Explorador de Windows para mirar y abrir fotos, video y audio. Hoy cataloga en **SQLite**: filtros, colecciones y línea de tiempo; la búsqueda visual se apoya en el mismo catálogo (capa en evolución).

**Fanger** es un sabor: mismo ejecutable, otro logo y textos en `brands/fanger`. El código no se bifurca.

## Documentación

La documentación detallada está en **[docs/](docs/README.md)**:

| Tema | Enlace |
|------|--------|
| Qué es el producto | [docs/QUE-ES.md](docs/QUE-ES.md) |
| Arquitectura | [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md) |
| Desarrollo en local | [docs/DESARROLLO.md](docs/DESARROLLO.md) |
| Catálogo y colecciones | [docs/CATALOGO.md](docs/CATALOGO.md) |
| Modo cerebro / IA | [docs/CEREBRO.md](docs/CEREBRO.md) |
| API HTTP | [docs/API.md](docs/API.md) |
| Backend .NET | [docs/BACKEND.md](docs/BACKEND.md) |
| Frontend | [docs/FRONTEND.md](docs/FRONTEND.md) |
| Marcas | [docs/MARCAS.md](docs/MARCAS.md) |
| Datos y variables | [docs/DATOS-Y-CONFIGURACION.md](docs/DATOS-Y-CONFIGURACION.md) |
| Roadmap | [docs/CAMINO.md](docs/CAMINO.md) |
| Release Windows | [docs/RELEASE.md](docs/RELEASE.md) |

## Desarrollo rápido

Requisitos: **.NET 9** y **Node 22**.

```bash
dotnet test
dotnet run --project src/CompanionExplorer.Api
```

```bash
cd frontend
copy .env.example .env.local
npm install
npm run dev
```

- API: `http://127.0.0.1:5080`
- Front: `http://localhost:3000` (si el puerto está ocupado: `npm run dev -- -p 3001`)

`COMPANION_BRAND=fanger` cambia la marca del núcleo. Por defecto: `companion`.

Datos de la app (`catalog.db`, miniaturas): `COMPANION_DATA_DIR` o `%LocalAppData%/CompanionExplorer`. **No** se modifican las carpetas de medios del usuario.

La ventana **WebView2** (`src/CompanionExplorer.Host`) solo aplica en **Windows**.

Para empaquetar o publicar con tag `v*`: [docs/RELEASE.md](docs/RELEASE.md).