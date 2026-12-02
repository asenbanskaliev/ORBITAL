# Unidad 422 — la franja de controles del HUD en la tabla

Fragmentos para aplicar en una sola pasada al cerrar la tanda. La suite no cambia de
cuenta (879): la unidad no agrega pruebas de núcleo, agrega una línea y una familia a
`--hud-test`.

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (línea 306)
antes: | `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `redaccion`, `texto`, `renglones`, `bitacora`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
despues: | `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `ingles`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `redaccion`, `texto`, `renglones`, `bitacora`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: viñeta «Franja de controles» de la sección «Qué vigila `--hud-test`»
antes: - Franja de controles: mide ancho y alto reales de la etiqueta con la fuente del tema contra el viewport en sus dos estados de alto (sin EVA y con la línea de EVA), y exige que ambos entren, que el bloque de EVA aparezca solo con el tripulante afuera y que no falte ninguna tecla.
despues: - Franja de controles: mide ancho y alto reales de la etiqueta con la fuente del tema contra el viewport en sus dos estados de alto (sin EVA y con la línea de EVA), y exige que ambos entren, que el bloque de EVA aparezca solo con el tripulante afuera y que no falte ninguna tecla. La vuelve a medir con el idioma en inglés: ninguna de las doce palabras que delatan castellano (`acelerador`, `giro`, `ruedas`, `etapa`, `lanzar`, `abortar`, `tiempo`, `destino`, `traslacion`, `paracaidas`, `trasvasar`, `editor`) puede quedar en la franja, cada frase `hud.controls.*` de la tabla tiene que estar con el texto que la tabla da en inglés, y la medición en inglés también tiene que entrar en el viewport. Al volver al español, el texto y el alto medidos tienen que ser iguales a los de la medición anterior: cablear la tabla no cambió lo que el jugador ya leía.
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: párrafo de conteo de «Qué emite `--hud-test`» (líneas 478-484)
antes: texto que produce el HUD, entre comillas en la salida. Las 34 líneas con prefijo
  `HUDTEST ` se reparten en dieciocho familias, más la línea final
  `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
  `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
  que devuelve 34 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
  agrupando la captura por primer token, devuelve dieciocho familias:
  `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: texto que produce el HUD, entre comillas en la salida. Las 35 líneas con prefijo
  `HUDTEST ` se reparten en diecinueve familias, más la línea final
  `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
  `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
  que devuelve 35 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
  agrupando la captura por primer token, devuelve diecinueve familias:
  `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, ingles=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite `--hud-test`», después de la fila `faltan` (línea 492)
antes: | `faltan` | 1 | `faltan=<teclas>`, con `ninguna` cuando no falta ninguna tecla y si no las teclas ausentes separadas por barras verticales |
despues: | `faltan` | 1 | `faltan=<teclas>`, con `ninguna` cuando no falta ninguna tecla y si no las teclas ausentes separadas por barras verticales |
  | `ingles` | 1 | `ancho=<n>/<n> alto=<n>/<n> lineas=<n> entra=<bool> restan_espanol=<literales> faltan_ingles=<claves> restaurado_espanol=<bool> ok=<bool>`, con `ninguna` en los dos primeros cuando no queda castellano y no falta ninguna frase, y si no las palabras o las claves ausentes separadas por barras verticales |
comando: Godot --headless --path game -- --hud-test
`
