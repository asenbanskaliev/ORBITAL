# Revision independiente de la tanda 453-464 (item 466, ciclo C11)

Revision de contexto fresco sobre el worktree. No se modifico codigo ni pruebas y no se
ejecuto `dotnet test` ni Godot: cada veredicto es de lectura, con cita de linea. Alcance:
lo que cambio despues de `REVISION-455.md` (453, 454, 458, 459, 462, 463, 464).

El revisor no escribio este archivo por su rol de solo lectura; el padre transcribe su
informe sin cambios de contenido.

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 0 |
| `deuda` | 9 |
| `correcto` | 6 |
| **total** | **15** |

## Hallazgos, ordenados por lo que pierde el jugador

| # | gravedad | archivo:linea | hallazgo | unidad propuesta |
|---|---|---|---|---|
| 1 | `deuda` | `FleetSave.cs:87`, `:243-249`, `:221-222`, `:286`; `SaveGame.cs:417`, `:883` | **El rastro de la v3 en la flota.** `Capture` escribe `Version = CurrentVersion` en la raiz (vale 2) y cada nave conserva `Version = 3`. Al leer, `ReadFleetFile` compara **solo la version de la raiz** y nunca mira la de las naves; `Restore` delega cada una en `SaveGameService.Load`, que acepta 1..3. Un sobre con naves v3 dentro carga hoy sin perdida; lo que rompe es que la raiz diga 3 (dos claves `"Version"` con duenos distintos) y que una compilacion anterior acepte el sobre y rechace **cada** nave atribuyendo a una nave lo que es de todas. Ademas `:286` reasigna la version que acaba de validarse: asignacion muerta. | `fix(flota): el sobre declara la version de su contenido` |
| 2 | `deuda` | `Main.cs:423-426` frente a `:141-143`, `:147`, `:322`; `DifficultySelector.cs:243-250` | **La dificultad tiene dos duenos y el perfil solo lee uno.** El mundo se reconstruye con la dificultad del archivo, pero `FlightDifficulty` se compone con `GameFlow.Settings.Difficulty`, que `Choose` escribe al pulsar sin confirmar. Elegir Dificil, guardar, tocar Normal en la pantalla de partida nueva, salir y Continuar deja planetas escalados con Dificil y calor/paracaidas con Normal. El perfil tampoco viaja en la partida. | `fix(mundo): la dificultad de la partida es una sola` |
| 3 | `deuda` | `Main.cs:414-435` | **Guarda muerta en la puerta nueva.** `fleet is null` no es alcanzable desde la escena; el `ThrowIfNull(sim)` valida un parametro que en la rama de flota no se usa. | `refactor(flota): una sola puerta de la dificultad` |
| 4 | `deuda` | `VesselFleet.cs:67`, `:88`; `SelfTest.Fleet.cs:512-517`; `Main.cs:2635` | **La herencia al incorporar no tiene diente.** La prueba 5d adopta las naves y **despues** aplica el perfil, asi que mide el setter y no la herencia; quitar `ApplyTo` de `Adopt` o de `Add` deja verde la escena y el nucleo. | `test(flota): la nave que se incorpora hereda el perfil` |
| 5 | `deuda` | `PRUEBAS-DIENTES-ACCESO-440.md:31-33`, `:65-67`, `:96`, `:106-111` | **Las filas del 454 citan lineas que ya no existen.** El indice resuelve por suite y sigue diciendo 118/118 mientras el auditor que va a la linea no encuentra la rama. | `docs(auditoria): las filas del 454 citan el codigo vivo` |
| 6 | `deuda` | `KeyBindingsStore.cs:56-62`, `:100-104`; `KeyBindings.cs:255-258` | **La garantia «una fila no borra el mapa» vale solo para las reservadas.** Una accion desconocida en una fila hace que `Load` devuelva la tabla de fabrica entera sin aviso, y una repeticion entre acciones sigue devolviendo todo. El 459 cerro el caso `Shift`, no la clase. | `fix(teclas): una fila rota no borra las demas` |
| 7 | `deuda` | `SettingsPanel.cs:79`, `:574-578`; `GameFlow.cs:139-146` | **El panel edita una copia**: `_settings` es un objeto distinto del global y cada `SaveSettings` lo reemplaza, asi que el siguiente `Apply` del panel pisa cambios de otro dueno. | `refactor(ajustes): el panel edita los ajustes vigentes` |
| 8 | `deuda` | `Main.cs:442-466` frente a `:3509-3529` | **Dos lecturas de la carrera con reglas distintas**: la tolerancia de aterrizaje lee carrera y mejoras; la economia lee solo la carrera. | `refactor(carrera): una sola lectura de la carrera` |
| 9 | `deuda` | `TextosConUnSoloDuenoTests.cs:112-116` | La prueba del texto del paracaidas **mide la fuente** de `SettingsPanel.cs`: un refactor inocente se pone rojo y una copia escondida pasa verde. | `test(ajustes): la fila se mide por su comportamiento` |
| 10 | `correcto` | `VesselFleet.cs:47-59`; `FlightDifficulty.cs:31-39`; `FlightSimulator.cs:251`, `:264`, `:274` | Un solo dueno del perfil en produccion: los tres campos solo los escribe `FlightDifficulty.ApplyTo` y el unico escritor de la flota es `Main.ApplyFlightSettings`. | — |
| 11 | `correcto` | `GimbalRules.cs:41-48` | `Motors` es privada; el criterio de «motor con cardan» tiene un dueno. La prueba lo fija solo por nombre. | — |
| 12 | `correcto` | `Hud.Telemetry.cs:508-528` | La cuenta de carenados comparte el recorrido de la torre; las lineas no cambian. Cierra la deuda 17 del 455. | — |
| 13 | `correcto` | `SettingsPanel.cs:394-406`; `SelfTest.Screens.cs:385`, `:401` | El refresco no emite senales ni llama a `Apply`; la prueba compara **los bytes del archivo** al abrir y al cerrar. | — |
| 14 | `correcto` | `SettingsPanel.cs:309-315`, `:330-334`; `Localization.cs:67`, `:381` | La fila del paracaidas tiene clave propia, se localiza por nombre y la ausencia del control se informa como fallo. | — |
| 15 | `correcto` | `SaveGame.cs:589-590`, `:608`, `:951`, `:776` | Lo nuevo que se guarda se relee: dificultad y semilla por `WorldForStart`, y `ParachuteDeployed` por la fisica y el HUD. | — |

