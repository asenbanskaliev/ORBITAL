# Revision independiente de la tanda 440-451 (item 455, ciclo C11)

Revision de contexto fresco sobre el codigo del worktree. No se modifico codigo ni
pruebas y no se ejecuto `dotnet test` ni Godot: cada veredicto sale de lectura con
cita de linea. Alcance: 440, 445, 446, 447, 448, 449 y 451.

El revisor no escribio este archivo por su rol de solo lectura; el padre transcribe
su informe sin cambios de contenido.

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 2 |
| `deuda` | 17 |
| `correcto` | 5 |
| **total** | **24** |

## Hallazgos, ordenados por lo que pierde el jugador

| # | gravedad | archivo:linea | hallazgo | unidad propuesta |
|---|---|---|---|---|
| 1 | `defecto` | `game/Scripts/Main.cs:394`, `:397` | La dificultad termica y del paracaidas se escriben **solo en `_sim`**. Las demas naves de la flota nacen con 1,0: `VesselFleet.Advance` copia solo el warp (`VesselFleet.cs:104-107`), y `Adopt`/la carga no aplican nada (`Main.cs:191-201`, `:3611-3619`). Al cambiar de nave con `C` el HUD pasa a ese simulador (`Main.cs:3022-3026`) y publica la terminal de Normal mientras la fisica usa el area de Normal. | `fix(flota): la dificultad llega a todas las naves` |
| 2 | `defecto` | `src/Ors.Core/Settings/KeyBindings.cs:244-246` | Shift era una tecla legal antes del 451. Un `teclas.json` con una accion atada a Shift hace que `Clamped` devuelva **la tabla de fabrica entera**, y el siguiente guardado la escribe: se pierden todos los remapeos, sin mensaje. | `fix(teclas): una fila reservada no borra el mapa` |
| 3 | `deuda` | `src/Ors.Core/Settings/KeyBindings.cs:179` | La sobrecarga `TryBind(..., out reason)` solo la llama `KeyBindingsTests.cs:124`; produccion usa la de 3 argumentos y el panel publica `settings.keyTaken`, falso para las nueve teclas reservadas. | `fix(ajustes): el rechazo de una tecla reservada se explica` |
| 4 | `deuda` | `game/Scripts/Main.cs:337-350` | `Main.IsFleetSave` repite la decision de forma que ya tiene `FleetSaveService.FromJson` (`FleetSave.cs:173-184`). | `refactor(persistencia): una sola prueba de forma de flota` |
| 5 | `deuda` | `game/Scripts/Hud.Marks.cs:258-259` | El producto «factor del cuerpo x multiplicador del jugador» tiene tres copias: aqui, en `FlightSimulator.cs:552` y en la prueba (`SelfTest.Hud.cs:3307`). La prueba compara el HUD contra su propia copia. | `refactor(hud): el vuelo publica el factor efectivo` |
| 6 | `deuda` | `game/Scripts/SettingsPanel.cs:310` | La fila del paracaidas se rotula con `keys.action.parachute`: dos duenos del mismo texto y dos filas «Paracaidas» en pantalla. | `feat(ajustes): la fila del paracaidas tiene su propio texto` |
| 7 | `deuda` | `game/Scripts/SelfTest.Screens.cs:101-107` | La unica puerta del jugador al `ParachuteDifficulty` no la mide ninguna prueba: borrar la fila deja la escena en verde. | `test(ajustes): la fila del paracaidas guarda` |
| 8 | `deuda` | `game/Scripts/SelfTest.Hud.cs:3082` | La prueba del 446 escribe `sim.ParachuteMultiplier` a mano en vez de pasar por `Main.ApplySettings`. | `test(hud): la dificultad llega al simulador por su puerta` |
| 9 | `deuda` | `src/Ors.Core/Parts/GimbalRules.cs:41` | `Motors` es `public` y no tiene lector fuera de su archivo. | `refactor(cardan): Motors deja de ser publico` |
| 10 | `deuda` | `game/Scripts/Main.cs:2840-2842` | El aviso del cardan esta escrito en espanol a mano. Con `UiLanguage = English` el HUD publica «Cardan apagado en 2 motor(es).» | `feat(textos): el aviso del cardan sale de la tabla` |
| 11 | `deuda` | `src/Ors.Core/World/TerrainSeeds.cs:42` | El limite de seis digitos tiene tres duenos: `Maximum` (`:23`), `span.Length > 6` (`:42`) y `MaxLength = 6` (`DifficultySelector.cs:186`). | `refactor(semilla): el largo del texto sale de Maximum` |
| 12 | `deuda` | `game/Scripts/Main.cs:142` | `TakeTerrainSeed` se consume antes de mirar `wantsSave` (`:134`): Continuar descarta la semilla elegida y la siguiente partida nueva arranca en 0. | `fix(semilla): continuar no gasta la eleccion` |
| 13 | `deuda` | `game/Scripts/DifficultySelector.cs:190` | El contrato dice que la semilla se aplica con Enter o Aleatoria, pero `FocusExited` tambien llama `ApplySeed`. | `fix(semilla): una sola puerta de confirmacion` |
| 14 | `deuda` | `game/Scripts/Main.cs:923` | La guarda `KeyMap.IsReserved` del `switch` de P/F6/F7 no puede ser falsa hoy. | `refactor(entrada): el bloque fijo y su lista son el mismo conjunto` |
| 15 | `deuda` | `src/Ors.Core/Settings/KeyBindings.cs:87-96` | La franja y la pausa siguen escribiendo las teclas fijas a mano (`Hud.cs:297-298`, `:323-324`, `:328`). Resto del hallazgo 1 de `ARQUITECTURA-431.md:49-51`. | Citado como abierto |
| 16 | `deuda` | `game/Scripts/SettingsPanel.cs:378-388` | `Refresh` llama `Apply` al final; un valor que no cae en el paso del control dispara `ValueChanged` antes de poblar `_fullscreen` y `_resolution` y persiste `Fullscreen = false`. | `fix(ajustes): refrescar no dispara guardados` |
| 17 | `deuda` | `game/Scripts/Hud.Telemetry.cs:564-577` | La cuenta de carenados recorre `Vessel.Parts` completa en cada fotograma aunque el metodo ya recorre las piezas en `:613`. | `refactor(hud)`: unir el recorrido |
| 18 | `deuda` | `tests/Ors.Core.Tests/FairingIdentityTests.cs:53-71` | El consumidor del HUD del predicado de carenado no se ejerce: volver a `Id.StartsWith("fairing")` deja la suite en verde. | `test(hud): la pieza con prefijo fuera de aerodinamica no publica la linea` |
| 19 | `deuda` | `game/Scripts/SelfTest.Fleet.cs:422-425` | El fixture de la «flota anterior al 439» se arma con el escritor actual: prueba la forma, no los bytes viejos. | `test(persistencia): fixture literal del sobre anterior al 439` |
| 20 | `deuda` | `game/Scripts/Main.cs:371-379` | El mensaje de la semilla promete aplicarse a la proxima partida nueva, pero con un `sistema.json` presente `LoadSolarSystem` construye desde el archivo e ignora el `WorldSettings`. | `fix(mundo): la semilla y la dificultad tambien alcanzan al sistema propio` |
| 21 | `deuda` | `game/Scripts/KeyMap.cs:99` | Los comentarios cuentan 29 acciones y `KeyAction` ya tiene 30 con `Gimbal` (igual en `SettingsPanel.cs:186`, `:236`). | Correccion de texto, sin unidad |
| 22 | `correcto` | `src/Ors.Core/Parts/PartDefinition.cs:159-160` | Un solo predicado de carenado, leido por `ActivationZone.cs:241` y `Hud.Telemetry.cs:566`. | — |
| 23 | `correcto` | `src/Ors.Core/Persistence/FleetSave.cs:300-307` | La migracion del mundo al sobre tiene dueno unico en memoria y la raiz manda. | — |
| 24 | `correcto` | `game/Scripts/Main.cs:298-350` | `WorldForStart`, `IsFleetSave` y `LoadStartVessels` son la misma ruta que usa `_Ready`. | — |

