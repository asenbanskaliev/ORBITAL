# Item 428 — las fases leen `hud.phase.*` y familia `ingles_nucleo`

Estado: **cableado hecho, `--hud-test` en verde y suite en 886**. Los documentos
de abajo los aplica el padre en una sola pasada.

## Lo que quedo en el codigo

`BurnPhaseText`/`TransferPhaseText` (`game/Scripts/Hud.Marks.cs`) piden su clave
a `BurnPhaseKey`/`TransferPhaseKey` (`hud.phase.burn.*`, `hud.phase.transfer.*`)
y arman la frase con `Localized`. En espanol el texto es el mismo de antes; en
ingles ahora sale de la familia que el 427 dejo escrita.

Deuda que aparecio al cablear: la unidad 425 habia agregado una familia paralela
`hud.marks.phase.*` (28 entradas, 14 por idioma) con traducciones propias
("waiting for window", "in transit", "raising periapsis"). Al cablear
`hud.phase.*` esa familia quedaba sin lector, asi que se **borro** de
`src/Ors.Core/Text/Localization.cs` y `SelfTest.Hud.cs:259-260` paso a pedir
`hud.phase.*`. Queda una sola tabla por frase.

## Correccion de numeros (los del 427 estaban medidos antes de que entrara el 425)

El comando documentado
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`
devuelve ahora **41 impresiones** en **22 familias**, no 37 en 20 u 21. La
diferencia son las dos familias de dos lineas que el 427 no tenia: `ingles_marcas`
(425) e `ingles_nucleo` (428). En una corrida normal se imprimen 40 lineas,
porque `acople FALLA` es condicional, mas el cierre `HUDTEST OK`.

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (linea 306)
antes:... `ingles`, `ingles_marcas`, `ingles_telemetria`, `piloto`,...
despues:... `ingles`, `ingles_marcas`, `ingles_nucleo`, `ingles_telemetria`, `piloto`,...
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: parrafo de conteo de «Que emite --hud-test» (lineas 478-487)
antes: Las 37 líneas con prefijo `HUDTEST ` se reparten en veinte familias,... que devuelve 37 líneas;... devuelve veintiuna familias: `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, ingles=1, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: Las 41 impresiones con prefijo `HUDTEST ` se reparten en veintidós familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`, que devuelve 41 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve veintidós familias: `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, ingles=1, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`. En una corrida normal salen 40 líneas, porque `acople FALLA` sólo aparece sin puerto de atraque.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite --hud-test», despues de la fila `ingles` (linea 493)
antes: (falta la fila; tambien faltan las filas de `ingles_telemetria`, `ingles_marcas`, `texto` y `renglones`, deuda anterior a esta unidad)
despues: | `ingles_nucleo` | 2 | `torre_ancho=<n>/<n> destino_ancho=<n>/<n> fases_ancho=<n>/<n> entra=<bool> restan_espanol=<literales> faltan_ingles=<claves> espanol_igual=<bool> ok=<bool>`, con `ninguna` en los dos campos de lista; y `lineas torre="<texto>" destino="<texto>" piloto="<texto>" transferencia="<texto>"`, las cuatro lineas medidas en ingles |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: ESTADO.md
donde: viñeta «HUD» del mapa de suites (linea 53)
antes: - **HUD**: franja, telemetría en los dos idiomas, piezas, topes de ancho y bitácora — `--hud-test` (veinte familias).
despues: - **HUD**: franja, telemetría en los dos idiomas, piezas, motivos y fases del núcleo, topes de ancho y bitácora — `--hud-test` (veintidós familias).
comando: Godot --headless --path game -- --hud-test
`
