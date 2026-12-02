# 457 — El prefijo del aborto y los avisos del cardan salen de la tabla

Estado: **hecho; suite 965/965 y las escenas `--mixed-test` y `--hud-test` en
verde.** Los fragmentos de abajo los aplica el padre en una sola pasada.

## Las clave canonicas

| clave | espanol | ingles |
|---|---|---|
| `hud.telemetry.tower.rejected` | `No se puede abortar: {0}` | `Cannot abort: {0}` |
| `hud.telemetry.gimbal.on` | `Cardan encendido en {0} motor(es).` | `Gimbal on in {0} engine(s).` |
| `hud.telemetry.gimbal.off` | `Cardan apagado en {0} motor(es).` | `Gimbal off in {0} engine(s).` |
| `hud.telemetry.gimbal.none` | `La nave no tiene motores con cardan.` | `The ship has no engines with a gimbal.` |

`Main.ApplyAbortKey` arma el rechazo con `string.Format` sobre
`hud.telemetry.tower.rejected` y el motivo que ya devolvia el nucleo;
`Main.ApplyGimbalKey` elige entre las tres del cardan con la cantidad como
argumento de `string.Format`. `SelfTest.Flight.cs` ata las tres guardas a las
mismas claves y ya no al texto (`:1517-1528`, `:2183-2192`).

## Los dos rojos y las tres lineas

`text
dotnet test: Correctas! - Con error: 0, Superado: 965, Omitido: 0, Total: 965
Godot --headless --path game -- --mixed-test: MIXEDTEST OK (exit=0)
Godot --headless --path game -- --hud-test: HUDTEST OK (exit=0)
`

Rojo con el codigo anterior (familia nueva, tabla y `Main` sin tocar):

`text
HUDTEST ingles_avisos aborto=False cardan=False sin_motor=False espanol_igual=True ok=False
HUDTEST ingles_avisos lineas rechazo="No se puede abortar: The escape system is no longer attached: the abort was already used or the tower was lost." cardan="Cardan encendido en 2 motor(es)." sin_motor="La nave no tiene motores con cardan." espanol_antes="No se puede abortar: El sistema de escape ya no esta unido: el aborto ya se uso o la torre se perdio. | Cardan apagado en 2 motor(es). | La nave no tiene motores con cardan." espanol_despues="No se puede abortar: El sistema de escape ya no esta unido: el aborto ya se uso o la torre se perdio. | Cardan apagado en 2 motor(es). | La nave no tiene motores con cardan."
`

Verde despues:

`text
HUDTEST ingles_avisos aborto=True cardan=True sin_motor=True espanol_igual=True ok=True
HUDTEST ingles_avisos lineas rechazo="Cannot abort: The escape system is no longer attached: the abort was already used or the tower was lost." cardan="Gimbal on in 2 engine(s)." sin_motor="The ship has no engines with a gimbal." espanol_antes="No se puede abortar: El sistema de escape ya no esta unido: el aborto ya se uso o la torre se perdio. | Cardan apagado en 2 motor(es). | La nave no tiene motores con cardan." espanol_despues="No se puede abortar: El sistema de escape ya no esta unido: el aborto ya se uso o la torre se perdio. | Cardan apagado en 2 motor(es). | La nave no tiene motores con cardan."
`

`espanol_antes` y `espanol_despues` son la misma cadena en las dos corridas: el
texto visible en espanol no cambio una letra.

## Fragmentos

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--hud-test`, lista de familias (despues de aplicar el 428 y el 446)
antes: `ingles_nucleo`, `ingles_telemetria`
despues: `ingles_nucleo`, `ingles_avisos`, `ingles_telemetria`
comando: pwsh -File tools/verify.ps1 -ListarEscenas
`

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», parrafo de conteo (el que el 446 deja en 42 lineas y veintitres familias)
antes:
Las 42 líneas con prefijo `HUDTEST ` se reparten en veintitrés familias, más la línea final
`HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
que devuelve 42 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
agrupando la captura por primer token, devuelve veinticuatro familias (las veintitrés de abajo más `OK`/`FALLIDO`):
`acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues:
Las 44 líneas con prefijo `HUDTEST ` se reparten en veinticuatro familias, más la línea final
`HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
`Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
que devuelve 44 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
agrupando la captura por primer token, devuelve veinticuatro familias:
`acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST' | Measure-Object
`

Nota: la cuenta de lineas pasa de 42 a 44 y la lista de familias suma
`ingles_avisos=2`; las otras cifras no se mueven. El conteo es el que devuelve
`Select-String` sobre el fuente, la misma convencion que usa el resto del
parrafo, donde `acople FALLA` tampoco sale en una corrida normal.

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», tabla de familias, después de la fila `ingles_nucleo`
antes: falta la fila
despues: | `ingles_avisos` | 2 | `aborto=<bool> cardan=<bool> sin_motor=<bool> espanol_igual=<bool> ok=<bool>`; y `lineas rechazo="<texto>" cardan="<texto>" sin_motor="<texto>" espanol_antes="<texto>" espanol_despues="<texto>"` |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: «Qué vigila `--hud-test`», después de la viñeta de las fases del nucleo
antes: falta la viñeta
despues: - Avisos de tecla: con el idioma en ingles, el rechazo del aborto y los dos avisos del cardan tienen que ser el texto de su clave (`hud.telemetry.tower.rejected` y `hud.telemetry.gimbal.on/off/none`), armado con `string.Format` y la cantidad de motores de la corrida; `Main.ApplyAbortKey` y `Main.ApplyGimbalKey` se aprietan con sus teclas reales sobre una nave con torre ya usada y sobre la nave de fabrica, y el caso sin motores sobre una capsula sola, que tiene que decir que no hay cardan. La misma medicion se repite en espanol antes y despues y las dos cadenas tienen que ser iguales: el espanol que el jugador ya leia no cambia.
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: ESTADO.md
donde: viñeta «HUD» del mapa de suites (linea 53)
antes: - **HUD**: franja, telemetría en los dos idiomas, piezas, motivos y fases del núcleo, topes de ancho y bitácora — `--hud-test` (veintidós familias).
despues: - **HUD**: franja, telemetría en los dos idiomas, piezas, motivos y fases del núcleo, avisos de tecla, topes de ancho y bitácora — `--hud-test` (veinticuatro familias).
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)' -AllMatches
`

La viñeta de `ESTADO.md` decia veintidós familias y ya estaba en veintitrés desde
que el 446 sumo `dificultad_paracaidas`; el numero nuevo, medido hoy, es
veinticuatro.

## Lo que no cambia

- El aviso del aborto **exitoso** (`Aborto: la capsula se separo del cohete...`)
  sigue escrito a mano: el item 457 nombra el prefijo del rechazo, no ese aviso.
- Los avisos de `ShowMessage` que no son de teclas siguen como estaban.
