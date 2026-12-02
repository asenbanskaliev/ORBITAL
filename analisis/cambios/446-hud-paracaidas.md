# Unidad 446 — terminal del HUD con la dificultad y fila de ajustes

Fragmentos para aplicar en una sola pasada al cerrar la tanda. No cambia la
cifra de casos del núcleo: `dotnet test` sigue en 916 en 114 suites medido en
este worktree, porque la prueba nueva es de escena.

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--hud-test`, lista de familias
antes: `ingles_telemetria`, `piloto`, `telemetria`, `ruedas`
despues: `ingles_telemetria`, `piloto`, `telemetria`, `dificultad_paracaidas`, `ruedas`
comando: pwsh -File tools/verify.ps1 -ListarEscenas
`

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», parrafo de conteo previo a la tabla de familias
antes:
Las 37 líneas con prefijo `HUDTEST ` se reparten en veinte familias, más la línea final
`HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
que devuelve 37 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
agrupando la captura por primer token, devuelve veintiuna familias:
`acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, ingles=1, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues:
Las 42 líneas con prefijo `HUDTEST ` se reparten en veintitrés familias, más la línea final
`HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
que devuelve 42 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
agrupando la captura por primer token, devuelve veinticuatro familias (las veintitrés de abajo más `OK`/`FALLIDO`):
`acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST' | Measure-Object
`

Nota sobre el bloque anterior: la lista del documento tampoco tenía
`ingles_marcas=2` ni `ingles_nucleo=2`, que ya se imprimen hoy (41 líneas antes
de esta unidad). El reemplazo de arriba ya los incluye, así que conviene aplicarlo
tal cual y descartar cualquier otro fragmento de la tanda que ajuste esa misma
cifra.

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», tabla de familias, después de la fila `paracaidas`
antes: falta la fila
despues: | `dificultad_paracaidas` | 1 | `escena=x<n> hud=<n>/<n> vuelo=<n>/<n> linea="<texto>" ok=<bool>` |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: «Qué vigila `--hud-test`», después de la viñeta «Línea de descenso»
antes: falta la viñeta
despues: - Línea de descenso contra la dificultad: el multiplicador de paracaídas que el vuelo aplica también tiene que llegar al HUD. Con la dificultad de la escena fijada en Difícil (preset x0,85, que el Normal x1 esconde) se mide el mismo descenso con el multiplicador derivado de los ajustes y con 1, y la terminal que imprime el HUD tiene que ser la que el vuelo usa en cada caso: se lee la celda `terminal` del texto medido y se contrasta contra `DragModel.TerminalVelocity` con el factor del cuerpo por el del ajuste, no contra una copia del formateo. Las dos cifras tienen que diferir, que es lo que delata un HUD que sólo mirara el cuerpo. El caso con multiplicador 1 reproduce la cifra de antes (`terminal 38 m/s`), así que el cambio no altera lo que se ve en Normal.
comando: Godot --headless --path game -- --hud-test
`

## Mediciones de esta unidad

- Fila de ajustes: `MENUTEST ajustes` mide `alto=671/720 margen=24` con la fila
  nueva, contra `alto=633/720 margen=43` sin ella. El mínimo que exige la prueba
  es 8, así que **la fila entra y no hace falta scroll**; el margen baja de 43 a
  24 px. El comentario de `SettingsPanel.cs` quedó con esas dos cifras.
- HUD: `HUDTEST dificultad_paracaidas escena=x0,85 hud=41/38 vuelo=40,6/37,6`
  con la dificultad en Difícil y el ajuste del jugador en 1.

## Lo que no se pudo hacer en esta superficie

- **Etiqueta propia**: la fila usa la clave existente `keys.action.parachute`
  (`Paracaidas`/`Parachute`) porque una clave `settings.parachute` requiere
  `src/Ors.Core/Text/Localization.cs`, que esta unidad no toca. Texto propuesto
  para cuando se toque esa tabla: `["settings.parachute"] = "Dificultad de paracaidas"`
  y su par en inglés `"Parachute difficulty"`, ambos sin acentos.
- **Control**: la fila usa un `SpinBox` (25–300 %, paso 5) y no un `HSlider` para
  no romper la cuenta de deslizadores de `SelfTest.Screens.cs`, que esta unidad
  no puede reescribir (lo está escribiendo la unidad 440). Las dos líneas que
  habría que cambiar para pasar a deslizador son:
  `SelfTest.Screens.cs:94` → `HSlider[] sliders =... sliders.Length != 4` con la
  comprobación del cuarto, y `SelfTest.Screens.cs:609` → `sliders.Length == 4`.
  Con `SpinBox` ninguna de las dos cambia y la fila guarda por el mismo camino
  (`Apply` + `Persist`).
