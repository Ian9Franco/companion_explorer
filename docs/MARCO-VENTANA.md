# Marco de la ventana principal

Todavía no está implementado. La ventana principal sigue con el marco nativo de Windows. Este documento deja el diseño para hacerlo después, sin tocar las ventanas hijas.

## Qué ventana

Solo `MainWindow`. El splash, la ventana de notas y el reproductor de audio no llevan este marco: siguen como están (tarjeta liviana o el splash actual).

## Qué se saca

`WindowStyle="None"` y `WindowChrome` (`CaptionHeight` alrededor de 40, `ResizeBorderThickness` 6, `UseAeroCaptionButtons="False"`, `GlassFrameThickness="0"`). No hace falta una ventana transparente gigante: WebView2 se lleva mal con `AllowsTransparency` y el marco es una franja opaca.

Al crear el HWND, pedir esquinas redondeadas de Windows 11 con `DwmSetWindowAttribute` (`DWMWA_WINDOW_CORNER_PREFERENCE` = 33, valor `DWMWCP_ROUND` = 2).

## Barra

Una fila de unos 40 px arriba del `WebView2`:

- Logo del modo (manual o cerebro) y el título de la ventana. Esa zona es el caption: arrastrar mueve la ventana y el doble clic maximiza, porque cae dentro de `CaptionHeight`.
- Botones minimizar, maximizar/restaurar y cerrar, a la derecha. Cada uno lleva `WindowChrome.IsHitTestVisibleInChrome="True"`. Si no, el caption se come el clic.
- Cerrar llama a `Close()`. Minimizar pone `WindowState.Minimized`. Maximizar alterna con `Normal`.
- Al maximizar, un margen de unos 7 px evita que el borde quede debajo del borde de la pantalla. El glifo del botón pasa a restaurar.

## Colores

El fondo de la ventana y el borde de 1 px cambian con el mensaje que la página ya manda (`brain-mode:on` / `brain-mode:off`).

**Manual.** Fondo `#0E0E0D`, borde `#2A2925`, texto `#F4F1EA`, hover de los botones `#262622`.

**Cerebro.** Fondo `#F7F4EE`, borde `#DDE4ED`, texto `#1A2230`, acento `#5B8CFF`, hover `#E7EDF5`.

El botón cerrar, en los dos modos, se pone rojo al pasar el mouse (`#E85D4C`) con el glifo en blanco.

## Qué no entra

Las ventanas hijas no repiten esta barra ni estos botones de sistema. Se minimizan porque son `Owner` de `MainWindow`, y se reposicionan escuchando `LocationChanged`, `SizeChanged` y `StateChanged`. Eso ya es otro mecanismo y no usa este marco.
