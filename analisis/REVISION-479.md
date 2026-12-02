# Revision independiente de la tanda 467-478 (item 479, ciclo C11)

Revision de contexto fresco sobre el worktree. No se modifico codigo, pruebas ni el estado
de git; no se ejecuto `dotnet test` ni Godot: cada veredicto sale de lectura, con cita de
linea. El revisor no escribio este archivo por su rol de solo lectura; el padre transcribe
su informe sin cambios de contenido.

Alcance: 467, 468, 469, 470, 472, 473, 475 y 476, mas la costura de reflexion del 478.

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 1 |
| `deuda` | 7 |
| `correcto` | 7 |
| **total** | **15** |

## Hallazgos, ordenados por lo que pierde el jugador

| # | gravedad | archivo:linea | hallazgo | unidad propuesta |
|---|---|---|---|---|
| 1 | `defecto` | `Main.cs:153`, `:156-157`, `:430-433`; `SolarSystemLoader.cs:409-414`; `SaveGame.cs:587-591`; `Main.cs:475-477` | **La dificultad elegida con un sistema propio no sobrevive al guardado.** `_world` sale de los ajustes en la partida nueva y el perfil de vuelo usa `_world.Difficulty`, pero el sistema propio se construye con `FileWorld`, que fuerza `Difficulty = Normal`. Al guardar, `Capture` escribe `simulator.World.Settings.Difficulty` (Normal); al continuar, `_world` es Normal y el calor y el paracaidas vuelven a Normal. La prueba del 467 fija `own.Settings.Difficulty == Normal` y no mide el perfil. | `fix(mundo): la dificultad del sistema propio sobrevive al guardado` |
| 2 | `deuda` | `KeyBindings.cs:341-353` | **Una fila reservada puede crear una repeticion y borrar el mapa entero.** `Clamped` repara la reservada con la tecla de fabrica **antes** de comprobar repeticiones. Con `{"Transfer":"P","Save":"G"}`, `Save` toma G y `Transfer` cae a su fabrica G: `used.Add` falla y devuelve `Default`. | `fix(teclas): una fila reservada no crea una repeticion` |
| 3 | `deuda` | `KeyBindings.cs:100-102`; `Hud.cs:304-337`; `Main.cs:1012-1024`, `:2875-2891`, `:2956` | **`KeyBindings.Fixed` no es el dueno del despacho.** La clase promete que mover una tecla fija se hace en un solo lugar, pero `Main` sigue escribiendo `Key.P/F6/F7`, `Key.M/V` y `Key.F2`. Si `Fixed` cambia, `Reserved` bloquea la tecla nueva, que nadie atiende, y la vieja queda libre para un remapeo. | `refactor(entrada): el despacho lee KeyBindings.Fixed` |
| 4 | `deuda` | `SelfTest.Fleet.cs:420-426`; `FleetSaveTests.cs:293-343` | **El caso 5c de flota sigue armado con el escritor actual.** El literal del 469 esta solo en el nucleo; la escena prueba la forma. | `test(flota): la escena 5c recorre el literal del 469` |
| 5 | `deuda` | `SelfTest.Screens.cs:1470-1476`, `:1457-1465`, `:1482`; `Menu.cs:201-206` | **La medicion del 478 depende de cuatro nombres privados.** `GetField("_world"/"_sim"/"_fleet")` y `GetMethod("ApplySettings")` usan `!`: un renombre lanza `NullReferenceException`, `RunScreensTest` no la captura y `Menu._Ready` llama sin `try`, asi que no se alcanza `SelfTest.Quit` y la escena queda hasta el tope. Ademas el `system` del fixture tambien es Hard, de modo que cambiar `_world.Difficulty` por `_sim.World.Settings.Difficulty` sigue pasando. | `refactor(escena): la medicion de la dificultad no depende de nombres privados` |
| 6 | `deuda` | `KeyBindings.cs:279-289`; `KeyBindingsTests.cs:125`; `KeyMap.cs:46`; `SettingsPanel.cs:588` | **La sobrecarga que arma la frase sigue sin lector de produccion.** El juego usa `KeyRefusal` y `ReasonKey`; la sobrecarga solo la llama una prueba. | `refactor(teclas): una sola forma de explicar el rechazo` |
| 7 | `deuda` | `GameSettings.cs:62-63`, `:106-107`; `Main.cs:476-477` | **`EffectiveHeatMultiplier` y `EffectiveParachuteMultiplier` quedaron sin lector de juego** despues del 472; solo las leen la escena y las pruebas. | `refactor(ajustes): Effective* tiene lector de juego o se retira` |
| 8 | `deuda` | `FleetSaveTests.cs:283-287` | **La prosa del fixture de flota cita una version que ya no existe**: dice que el sobre declara 2 y cita `FleetSave.cs:87`; el 473 elimino esa clave. | `test(flota): la prosa del fixture cita la version viva` |
| 9 | `correcto` | `GameSettings.cs:208-223` | `CopyFrom` es la lista completa: los nueve campos estan copiados. | — |
| 10 | `correcto` | `FleetSave.cs:18-25`, `:280-300` | La version del formato tiene un solo dueno: cada nave, validada en el sobre. | — |
| 11 | `correcto` | `KeyBindings.cs:238-305`; `SettingsPanel.cs:583-589` | La reservada, la ocupada y la vacia tienen frase propia. | — |
| 12 | `correcto` | `KeyBindingsStore.cs:65-131` | La accion desconocida y el valor no-texto se descartan fila por fila. | — |
| 13 | `correcto` | `Hud.cs:304-337`; `PauseMenu.cs:71-74` | La franja y la pausa muestran la tecla de su dueno. | — |
| 14 | `correcto` | `SettingsPanel.cs:98`; `GameFlow.cs:159-168` | El panel edita el objeto vigente y abrir la pantalla no escribe el archivo. | — |
| 15 | `correcto` | `Main.cs:298-301`, `:409-420` | Continuar ya no gasta la semilla y la semilla llega al terreno del sistema propio. | — |