## Ya documentado y no reabierto

- `FairingSplit.cs:62-65` y `PauseMenu.ToggleOnKey` solo de autotest: `REVISION-C11.md:79-89`.
- `KeyMap.Bindings` sin lector, `ResetAllKeys` sin llamador, `GameSettings.CurrentVersion` sin lectores: `REVISION-C11.md:81-89`.
- Franja construida por fotograma y teclas fijas a mano: `ARQUITECTURA-431.md:49-51`, `:237-249`.
- `keys.action.eva` dentro de la franja: `ARQUITECTURA-431.md:83-99`.
- Tablas enum a clave que caen en cadena vacia: `ARQUITECTURA-431.md:143-156`.
- El cardan resta autoridad: item 452, corregido despues de esta revision.
- Avisos de `ShowMessage` en espanol:

## Veredicto por item

| item | veredicto | evidencia |
|---|---|---|
| 440 | cumplido | Vista de sistema con la flota (`WorldRenderer.cs:704`, `SelfTest.Fleet.cs:592-693`); semilla con pantalla y viaje (`DifficultySelector.cs:169-240`, `Main.cs:141-143`); color con autoria (`Editor.cs:2282-2302`); cardan por tabla (`Main.cs:2818-2845`). Deudas 6, 9, 10, 11, 12, 13. |
| 445 | cumplido | `analisis/PRUEBAS-DIENTES-CALOR-PARACAIDAS.md:30-41`, `:50-63`, con 14 filas. |
| 446 | cumplido con deudas | HUD y vuelo usan el mismo producto (`Hud.Marks.cs:258-267` = `FlightSimulator.cs:552`); la fila existe (`SettingsPanel.cs:302-338`). Deudas 1, 5, 6, 7, 8, 16. |
| 447 | cumplido | Migracion con prioridad de la raiz (`FleetSave.cs:300-307`), 11 casos. Observacion 19. |
| 448 | cumplido | Predicado unico y dos llamadores (`PartDefinition.cs:159-160`). Deuda 18. |
| 449 | cumplido | `WorldForStart` distingue por `Vessels` y migra (`Main.cs:298-328`), FLEETTEST 5c. Deuda 4. |
| 451 | cumplido con defecto | `Reserved` incluye Shift (`KeyBindings.cs:95`). Defecto 2 y deuda 3. |

