# Documentación de Companion Explorer

Companion Explorer es un explorador de fotos, video y audio en Windows. La interfaz es una aplicación web (Next.js); el trabajo de disco, el catálogo y las miniaturas corren en un núcleo local (.NET 9) que solo escucha en `127.0.0.1`.

Esta carpeta describe **qué es el producto**, **cómo está armado** y **cómo desarrollarlo o publicarlo**. El código sigue siendo la fuente de verdad; acá se explica en prosa.

## Por dónde empezar

| Documento | Para quién | Contenido |
|-----------|------------|-----------|
| [QUE-ES.md](QUE-ES.md) | Nuevo en el producto | Visión, familia Companion, qué problema resuelve, qué no es |
| [ARQUITECTURA.md](ARQUITECTURA.md) | Arquitectos y contributors | Capas, flujos de datos, decisiones de diseño |
| [DESARROLLO.md](DESARROLLO.md) | Quien programa en local | Requisitos, dos terminales, variables, problemas típicos |
| [CAMINO.md](CAMINO.md) | Roadmap | Fases, piezas del código, contrato histórico del front |
| [RELEASE.md](RELEASE.md) | Release y usuarios finales | ZIP portable, instalador, GitHub Releases |

## Producto y datos

| Documento | Contenido |
|-----------|-----------|
| [CATALOGO.md](CATALOGO.md) | Bibliotecas, escaneo, SQLite, colecciones, línea de tiempo, reglas de filtrado |
| [CEREBRO.md](CEREBRO.md) | Búsqueda visual, modelos ONNX, ajustes, estado actual vs roadmap |
| [DATOS-Y-CONFIGURACION.md](DATOS-Y-CONFIGURACION.md) | Carpetas en disco, `catalog.db`, caché, variables `COMPANION_*` |
| [ENDURECIMIENTO.md](ENDURECIMIENTO.md) | Qué cerré en el loopback, el actualizador, los medios y las marcas, y cómo se comprueba |
| [MARCAS.md](MARCAS.md) | Sabores (`companion`, `fanger`), logos, iconos, `COMPANION_BRAND` |

## Implementación

| Documento | Contenido |
|-----------|-----------|
| [API.md](API.md) | Referencia HTTP completa (`:5080`) |
| [BACKEND.md](BACKEND.md) | Proyectos .NET: Core, Api, Host, workers |
| [FRONTEND.md](FRONTEND.md) | Next.js, estado en `page.tsx`, `MediaSource`, componentes shell |

## Mapa rápido del repositorio

```
companion_explorer/
├── frontend/          Interfaz (Next.js, export estático en release)
├── src/
│   ├── CompanionExplorer.Core/    Catálogo, disco, miniaturas, cerebro, marca
│   ├── CompanionExplorer.Api/     HTTP + workers en segundo plano
│   └── CompanionExplorer.Host/    Ventana WebView2 (solo Windows)
├── brands/            Manifests y assets por marca
├── models/            Manifest de bundles ONNX
├── scripts/           Build de release y arranque portable
├── tests/             Tests de Core (xUnit)
└── docs/              Esta carpeta
```

## Relación con otros documentos

- El [README](../README.md) de la raíz es la tarjeta de presentación del repo y enlaza acá.
- Los comentarios en `frontend/lib/api.ts` y el bloque inicial de `frontend/app/page.tsx` resumen el contrato y el estado de la UI; conviene mantenerlos alineados con [API.md](API.md) y [FRONTEND.md](FRONTEND.md).