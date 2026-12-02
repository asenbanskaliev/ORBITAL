archivo: PRUEBAS.md
donde: fila de `--color-test` en la tabla de banderas de escena
antes: | `--color-test` | `COLORTEST piezas=<n>/<n> primera=#RRGGBB segunda=#RRGGBB tercera=#RRGGBB catalogo=#RRGGBB distintos=<bool> colores_propios=<bool> usa_catalogo=<bool> ok=<bool>`, y el cierre `COLORTEST OK`/`COLORTEST FALLIDO` |
despues: | `--color-test` | `COLORTEST piezas=<n>/<n> primera=#RRGGBB segunda=#RRGGBB tercera=#RRGGBB catalogo=#RRGGBB distintos=<bool> colores_propios=<bool> usa_catalogo=<bool> ok=<bool>`, `DRAWTEST suelo_piezas=<n> suelo_puntos=<n> orbita_piezas=<n> orbita_puntos=<n> orbita_centrado=<bool> zoom_piezas=<n> zoom_puntos=<n> lado_minimo=<n> suelo_cuadrilateros=<ok\|lado=n\|triangula=0 lado=n> orbita_cuadrilateros=<...> zoom_cuadrilateros=<...> ok=<bool>` (tres vistas de la misma nave: a 20 m del suelo se pinta como piezas y como ningún cuadrilátero baja de `lado_minimo`; en órbita de 100 km y con zoom 0,02 se pinta como punto, centrado, para no desaparecer, y tampoco se le entrega al motor ningún cuadrilátero sub-píxel; hallazgo H1 del ítem 598), y el cierre `COLORTEST OK`/`COLORTEST FALLIDO` |
comando: pwsh tools/verify.ps1 (fila `--color-test`); el literal completo sale de `Godot --headless --path game res://Scenes/Main.tscn -- --color-test`

archivo: PRUEBAS.md
donde: misma fila, nota al pie de la tabla
antes: falta la nota
despues: `--color-test` es la única escena que mira el cuadrilátero que se le entrega al triangulador del motor: por debajo de un píxel de lado el motor devuelve cero triángulos, registra `ERROR: Invalid polygon data, triangulation failed.` y la nave no se dibuja. La regla y su umbral viven en `WorldRenderer.MinPartSidePixels`; la escena imprime el lado medido cuando falla.
comando: Godot --headless --path game res://Scenes/Main.tscn -- --color-test
