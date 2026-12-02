# Item 424 — telemetria del HUD en ingles

La telemetria de vuelo paso a la tabla (`hud.telemetry.*`) y `--hud-test` gano
la familia `ingles_telemetria`. Estos son los fragmentos para el padre.

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (linea 306)
antes: | `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `ingles`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `redaccion`, `texto`, `renglones`, `bitacora`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
despues: | `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `ingles`, `ingles_telemetria`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `redaccion`, `texto`, `renglones`, `bitacora`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: viñeta de la franja de controles en «Qué vigila `--hud-test`» (linea 455), se agrega la viñeta de la telemetria justo despues
antes: (falta la viñeta)
despues: - Telemetría en inglés: sobre tres vuelos medidos —el plan de órbita con nodo y destino, la cápsula apoyada en la Luna con el tripulante afuera y el aviso térmico, y el vuelo que llenó el historial de la misión— se vuelve a medir la misma etiqueta con el idioma en inglés. Ninguna de las palabras castellanas del bloque (`Modo`, `Combustible`, `Velocidad`, `Temperatura`, `Altura`, `apoyada`, `vuelo`, `orbita`, `Nodo`, `Destino`, `Mision`, `propelente`, `rumbo`, `quema`, `viaje`, `sin plan`, `masa`, `empuje`, `energia`, `generacion`, `calor max`, `altura max`, `velocidad max`, `tolerancia`) puede quedar en el texto medido, y tiene que estar el arranque en inglés de cada clave `hud.telemetry.*`, leído de la tabla con el idioma ya en inglés y no una lista escrita a mano. `EVA` y `RCS` no figuran: son siglas que se escriben igual en los dos idiomas y sus claves conservan el mismo texto, y por eso en su lugar se vigilan `propelente` y `rumbo`. Además se comparan los números de las dos lenguas: el inglés tiene que publicar los mismos dígitos, en el mismo orden y con las mismas unidades (`54,00 t`, `x1`, `°`), y al volver al español el texto tiene que ser igual al de la primera medición. Las tres mediciones en inglés tienen que entrar en el viewport.
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: parrafo de conteo de «Qué emite `--hud-test`» (lineas 478-484)
antes: Las 34 líneas con prefijo
`HUDTEST ` se reparten en dieciocho familias, más la línea final
`HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
que devuelve 34 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
agrupando la captura por primer token, devuelve dieciocho familias:
`acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: Las 37 líneas con prefijo
`HUDTEST ` se reparten en veinte familias, más la línea final
`HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
que devuelve 37 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
agrupando la captura por primer token, devuelve veinte familias:
`acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, ingles=1, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite `--hud-test`», despues de la fila `ingles` (linea 493)
antes: (falta la fila)
despues: | `ingles_telemetria` | 2 | `plano_ancho=<n>/<n> apoyada_ancho=<n>/<n> mision_ancho=<n>/<n> entra=<bool> restan_espanol=<literales> faltan_ingles=<palabras> cifras_iguales=<bool> restaurado_espanol=<bool> ok=<bool>`, con `ninguna` en los dos campos de lista cuando no queda castellano y no falta ninguna palabra; y `lineas plano="<texto>" apoyada="<texto>" mision="<texto>"`, los tres renglones medidos en ingles con los saltos de linea escritos como ` / ` |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: ESTADO.md
donde: viñeta «HUD» del mapa de suites (linea 53)
antes: - **HUD**: franja, telemetría, piezas, topes de ancho y bitácora — `--hud-test` (dieciocho familias).
despues: - **HUD**: franja, telemetría en los dos idiomas, piezas, topes de ancho y bitácora — `--hud-test` (veinte familias).
comando: Godot --headless --path game -- --hud-test
`
