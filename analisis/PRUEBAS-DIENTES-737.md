# Dientes de 737 — las tres banderas C22 en la puerta

Ítem 737, parte de herramienta. `tools/verify.ps1` registra `--c22-test`,
`--c22-drop-test` y `--c22-reopen-test` sobre `res://Scenes/Main.tscn`. Las tres
producen una fila propia y deciden el código de la puerta. Cierre y reapertura
usan el mismo `APPDATA`, conservado entre los dos procesos y borrado después de
la reapertura o en el `finally` si la corrida se corta.

## Lista antes y después

Antes, `pwsh -NoProfile -File <repo>-worktrees\ors-c22-banderas\tools\verify.ps1 -ListarEscenas`
devolvió 28 líneas:

`text
--autotest
--menu-test
--pause-test
--burn-test
--moon-test
--node-test
--band-test
--transfer-test
--system-test
--design-test
--abort-test
--eva-test
--mixed-test
--hud-test
--revert-test
--teleport-test
--base-test
--save-test
--fleet-test
--mar-test
--career-test
--perf-test
--editor-test
--click-test
--color-test
--world-test
--hub-test
--f9-test
`

Después, el mismo comando devolvió 31 líneas:

`text
--autotest
--menu-test
--pause-test
--burn-test
--moon-test
--node-test
--band-test
--transfer-test
--system-test
--design-test
--abort-test
--eva-test
--mixed-test
--hud-test
--revert-test
--teleport-test
--base-test
--save-test
--fleet-test
--mar-test
--career-test
--perf-test
--editor-test
--click-test
--color-test
--world-test
--hub-test
--f9-test
--c22-test
--c22-drop-test
--c22-reopen-test
`

## Las 31 escenas en verde y el cruce documental pendiente

Comando:

`text
pwsh -NoProfile -File <repo>-worktrees\ors-c22-banderas\tools\verify.ps1
`

Identificador y veredictos del registro
`analisis/ejecuciones/20261202T091102Z-69e65546/ejecucion.txt`:

`text
id: 20261202T091102Z-69e65546
veredicto: --c22-test = OK (codigo 0) C22TEST OK
veredicto: --c22-drop-test = OK (codigo 0) C22TEST cierre OK
veredicto: --c22-reopen-test = OK (codigo 0) C22TEST reabrir OK
veredicto: --perf-test = OK (codigo 0) PERFTEST OK
cuenta_escenas: OK: 31
codigo_puerta: 1
`

Las líneas completas de las tres escenas fueron:

`text
C22TEST p5 listo=True acelerador=0,000->0,184->0,153 eje=0,184/0,153 giro_a=1 eje_a=1 giro_d=-1 eje_d=-1 suelto=True ok=True
C22TEST p9 antes=True pasos=2 pasos_disco=2 archivo=True partida=True aviso_guarda=True ok=True
C22TEST n8 amerizar modo=Splashed premio=198 esperado=198 saldo=1398 misiones=1 impacto=23,94 ok=True
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=0 saldo2=1398 vuelve_a_cobrar=False ok=True
C22TEST n12b guardar=True cargar=True premio3=0 saldo3=1398 misiones=1 vuelve_a_cobrar=False ok=True
C22TEST OK
C22TEST n13 cerrar premio=198 saldo=1398 pasos_memoria=2 desafios=False partida=False carrera=True saldo_disco=1398 aviso="Landing complete: +198 credits. Funds: 1398." aviso_ingles=True ok=True
C22TEST cierre OK
C22TEST n13 reabrir pasos=0 desafios=False saldo=1398 esperado=1398 misiones=1 partida=False perdido=True conservado=True ok=True
C22TEST reabrir OK
`

Las 31 escenas pasaron. La puerta completa no quedó verde porque el cruce que
ya existía contra `README.md` detectó la cifra anterior, única causa del rojo:

`text
  mixedtest: 35 secciones prometidas y todas impresas
[rojo] README.md dice 28 verificaciones de escena y hay 31 escenas
[rojo] verificacion FALLIDA (codigo 1): 1 fallo(s) del build, la suite, una escena o un cruce de documentos.
`

`README.md` estaba fuera de la superficie permitida y no se editó. Tampoco se
debilitó el cruce para ocultar el desacuerdo.

## Fila de mutación (regla 15)

| # | unidad | archivo mutado | prueba pública | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | 737, herramienta | `game/Scripts/SelfTest.C22.cs` | `pwsh -NoProfile -File <repo>-worktrees\ors-c22-banderas\tools\verify.ps1` | `:129`, `bool released = C22Near(scene._turn, 0.0) && C22Near(scene._sim.TurnAxis, 0.0);` cambió a `bool released = false;` | `C22TEST p5... suelto=False ok=False`, `C22TEST FALLIDO`, `--c22-test = FALLIDO (codigo 1)`, `cuenta_escenas: FALLIDO: 1, OK: 30`; la puerta cerró `FALLIDA (codigo 1)` con dos fallos: la escena mutada y el cruce de README ya declarado | se repuso la expresión y el SHA-256 volvió de `AEE81A44D6080123EEB3EDF790165D7C2431F9D5532B92C168079C022A278080` a `342A7ADF7506DE435D7139529598E56EB6401D378E77F58FDE9A26462D276B13`, idéntico al previo | muerde |