## Limites de esta revision

- No se ejecuto `dotnet test` ni Godot y no hay copia de linea base: no hay rojo ni
  verde observado. Cada afirmacion es de lectura, con linea.
- Las cifras de suites citadas son las que escriben los informes.

## Unidades propuestas

1. `fix(flota): la dificultad llega a todas las naves` (#1).
2. `fix(teclas): una fila reservada no borra el mapa` (#2).
3. `fix(ajustes): el rechazo de una tecla reservada se explica` (#3).
4. `refactor(persistencia): una sola prueba de forma de flota` (#4).
5. `refactor(hud): el vuelo publica el factor efectivo` (#5) y `test(hud)` (#18).
6. `feat(ajustes)`: texto propio de la fila (#6), prueba de la fila (#7) y del cableado (#8).
7. `refactor(semilla)` (#11) con `fix(semilla)` (#12, #13).
8. `feat(textos)` del aviso del cardan (#10) y `refactor(cardan)` (#9).
9. `fix(ajustes)`: refrescar no dispara guardados (#16); #17, #19, #20, #21.

## Key Learnings

- Una dificultad que se escribe «en el simulador activo» es un ajuste con dos duenos en cuanto hay flota: el HUD que lee el simulador hereda el silencio en vez de delatarlo.
- Una prueba que inyecta el campo que debia verificar valida una copia; con tres copias del mismo producto, todas pueden coincidir en el valor equivocado.
- Ampliar la lista de teclas reservadas cambia el archivo del jugador: el rechazo entro en el mapa, pero el recorte del archivo no distingue una fila invalida de treinta validas.
