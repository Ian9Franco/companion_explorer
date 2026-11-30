# Qué es Companion Explorer

Companion Explorer es un **explorador de medios locales** para Windows: fotos, video y audio. Está pensado para ser más útil que el Explorador de archivos cuando el objetivo es **mirar, filtrar, agrupar y abrir** archivos multimedia, sin tocar ni mover lo que el usuario tiene en disco.

Pertenece a la **familia Companion** (mismo nombre y marca). En este repositorio solo vive el explorador; otros productos (extensión de navegador, informes, etc.) son proyectos aparte.

## Qué hace bien hoy

1. **Explorar una carpeta al vuelo** — listado en tiempo real, miniaturas del sistema, visor a tamaño real con rangos HTTP para video y audio.
2. **Catalogar bibliotecas** — el usuario elige carpetas raíz; un escaneo en segundo plano llena una base SQLite con ruta, tipo, tamaño y fecha. Sobre eso hay filtros por tipo y extensión, colecciones manuales, línea de tiempo por mes y ordenación.
3. **Ventana nativa opcional** — `CompanionExplorer.Host` embebe la misma interfaz en WebView2, levanta el núcleo sin consola y habla con la página para elegir carpetas y cambiar iconos de la app.
4. **Capa de cerebro (en construcción)** — configuración, modelos ONNX y endpoints de búsqueda preparados; el índice vectorial completo es trabajo en curso (ver [CEREBRO.md](CEREBRO.md)).

## Qué no es

- No es un gestor que renombre, mueva o sincronice archivos en la nube.
- No modifica las carpetas del usuario: solo **lee** y escribe datos propios en `%LocalAppData%\CompanionExplorer` (o en `COMPANION_DATA_DIR`).
- No es un reemplazo de Lightroom ni un DAM empresarial; el foco es exploración rápida en la PC.
- No continúa el proyecto histórico **Smart Scan** (Python/pywebview); se reescribió la arquitectura para separar UI y núcleo (ver [CAMINO.md](CAMINO.md)).

## Sabores de marca

El binario es uno. **Companion** y **Fanger** cambian textos, logos e iconos mediante carpetas en `brands/` y la variable `COMPANION_BRAND`. No hay ramas `if (fanger)` en la lógica de negocio. Detalle en [MARCAS.md](MARCAS.md).

## Público objetivo

Usuarios en Windows con colecciones grandes de fotos y video en disco local o red, que quieren una grilla rápida, miniaturas coherentes con el sistema y un visor integrado, sin instalar un ecosistema pesado.

## Cómo encaja en la arquitectura

La interfaz **no** recorre el disco ni genera miniaturas. Todo eso pasa en el API local. Ese contrato permite:

- desarrollar la UI en el navegador (`npm run dev`);
- empaquetar la UI como estáticos en `out/` para release;
- probar el núcleo con `curl` o tests sin abrir la ventana.

Diagrama y flujos en [ARQUITECTURA.md](ARQUITECTURA.md).

## Licencia y autoría

MIT. Autor: Ian Franco Collada Pontorno. Enlace al repositorio desde el pie de la interfaz de bienvenida.