## Ya documentado y no reabierto

- `PauseMenu.ToggleOnKey` solo lo llama el autotest: `REVISION-455.md:50`.
- `TryBind(..., out reason)` sin lector: `REVISION-455.md:25` (se retoma en #6).
- La guarda `fleet is null` de `ApplyFlightSettings`: `REVISION-466.md:25`.
- `Main.IsFleetSave` repite la forma de `FleetSaveService.FromJson`: `REVISION-455.md:26`.
- `KeyMap.Bindings`, `ResetAllKeys`, `GameSettings.CurrentVersion`, guarda de `FairingSplit`: `REVISION-C11.md:79-89`.
- `FocusExited` tambien aplica la semilla: `REVISION-455.md:35`.
- «29 acciones» con 30: corregido por el item 480.

## Veredicto por item

| item | veredicto |
|---|---|
| 467 | cumplido con deuda (el perfil del sistema propio no sobrevive, #1) |
| 468 | cumplido con deuda (#6) |
| 469 | cumplido con deuda (#4) |
| 470 | cumplido con deuda (#2) |
| 472 | **cumplido con defecto** (#1) |
| 473 | cumplido con deuda (#8) |
| 475 | cumplido con deuda (#3) |
| 476 | cumplido |

## Limites

- Sin `dotnet test`, sin Godot y sin copia de linea base: no hay rojo ni verde observado.
- El defecto 1 es de lectura; la sonda propuesta no se ejecuto.

## Sondas propuestas

- `WorldSettingsTests.UnSistemaPropio_ElMundoGuardadoConservaLaDificultadDeLaPartida`:
  `SolarSystemLoader.FromFile` con Hard/4242, `SaveGameService.Capture` y `ReadWorld` deben
  devolver Hard/4242.
- `KeyBindingsTests.UnaFilaReservadaYUnaValida_NoDevuelvenLaFabrica`:
  `{"Version":1,"Bindings":{"Transfer":"P","Save":"G"}}` no puede devolver la tabla entera.
- Caso 5c de `SelfTest.Fleet.cs`: usar el literal del 469 como archivo, no `Capture`.

## Key Learnings

- Un `WorldSettings` que se guarda desde `SolarSystem.Settings` no es el mismo que el `_world` de la escena: la dificultad puede viajar Normal aunque el vuelo aplique Dificil, y el jugador solo lo nota al reabrir.
- Una prueba que arma su expectativa con la misma constante que la pantalla mide la pantalla, no el despacho; la tecla puede cambiar en la lista y quedar muerta en el `switch`.
- La reflexion sobre campos privados convierte un renombre en un cuelgue de escena, sin `Quit`, en vez de una asercion roja.
