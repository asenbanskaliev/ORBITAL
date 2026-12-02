# 475 — franja y pausa escriben las teclas fijas desde la lista unica

## Fragmentos

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila `faltan` de «Que emite --hud-test»
antes: | `faltan` | 1 | `faltan=<teclas>`, con `ninguna` cuando no falta ninguna tecla y si no las teclas ausentes separadas por barras verticales |
despues: | `faltan` | 1 | `faltan=<teclas> fijas=<teclas> franja="<texto>"`, con `ninguna` en los dos primeros cuando no falta ninguna tecla y no sobra ninguna de las seis fijas, y si no las teclas ausentes separadas por barras verticales; `franja` es la franja de controles en una linea, con ` / ` en cada salto |
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--pause-test` (la agrega el fragmento 435; aplicar 435 y despues este, en la misma pasada)
antes: | `--pause-test` | `PAUSATEST inicio_cerrado/etiquetas/tabla_es/claves_filtradas/esc_abre/esc_cierra/esc_reabre/esc_cierra_dos/panel_unico/otra_tecla/abrir_dos/cerrar_dos/tabla_en`, `PAUSATEST medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `PAUSATEST es=`, `PAUSATEST esperado_es=`, `PAUSATEST en=`, `PAUSATEST filtradas=`, y el cierre `PAUSATEST OK`/`PAUSATEST FALLIDO` |
despues: | `--pause-test` | `PAUSATEST inicio_cerrado/etiquetas/tabla_es/claves_filtradas/esc_abre/esc_cierra/esc_reabre/esc_cierra_dos/panel_unico/otra_tecla/abrir_dos/cerrar_dos/tabla_en/remapeo/tecla_mapa`, `PAUSATEST medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `PAUSATEST es=`, `PAUSATEST esperado_es=`, `PAUSATEST en=`, `PAUSATEST tecla_mapa_es=`, `PAUSATEST filtradas=`, y el cierre `PAUSATEST OK`/`PAUSATEST FALLIDO` |
comando: Godot... --headless --path game -- --pause-test
`

## Lo que cambio y por que

La franja de controles escribia `P`, `M`, `V`, `F6`, `F7` y `F2` como texto
(`Hud.cs`), y la pausa tenia `(F5)` y `(F9)` dentro de `pause.save`/`pause.load`.
La unica lista de teclas era `KeyBindings.Reserved`, pero solo alimentaba el
rechazo del mapa: mover o agregar una tecla fija dejaba la pantalla mintiendo.

- `KeyBindings.Fixed` nombra las seis teclas fijas una sola vez y `Reserved` se
  arma con esas constantes. La franja las escribe desde ahi.
- `F5` y `F9` no son fijas: son las teclas de fabrica de `Save` y `Load`, que el
  jugador reasigna. Por eso la pausa lee la tecla de la **accion** del mapa
  (`KeyMap.Label`), y la tabla guarda la frase con el hueco `{0}`.

Ninguna tecla de fabrica cambia y el texto que ve el jugador es el mismo.