## Ya documentado y no reabierto

- `SelfTest.Hud.cs:3082` y `:3307`: 455 #5 y #8.
- `TryBind(..., out reason)` sin llamador de produccion y `settings.keyTaken`: 455 #3, **sigue abierto** (item 468 en curso).
- `Main.IsFleetSave` repite la deteccion de `FleetSaveService.FromJson`: 455 #4.
- «29 acciones» con 30 en `KeyAction`: 455 #21.
- Semilla frente a `sistema.json`: 455 #20 (item 467 en curso). Aviso del cardan: 455 #10 (cerrado por 457).
- Cerradas por esta tanda: 455 #1 (458), #2 (459), #6 y #7 (462), #9 y #17 (463), #16 (464).

## Veredicto por item

| item | veredicto | evidencia |
|---|---|---|
| 453 | cumplido con deuda | `SaveGame.cs:417`, `:883`; `SaveVersionTests.cs:38-169` |
| 454 | cumplido con deuda | `PRUEBAS-DIENTES-ACCESO-440.md`; citas vencidas (#5) |
| 458 | cumplido con deuda | `VesselFleet.cs:47-59`, `:67`, `:88`; `Main.cs:414-435` |
| 459 | cumplido con deuda | `KeyBindings.cs:246-258`; `KeyBindingsTests.cs:184-240` |
| 462 | cumplido | `SettingsPanel.cs:309-334`; `SelfTest.Screens.cs:128-164` |
| 463 | cumplido | `GimbalRules.cs:41-48`; `Hud.Telemetry.cs:508-528` |
| 464 | cumplido | `SettingsPanel.cs:394-406`; `SelfTest.Screens.cs:356-416` |

## Limites de esta revision

- Sin `dotnet test`, sin Godot y sin `cobertura-mutacion.ps1`: no hay rojo ni verde
  observado; los veredictos de escena se apoyan en las mediciones que escriben los
  fragmentos de cada unidad, no en una corrida propia.
- Sin copia de linea base: lo «preexistente» se marca por el texto y las citas.

## Unidades propuestas

1. `fix(flota): el sobre declara la version de su contenido` (#1).
2. `fix(mundo): la dificultad de la partida es una sola` (#2).
3. `refactor(flota)`: una sola puerta (#3) con `test(flota)` de la herencia (#4).
4. `fix(teclas): una fila rota no borra las demas` (#6).
5. `refactor(ajustes)`: el panel edita los ajustes vigentes (#7) con `test(ajustes)` (#9).
6. `refactor(carrera): una sola lectura de la carrera` (#8).
7. `docs(auditoria): las filas del 454 citan el codigo vivo` (#5).

## Key Learnings

- Una version de formato que valida por igualdad deja de ser guardian cuando el archivo lleva **dos** claves `Version` con duenos distintos: el sobre dice 2, las naves dicen 3 y nada compara las dos.
- Un dato «unico» compuesto de dos archivos no es unico: la dificultad que escala el mundo puede salir de la partida y la que escala el vuelo de los ajustes, y coinciden solo mientras el jugador no toque la pantalla.
- Una prueba de escena que adopta las naves **antes** de aplicar el perfil verifica el setter, no la herencia; el camino que si la usa queda sin diente y el nucleo no lo cubre.