Registro rojo: `analisis/ejecuciones/20261202T091553Z-69e65546`.

`text
C22TEST p5 listo=True acelerador=0,000->0,188->0,160 eje=0,188/0,160 giro_a=1 eje_a=1 giro_d=-1 eje_d=-1 suelto=False ok=False
C22TEST FALLIDO
[fallido] --c22-test codigo=1
[rojo] README.md dice 28 verificaciones de escena y hay 31 escenas
[rojo] verificacion FALLIDA (codigo 1): 2 fallo(s) del build, la suite, una escena o un cruce de documentos.
`

El segundo fallo respecto de la corrida anterior es el aportado por la mutación:
la primera corrida tenía solamente el fallo documental; ésta tiene ese mismo
fallo y, además, `--c22-test` en `FALLIDO` con código 1.

### Fila 2 — subitem (a), la corrección de N12

| # | unidad | archivo mutado | prueba pública | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|---|---|
| 2 | 737, subitem (a) | `game/Scripts/FlightIncome.cs` | `--c22-test` (líneas `n12` y `n12b`) y `dotnet test <repo>-worktrees\ors-c22-banderas\Ors.slnx` | `:138`, `if (careerMissionsAtSave is int saved && _career.CompletedMissions > saved)` cambió a `if (careerMissionsAtSave is int saved && _career.CompletedMissions > int.MaxValue)`, que apaga la marca de la carga | `C22TEST n12... premio2=198 saldo2=1596 vuelve_a_cobrar=True ok=False`, `C22TEST n12b... premio3=198 saldo3=1794 misiones=3 vuelve_a_cobrar=True ok=False`, `C22TEST FALLIDO`, `CODIGO=1`; la suite no se corrió bajo mutación: el caso vive en la escena `--c22-test` y la mutación no toca el núcleo | se repuso la condición y el SHA-256 volvió de `4AE05C1552ECC144C02373142C12198778E89DEFC89AB3EDDCE83476C173A0E2` a `5E46AB5709CBBDA99E2CA986C259FE9F64D251C06E2013A62C9152FA9E779DB7`, idéntico al previo; la corrida restituida dio `premio2=0 saldo2=1398`, `premio3=0 misiones=1` y `C22TEST OK` con código 0 | muerde |

Rojo literal:

`text
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=198 saldo2=1596 vuelve_a_cobrar=True ok=False
C22TEST n12b guardar=True cargar=True premio3=198 saldo3=1794 misiones=3 vuelve_a_cobrar=True ok=False
C22TEST FALLIDO
CODIGO=1
`

Verde restituido:

`text
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=0 saldo2=1398 vuelve_a_cobrar=False ok=True
C22TEST n12b guardar=True cargar=True premio3=0 saldo3=1398 misiones=1 vuelve_a_cobrar=False ok=True
C22TEST OK
CODIGO=0
`

La reproducción completa, la sonda de partidas v5 y la decisión de producto
pendiente están en `analisis/c22/C22-N12-REPRODUCCION.md`.

## Suite y compilación finales

Después de restituir el archivo:

`text
dotnet test <repo>-worktrees\ors-c22-banderas\Ors.slnx
Correctas! - Con error:     0, Superado:  1286, Omitido:     0, Total:  1286, Duración: 6 s - Ors.Core.Tests.dll (net8.0)
`

La compilación posterior recompuso también el ensamblado de Godot que había
quedado de la corrida mutada:

`text
dotnet build <repo>-worktrees\ors-c22-banderas\Ors.slnx
Compilación correcta.
    0 Advertencia(s)
    0 Errores
`

`Get-Process Godot*` no devolvió procesos antes ni después de las corridas con
ventana. `SelfTest.C22.cs` no conserva ningún cambio de esta unidad.

## Cifras que el propietario debe actualizar fuera de esta superficie

- `README.md:134`: `28 verificaciones de escena` pasa a `31` y `27 sin ventana`
  pasa a `30 sin ventana`. Es necesario para que la puerta completa cierre en
  verde.
- `PRUEBAS.md:308-309`: `27 de las 28` pasa a `30 de las 31`. En `:720`, el censo
  medido con su propio comando es ahora **34 coincidencias, 33 únicas y 31 que
  corre la verificación**; `--perfil` y `--fps-instrument` no son escenas de la
  puerta y `--editor-test` aparece dos veces.
- `ARQUITECTURA.md:301`: la cantidad de la puerta pasa de 28 a 31; su censo debe
  reflejar las 34 coincidencias y 33 únicas medidas, incluidas las tres C22.
- `ESTADO.md:43,130-136`, `PLAN.md:46,453`: las referencias vigentes a 28
  escenas pasan a 31 (y `28 de 28` a `31 de 31` donde corresponda).
- `analisis/AUDITORIA-29-TAREAS.md:209` y `analisis/COLA-UNIDADES.md:585`:
  revisar sus cifras vigentes de 28 escenas.
- `analisis/c22/C22-B-EJECUCION.md:139-140` y
  `analisis/cambios/c22-instrumentacion.md:9-12`: la afirmación de que las tres
  banderas no están en la puerta quedó superada por esta unidad.

Las evidencias históricas (`analisis/C18*`, `analisis/pre19/` y los
`PRUEBAS-DIENTES-*` anteriores) conservan su cifra contemporánea de 28; no se
reescribieron informes históricos ni `TODO.md`.
