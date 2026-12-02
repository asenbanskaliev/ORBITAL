# Item 425 — marcas del HUD en ingles

Las marcas de `Hud.Marks.cs` pasaron a la tabla (`hud.marks.*`) y `--hud-test`
gano la familia `ingles_marcas`. Las cuentas de familias son ahora **39 lineas**
y **veintiuna familias**. Estos son los fragmentos para el padre.

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (linea 306), lista de familias
antes: `ingles`, `ingles_telemetria`, `piloto`, `telemetria`,
despues: `ingles`, `ingles_marcas`, `ingles_telemetria`, `piloto`, `telemetria`,
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: seccion «Que vigila `--hud-test`», despues de la viñeta «Daño visible»
antes: (falta la viñeta)
despues: - Marcas en ingles: sobre los mismos vuelos medidos arriba —la capsula apoyada en la Luna con las tres marcas condicionales de la linea de modo, el descenso con aire y el par de naves en rango de la linea de acople— se vuelve a medir la misma etiqueta con el idioma en ingles y otra vez en espanol. La marca del piloto de ascenso, la de anclaje, la de dano, la linea de descenso con sus tres estados, la linea de acople, el aviso del acople consumado y las fases de los dos pilotos automaticos salen de la tabla (`hud.marks.*`): ninguna de las palabras castellanas del bloque (`piloto`, `automatico`, `anclada`, `dano`, `Descenso`, `Acople`, `en espera`, `esperando`) puede quedar en el texto medido, y tiene que estar cada frase de la tabla leida con el idioma ya en ingles y no una lista escrita a mano. Las tres frases con cifras se arman con el formato de la tabla y con los valores de la corrida (el porcentaje de la pieza danada, el nombre de la nave invitada y la masa resultante), asi que el orden de las palabras y las unidades quedan vigilados por la misma guarda. `Capsula pequena` NO se traduce y la prueba lo exige: el `DisplayName` de una pieza es un dato del catalogo, no texto de interfaz, y tiene que aparecer igual en las dos lenguas. Ademas se comparan los numeros de las dos lenguas —el ingles tiene que publicar los mismos digitos, en el mismo orden y con las mismas unidades—, las fases de los dos enums no pueden repetir la palabra castellana en ingles, y al volver al espanol el texto, la linea de acople y el aviso tienen que ser iguales a los de la primera medicion. Las cuatro mediciones en ingles tienen que entrar en el viewport.
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: parrafo de conteo de «Que emite `--hud-test`» (lineas 478-484)
antes: Las 37 lineas con prefijo
despues: Las 39 lineas con prefijo
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

`text
archivo: PRUEBAS.md
donde: parrafo de conteo de «Que emite `--hud-test`» (lineas 478-484)
antes: que devuelve 37 lineas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
despues: que devuelve 39 lineas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: parrafo de conteo de «Que emite `--hud-test`» (lineas 478-484)
antes: agrupando la captura por primer token, devuelve veinte familias:
despues: agrupando la captura por primer token, devuelve veintiuna familias:
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: parrafo de conteo de «Que emite `--hud-test`» (linea 484), lista de familias agrupadas
antes: `ingles=1, ingles_telemetria=2,
despues: `ingles=1, ingles_marcas=2, ingles_telemetria=2,
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: tabla «Que emite `--hud-test`», despues de la fila `ingles` (linea 493)
antes: (falta la fila)
despues: | `ingles_marcas` | 2 | `ancho=<n>/<n> descenso_ancho=<n>/<n> acople_ancho=<n>/<n> entra=<bool> restan_espanol=<palabras> faltan_ingles=<frases> estado_descenso=<bool> pieza_dato=<bool> fases_ingles=<bool> cifras_iguales=<bool> restaurado_espanol=<bool> ok=<bool>`, con `ninguna` en los dos campos de lista cuando no queda castellano y no falta ninguna frase; y `lineas modo="<texto>" descenso="<texto>" acople="<texto>" aviso="<texto>" fases="<texto>"`, los cinco textos medidos en ingles con los saltos de linea escritos como ` / ` |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: ESTADO.md
donde: viñeta «HUD» del mapa de suites (linea 53)
antes: - **HUD**: franja, telemetría en los dos idiomas, piezas, topes de ancho y bitácora - `--hud-test` (veinte familias).
despues: - **HUD**: franja, telemetría y marcas en los dos idiomas, piezas, topes de ancho y bitácora - `--hud-test` (veintiuna familias).
comando: Godot --headless --path game -- --hud-test
`

## Lo que sigue en el nucleo

La familia `ingles_marcas` mide lo que arma el HUD. Sigue en espanol, y no se
toco, lo que el HUD solo republica:

- el motivo de rechazo de `AbortRules.CanAbort` (`src/Ors.Core/Parts/AbortRules.cs:225`
  y `:231`), que sale en la tercera celda de la linea `Torre:`;
- el motivo de `TransferPlanner.NoPlanReason`, que sale dentro de
  `hud.telemetry.target.noPlanReason`;
- el `DisplayName` de cada pieza (`Capsula pequena`), que es dato del catalogo.

Los tres son el item 427.
