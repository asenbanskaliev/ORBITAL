# Pruebas dientes de las casillas de sandbox

Item 545. `SandboxTests` (13 casos) nacio en el item 536 y quedo sin fila de
auditoria en `tools/cobertura-mutacion.ps1`: la cifra de suites con auditoria
estaba en **126 de 127**. Con este informe la suite entra al indice y la cifra
pasa a **127 de 127**. La suite suma **doce aserciones** en **cinco** de sus
casos y **no agrega casos**: sigue con 13, y la suite completa sigue en
**1063**.

Metodo por fila: (1) una edicion en `src/Ors.Core/`; (2) `dotnet build
<repo>-worktrees\ors-filas-sandbox\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
-t:Rebuild` (ruta **absoluta**) y `dotnet test <csproj> --no-build --filter
"FullyQualifiedName~SandboxTests"`; (3) restauracion por copia byte a byte del
archivo leido antes de mutar y comparacion de SHA-256. **34 mutaciones
distintas, 74 corridas y 74 restauraciones con SHA-256 identico.**

**Las primeras sondas de cuatro ramas quedaron verdes y se cerraron con
asercion** (filas 16, 17, 18, 26 y 31 de la tabla). Despues del cierre, **las 34
mutaciones voltean la suite**: no quedo ninguna equivalente por dominio.

## Inventario de ramas

`metodo` es el rango del metodo en el archivo de prueba final (`lineas`) y `rama`
es el codigo del nucleo que ese metodo mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| SandboxTests | `ConCombustibleInfinito_ElTanqueNoBajaYElMotorSigueEncendido` | `SandboxTests.cs:81-114` | `Vessel.cs:1089` el corte del drenaje, `:1091` lo que devuelve el corte; el otro lado mide el mismo `:1089` sin la casilla |
| SandboxTests | `ConCombustibleInfinito_ElMotorEmpujaConElTanqueVacio` | `SandboxTests.cs:124-179` | `Vessel.cs:145` `HasReachableFuel` con la casilla; `:1089` y `:1091` otra vez, desde el empuje |
| SandboxTests | `SinGravedad_EnElAireLaNaveNoCae` | `SandboxTests.cs:187-202` | `FlightSimulator.cs:411` el corte `Sandbox.NoGravity && !InOrbit`; `Vessel.cs:85` el defecto de la nave |
| SandboxTests | `SinGravedad_EnOrbitaLaGravedadSigueActuando` | `SandboxTests.cs:216-279` | `FlightSimulator.cs:411` la excepcion `!InOrbit`; `:374` la conica cerrada; `:379` el piso; `:381` periapsis sobre el piso |
| SandboxTests | `SinArrastre_LaNaveConservaLaVelocidadYElCalorSigue` | `SandboxTests.cs:288-311` | `FlightSimulator.cs:662` el corte del arrastre; `:685` el calentamiento, que sigue su camino |
| SandboxTests | `ConPiezasIrrompibles_ElImpactoNoRompeNiDesprende` | `SandboxTests.cs:319-342` | `FlightSimulator.cs:781` el corte del dano; `:774` `LastImpactSpeed`; `:797` y `:805` la causa `Impact` |
| SandboxTests | `SinDanoPorCalor_LaPiezaSigueUnidaConLaTemperaturaAlta` | `SandboxTests.cs:350-376` | `FlightSimulator.cs:732` la consulta de la pieza sobrecalentada |
| SandboxTests | `ElRelleno_DejaLosTanquesEnLaCapacidadDeLaDefinicion` | `SandboxTests.cs:383-420` | `SandboxOptions.cs:113` la guarda de pieza unida, `:120` la de tanque lleno, `:125` la carga, `:126` la cuenta, `:131` el recalculo de la masa |
| SandboxTests | `LasCasillas_ViajanConLaPartidaYVuelvenAlCargar` | `SandboxTests.cs:428-452` | `SaveGame.cs:691` la escritura desde el vuelo, `:876` cada campo, `:923` cada campo al leer, `:1177` la aplicacion al vuelo cargado, `:869` la guarda `Any` |
| SandboxTests | `UnaPartidaVersion4_SigueAbriendoConLasCasillasApagadas` | `SandboxTests.cs:463-485` | `SaveGame.cs:511` `CurrentVersion`, `:517` `FirstSupportedVersion`, `:917-919` sin bloque devuelve `None` |
| SandboxTests | `LaFlota_EscribeLasCasillasEnTodasLasNavesYLasNuevasLasHeredan` | `SandboxTests.cs:493-535` | `VesselFleet.cs:77` el valor guardado, `:79-82` el barrido de las naves en vuelo, `:92` `Add`, `:114` `Adopt`; `Vessel.cs:1612` `Clone`; `FlightSimulator.cs:393` la delegacion a la nave |
| SandboxTests | `SinCasillas_ElVueloEsElDeSiempre` | `SandboxTests.cs:543-561` | `SandboxOptions.cs:72` `None`, `:82` `Any`; `WorldSettings.cs:103` el mundo por defecto; `Vessel.cs:85` la nave por defecto |
| SandboxTests | `ElIndicadorDelHud_LeeLasCasillasDelVuelo` | `SandboxTests.cs:574-581` | `game/Scripts/Hud.Telemetry.cs:157`; **no hay rama en `src/`**, ver N2 |

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
asercion que fallo, con el archivo de prueba final (13 casos en la suite). Las
citas de `rojo observado` van separadas por `/` y recortadas con `···` donde la
salida repite la misma entrada.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | SandboxTests | SandboxTests.ConCombustibleInfinito_ElTanqueNoBajaYElMotorSigueEncendido | `Vessel.cs:1089` el corte del drenaje | `:1089` `if (Sandbox.InfiniteFuel)` → `if (false)` | FALLO en `SandboxTests.cs:94` y `:153` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 18 (rounded from 18)` / `Actual:   17 (rounded from 16,999999999999844)` / `Con error: 2, Superado: 11` | muerde |
| 2 | SandboxTests | SandboxTests.ConCombustibleInfinito_ElTanqueNoBajaYElMotorSigueEncendido | `Vessel.cs:1091` lo que devuelve el corte | `:1091` `return required;` → `return 0.0;` | FALLO en `SandboxTests.cs:96` y `:153` | `Assert.Contains Failure: Filter not matched in collection` / `Collection: [engine_hawk#1@(0,0), tank_2x4#2@(0,2), capsule_small#3@(0,6)]` / `el motor no empujo con el tanque vacio: -8,011683105222668 m/s` / `Con error: 2, Superado: 11` | muerde |
| 3 | SandboxTests | SandboxTests.ConCombustibleInfinito_ElMotorEmpujaConElTanqueVacio | `Vessel.cs:145` `HasReachableFuel` con la casilla | `:145-146` `=> Sandbox.InfiniteFuel \|\| _parts.Any(...)` → `=> _parts.Any(...)` | FALLO en `SandboxTests.cs:152` | `Assert.True Failure` / `Expected: True` / `Actual:   False` / `Con error: 1, Superado: 12` | muerde |
| 4 | SandboxTests | SandboxTests.SinGravedad_EnElAireLaNaveNoCae | `FlightSimulator.cs:411` el corte de la gravedad | `:411` `if (Sandbox.NoGravity && !InOrbit)` → `if (false)` | FALLO en `SandboxTests.cs:193` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 0 (rounded from 0)` / `Actual:   47,948169587999999 (rounded from 47,948169588098871)` / `Con error: 1, Superado: 12` | muerde |
| 5 | SandboxTests | SandboxTests.SinGravedad_EnOrbitaLaGravedadSigueActuando | `FlightSimulator.cs:411` la excepcion `!InOrbit` | `:411` `if (Sandbox.NoGravity && !InOrbit)` → `if (Sandbox.NoGravity)` | FALLO en `SandboxTests.cs:250` | `la casilla cambio la orbita: 581715,0217190243 m de diferencia a los 600 s` / `Con error: 1, Superado: 12` | muerde |
| 6 | SandboxTests | SandboxTests.SinGravedad_EnOrbitaLaGravedadSigueActuando | `FlightSimulator.cs:381` periapsis sobre el piso | `:381` `return orbit.Periapsis > floor;` → `return orbit.Periapsis < floor;` | FALLO en `SandboxTests.cs:237` | `la prueba necesita una orbita cerrada fuera de la atmosfera` / `Con error: 1, Superado: 12` | muerde |
| 7 | SandboxTests | SandboxTests.SinGravedad_EnOrbitaLaGravedadSigueActuando | `FlightSimulator.cs:374` la conica cerrada | `:374` `if (orbit is null \|\| !orbit.IsClosed)` → `if (orbit is null)` | FALLO en `SandboxTests.cs:266` | `una trayectoria de escape conto como orbita` / `Con error: 1, Superado: 12` | muerde |
| 8 | SandboxTests | SandboxTests.SinGravedad_EnOrbitaLaGravedadSigueActuando | `FlightSimulator.cs:379` el piso de la orbita estable | `:379` `double floor = CurrentBody.Radius + (CurrentBody.Atmosphere?.Height ?? 0.0);` → `double floor = 0.0;` | FALLO en `SandboxTests.cs:278` | `una orbita que roza la atmosfera conto como orbita` / `Con error: 1, Superado: 12` | muerde |
| 9 | SandboxTests | SandboxTests.SinArrastre_LaNaveConservaLaVelocidadYElCalorSigue | `FlightSimulator.cs:662` el corte del arrastre | `:662` `if (!Sandbox.NoAtmosphericDrag && drag.Force.Magnitude > 0 &&...)` → `if (drag.Force.Magnitude > 0 &&...)` | FALLO en `SandboxTests.cs:303` | `con la casilla 771,6129042554849 m/s, sin ella 771,6129042554849 m/s` / `Con error: 1, Superado: 12` | muerde |
| 10 | SandboxTests | SandboxTests.SinArrastre_LaNaveConservaLaVelocidadYElCalorSigue | `FlightSimulator.cs:685` el calentamiento que sigue | `:685` `_vessel.ApplyHeating(equilibrium, flowAxisLocal, exposedLength, dt);` → comentario | FALLO en `SandboxTests.cs:309` | `con la casilla no se calento nada` / `Con error: 1, Superado: 12` | muerde |
| 11 | SandboxTests | SandboxTests.ConPiezasIrrompibles_ElImpactoNoRompeNiDesprende | `FlightSimulator.cs:781` el corte del dano de contacto | `:781` `if (!Sandbox.UnbreakableParts)` → `if (true)` | FALLO en `SandboxTests.cs:326` | `Assert.Equal Failure: Values differ` / `Expected: Landed` / `Actual:   Destroyed` / `Con error: 1, Superado: 12` | muerde |
| 12 | SandboxTests | SandboxTests.SinDanoPorCalor_LaPiezaSigueUnidaConLaTemperaturaAlta | `FlightSimulator.cs:732` la consulta de la pieza sobrecalentada | `:732` `Sandbox.NoHeatDamage ? null: _vessel.OverheatedPart` → `_vessel.OverheatedPart` | FALLO en `SandboxTests.cs:361` | `Assert.True Failure` / `Expected: True` / `Actual:   False` / `Con error: 1, Superado: 12` | muerde |
| 13 | SandboxTests | SandboxTests.ElRelleno_DejaLosTanquesEnLaCapacidadDeLaDefinicion | `SandboxOptions.cs:120` la guarda del tanque lleno | `:120` `if (capacity <= 0.0 \|\| part.Amount(ResourceId.Fuel) >= capacity)` → `if (capacity <= 0.0)` | FALLO en `SandboxTests.cs:411` | `Assert.Equal Failure: Values differ` / `Expected: 0` / `Actual:   1` / `Con error: 1, Superado: 12` | muerde |
| 14 | SandboxTests | SandboxTests.ElRelleno_DejaLosTanquesEnLaCapacidadDeLaDefinicion | `SandboxOptions.cs:125` la carga al rellenar | `:125` `part.SetAmount(ResourceId.Fuel, capacity);` → `capacity / 2.0` | FALLO en `SandboxTests.cs:399` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 18 (rounded from 18)` / `Actual:   9 (rounded from 9)` / `Con error: 1, Superado: 12` | muerde |
| 15 | SandboxTests | SandboxTests.ElRelleno_DejaLosTanquesEnLaCapacidadDeLaDefinicion | `SandboxOptions.cs:126` la cuenta de tanques rellenados | `:126` `filled++;` → comentario | FALLO en `SandboxTests.cs:398` | `Assert.Equal Failure: Values differ` / `Expected: 1` / `Actual:   0` / `Con error: 1, Superado: 12` | muerde |
| 16 | SandboxTests | SandboxTests.ElRelleno_DejaLosTanquesEnLaCapacidadDeLaDefinicion | `SandboxOptions.cs:131` el recalculo de la masa | `:131` `if (filled > 0)` → `if (false)` | FALLO en `SandboxTests.cs:405` | `el relleno no recalculo el centro de masa: se movio 0 m` / `Con error: 1, Superado: 12` | muerde |
| 17 | SandboxTests | SandboxTests.ElRelleno_DejaLosTanquesEnLaCapacidadDeLaDefinicion | `SandboxOptions.cs:113` la guarda de pieza unida | `:113` `if (!part.Attached)` → `if (false)` | FALLO en `SandboxTests.cs:418` | `Assert.Equal Failure: Values differ` / `Expected: 0` / `Actual:   1` / `Con error: 1, Superado: 12` | muerde |
| 18 | SandboxTests | SandboxTests.SinCasillas_ElVueloEsElDeSiempre | `SandboxOptions.cs:82` la disyuncion de `Any` | `:82` `Any => InfiniteFuel \|\| NoGravity \|\| NoAtmosphericDrag \|\| UnbreakableParts \|\| NoHeatDamage` → `Any => InfiniteFuel` | FALLO en `SandboxTests.cs:552` | `Assert.True Failure` / `Expected: True` / `Actual:   False` / `Con error: 1, Superado: 12` | muerde |
| 19 | SandboxTests | SandboxTests.SinCasillas_ElVueloEsElDeSiempre | `SandboxOptions.cs:72` `None` | `:72` `public static SandboxOptions None { get; } = default;` → `= new SandboxOptions(NoGravity: true);` | FALLO en `SandboxTests.cs:546`, `:480`, `:451`, `:341`, `:199` y `:176` | `Assert.False Failure` / `Expected: False` / `Actual:   True` / `Assert.DoesNotContain Failure: Sub-string found` / `Expected: Destroyed` / `Actual:   Physics` / `sin la casilla la nave no cayo: 0 m/s` / `Con error: 6, Superado: 7` | muerde |
| 20 | SandboxTests | SandboxTests.LasCasillas_ViajanConLaPartidaYVuelvenAlCargar | `SaveGame.cs:691` la escritura desde el vuelo | `:691` `Sandbox = SandboxOf(simulator.Sandbox),` → `Sandbox = null,` | FALLO en `SandboxTests.cs:437` | `Assert.Contains Failure: Sub-string not found` / `String:    "{\r\n  "Version": 5,\r\n  "Time": 0,\r\n  "Body"···` / `Not found: ""Sandbox""` / `Con error: 1, Superado: 12` | muerde |
| 21 | SandboxTests | SandboxTests.UnaPartidaVersion4_SigueAbriendoConLasCasillasApagadas | `SaveGame.cs:919` sin bloque devuelve `None` | `:919` `return SandboxOptions.None;` → `return new SandboxOptions(NoGravity: true);` | FALLO en `SandboxTests.cs:479` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { InfiniteFuel = False, NoGravity = False, ··· Any = False }` / `Actual:   SandboxOptions { InfiniteFuel = False, NoGravity = True, ··· Any = True }` / `Con error: 1, Superado: 12` | muerde |
| 22 | SandboxTests | SandboxTests.LasCasillas_ViajanConLaPartidaYVuelvenAlCargar | `SaveGame.cs:923` la lectura de cada campo | `:923` `InfiniteFuel: sandbox.InfiniteFuel,` → `InfiniteFuel: false,` | FALLO en `SandboxTests.cs:440` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { InfiniteFuel = True, ··· NoHeatDamage = True, Any = True }` / `Actual:   SandboxOptions { InfiniteFuel = False, ··· NoHeatDamage = True, Any = True }` / `Con error: 1, Superado: 12` | muerde |
| 23 | SandboxTests | SandboxTests.LasCasillas_ViajanConLaPartidaYVuelvenAlCargar | `SaveGame.cs:876` la escritura de cada campo | `:876` `InfiniteFuel = options.InfiniteFuel,` → `InfiniteFuel = false,` | FALLO en `SandboxTests.cs:440` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { InfiniteFuel = True, ··· Any = True }` / `Actual:   SandboxOptions { InfiniteFuel = False, ··· Any = True }` / `Con error: 1, Superado: 12` | muerde |
| 24 | SandboxTests | SandboxTests.UnaPartidaVersion4_SigueAbriendoConLasCasillasApagadas | `SaveGame.cs:511` `CurrentVersion` | `:511` `public const int CurrentVersion = 5;` → `= 4;` | FALLO en `SandboxTests.cs:475` | `Assert.Equal Failure: Values differ` / `Expected: 5` / `Actual:   4` / `Con error: 1, Superado: 12` | muerde |
| 25 | SandboxTests | SandboxTests.UnaPartidaVersion4_SigueAbriendoConLasCasillasApagadas | `SaveGame.cs:517` `FirstSupportedVersion` | `:517` `public const int FirstSupportedVersion = 1;` → `= 2;` | FALLO en `SandboxTests.cs:476` | `Assert.Equal Failure: Values differ` / `Expected: 1` / `Actual:   2` / `Con error: 1, Superado: 12` | muerde |
| 26 | SandboxTests | SandboxTests.LasCasillas_ViajanConLaPartidaYVuelvenAlCargar | `SaveGame.cs:869` la guarda `Any` del bloque | `:869` `if (!options.Any)` → `if (false)` | FALLO en `SandboxTests.cs:451` | `Assert.DoesNotContain Failure: Sub-string found` / `String: ···"rrainSeed": 0,\r\n    "Sandbox": {\r\n      ""···` / `Con error: 1, Superado: 12` | muerde |
| 27 | SandboxTests | SandboxTests.LaFlota_EscribeLasCasillasEnTodasLasNavesYLasNuevasLasHeredan | `VesselFleet.cs:79-82` el barrido de las naves en vuelo | `:79-82` `foreach (...) { _sandbox.ApplyTo(simulator); }` → comentario | FALLO en `SandboxTests.cs:508` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { NoGravity = True, UnbreakableParts = True, Any = True }` / `Actual:   SandboxOptions { NoGravity = False, UnbreakableParts = False, Any = False }` / `Con error: 1, Superado: 12` | muerde |
| 28 | SandboxTests | SandboxTests.LaFlota_EscribeLasCasillasEnTodasLasNavesYLasNuevasLasHeredan | `VesselFleet.cs:92` `Add` | `:92` `_sandbox.ApplyTo(simulator);` → comentario | FALLO en `SandboxTests.cs:514` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { NoGravity = True, ··· Any = True }` / `Actual:   SandboxOptions { NoGravity = False, ··· Any = False }` / `Con error: 1, Superado: 12` | muerde |
| 29 | SandboxTests | SandboxTests.LaFlota_EscribeLasCasillasEnTodasLasNavesYLasNuevasLasHeredan | `VesselFleet.cs:77` el valor guardado | `:77` `_sandbox = value;` → comentario | FALLO en `SandboxTests.cs:508` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { NoGravity = True, ··· Any = True }` / `Actual:   SandboxOptions { NoGravity = False, ··· Any = False }` / `Con error: 1, Superado: 12` | muerde |
| 30 | SandboxTests | SandboxTests.LaFlota_EscribeLasCasillasEnTodasLasNavesYLasNuevasLasHeredan | `VesselFleet.cs:114` `Adopt` | `:114` `_sandbox.ApplyTo(simulator);` → comentario | FALLO en `SandboxTests.cs:525` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { NoGravity = True, UnbreakableParts = True, Any = True }` / `Actual:   SandboxOptions { NoGravity = False, UnbreakableParts = False, Any = False }` / `Con error: 1, Superado: 12` | muerde |
| 31 | SandboxTests | SandboxTests.LaFlota_EscribeLasCasillasEnTodasLasNavesYLasNuevasLasHeredan | `Vessel.cs:1612` la copia de la nave | `:1612` `Sandbox = Sandbox,` → `Sandbox = SandboxOptions.None,` | FALLO en `SandboxTests.cs:529` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { NoGravity = True, UnbreakableParts = True, Any = True }` / `Actual:   SandboxOptions { NoGravity = False, UnbreakableParts = False, Any = False }` / `Con error: 1, Superado: 12` | muerde |
| 32 | SandboxTests | SandboxTests.SinCasillas_ElVueloEsElDeSiempre | `WorldSettings.cs:103` el mundo por defecto | `:103` `= SandboxOptions.None;` → `= new SandboxOptions(NoGravity: true);` | FALLO en `SandboxTests.cs:545` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { NoGravity = False, ··· Any = False }` / `Actual:   SandboxOptions { NoGravity = True, ··· Any = True }` / `Con error: 1, Superado: 12` | muerde |
| 33 | SandboxTests | SandboxTests.SinCasillas_ElVueloEsElDeSiempre | `Vessel.cs:85` la nave por defecto | `:85` `= SandboxOptions.None;` → `= new SandboxOptions(NoGravity: true);` | FALLO en `SandboxTests.cs:559`, `:451`, `:341`, `:199` y `:176` | `Assert.Equal Failure: Values differ` / `Expected: SandboxOptions { NoGravity = False, ··· Any = False }` / `Actual:   SandboxOptions { NoGravity = True, ··· Any = True }` / `sin la casilla la nave no cayo: 0 m/s` / `Con error: 5, Superado: 8` | muerde |
| 34 | SandboxTests | SandboxTests.LaFlota_EscribeLasCasillasEnTodasLasNavesYLasNuevasLasHeredan | `FlightSimulator.cs:393` la delegacion a la nave | `:393` `get => _vessel.Sandbox;` → `get => SandboxOptions.None;` | FALLO en `SandboxTests.cs:193`, `:303`, `:326`, `:361`, `:437` y `:508` | `Assert.True Failure` / `Expected: True` / `Actual:   False` / `Not found: ""Sandbox""` / `Expected: Landed` / `Actual:   Destroyed` / `Con error: 6, Superado: 7` | muerde |

## Las aserciones que cerraron huecos

Ocho ramas dejaron la suite en verde en la primera pasada. Todas se cerraron con
asercion y se volvieron a mutar hasta el rojo.

| # | rama | asercion agregada | por que no caia |
|---|---|---|---|
| 16 | `SandboxOptions.cs:131` el recalculo de la masa | `SandboxTests.cs:405-408` `Assert.True((sim.Vessel.CenterOfMass - centerBefore).Magnitude > 0.0,...)`, con `centerBefore` tomado en `:394` | `FuelMass` sale de las piezas y no de `RecalculateMassProperties`: la masa subia sin recalcular y la prueba no miraba el estado derivado. Con `if (false)`: `Correctas! - Con error: 0, Superado: 13` |
| 18 | `SandboxOptions.cs:82` la disyuncion de `Any` | `SandboxTests.cs:551-555` las cinco casillas, una por una | la asercion del 536 era `Assert.True(new SandboxOptions(InfiniteFuel: true).Any)`: con `Any => InfiniteFuel` seguia verde. Las otras cuatro casillas no se nombraban en ninguna prueba. Con `Any => InfiniteFuel`: `Correctas! - Con error: 0, Superado: 13` |
| 26 | `SaveGame.cs:869` la guarda `Any` del bloque | `SandboxTests.cs:448-451` captura un vuelo sin casillas y afirma que el JSON no trae el bloque | el `DoesNotContain` del 536 se hacia sobre un `save.World.Sandbox = null` puesto a mano, que no pasa por `SandboxOf`. Ninguna prueba guardaba una partida sin trucos. Con `if (false)`: `Correctas! - Con error: 0, Superado: 13` |
| 30 | `VesselFleet.cs:114` `Adopt` | `SandboxTests.cs:518-525` incorpora un simulador con `Adopt` y afirma que hereda | la prueba solo usaba `Add`; `Adopt` es el camino con el que la escena carga una partida. Con la linea comentada: `Correctas! - Con error: 0, Superado: 13` |
| 31 | `Vessel.cs:1612` la copia de la nave | `SandboxTests.cs:529` `Assert.Equal(chosen, adopted.Vessel.Clone.Sandbox)` | ninguna de las 13 pruebas clonaba una nave. Con `Sandbox = SandboxOptions.None,`: `Correctas! - Con error: 0, Superado: 13` |
| 7 | `FlightSimulator.cs:374` la conica cerrada | `SandboxTests.cs:259-266` un vuelo a 1,5 veces la velocidad circular, que es hiperbolico | la unica orbita de la prueba era circular y cerrada, asi que quitar `!orbit.IsClosed` no cambiaba nada. Con `if (orbit is null)`: `Correctas! - Con error: 0, Superado: 13` |
| 8 | `FlightSimulator.cs:379` el piso de la orbita estable | `SandboxTests.cs:268-278` una orbita circular a 5 km sobre el cuerpo con atmosfera de 30 km | el cuerpo con atmosfera se usaba solo para el arrastre y la orbita de prueba estaba en el vacio, donde el piso es el radio y cualquier periapsis lo supera. Con `double floor = 0.0;`: `Correctas! - Con error: 0, Superado: 13` |
| 17 | `SandboxOptions.cs:113` la guarda de pieza unida | `SandboxTests.cs:415-419` desprende el tanque y afirma que el relleno no lo cuenta ni lo llena | todas las piezas del fixture estaban unidas. Con `if (false)`: `Correctas! - Con error: 0, Superado: 13` |

La asercion 17 se agrego **despues** de la de tanque lleno a proposito: en la
primera version quedo antes, el tanque ya no estaba unido cuando corria la
asercion de `:411`, y la mutacion de `:120` quedo tapada (`Correctas! - Con
error: 0, Superado: 13`). Reordenada, las dos muerden por separado.

## Equivalentes por dominio

Ninguna. Las 34 mutaciones de la tabla voltean la suite; las unicas que quedaron
verdes fueron las ocho ramas de arriba, y se cerraron con asercion porque el
dominio no las iguala: cada una es observable con un fixture distinto.

## Ramas y archivos que esta unidad no muto

| # | rama o archivo | mutacion que la voltearia | que se observo | por que no se aplico |
|---|---|---|---|---|
| N1 | `SandboxOptions.cs:91` la guarda de argumento nulo de `ApplyTo` | `ArgumentNullException.ThrowIfNull(simulator);` → comentario | no se ejecuto | ninguna de las 13 pruebas pasa `null`; la guarda no es la regla de la casilla y `ApplyTo` se ejerce por la flota (filas 27 a 30) |
| N2 | `game/Scripts/Hud.Telemetry.cs:157` la linea del indicador | reemplazar `Sim.Sandbox.Any` por una lista paralela | no se ejecuto | `game/` esta fuera de la superficie de esta unidad (hay tres unidades trabajando ahi); la prueba 13 lee ese archivo en tiempo de corrida, asi que la fila queda para una unidad que pueda escribir ahi. **Es el unico de los 13 casos sin fila en esta tabla** |
| N3 | `SaveGame.cs:917` la guarda de bloque ausente | `if (sandbox is null)` → `if (false)` | no se ejecuto | el efecto es una `NullReferenceException` sobre un campo del bloque nulo, no un valor observable; el borde que importa -sin bloque = cinco apagadas- lo cubre la fila 21 desde `:919` |

## Lo que estas pruebas no cubren

- **El panel del HUD** (N2): la prueba lee el archivo, pero mutarlo exige
  escribir en `game/`.
- **El borde exacto** de la periapsis igual al piso (`FlightSimulator.cs:381`):
  la fila 6 fija la direccion de la comparacion, pero no el caso en que
  `Periapsis == floor`. Ninguna prueba construye esa igualdad.
- **`Refill` con `required <= 0`** no existe: el boton no pide cantidad, y
  `SandboxOptions.cs:120` se prueba desde la capacidad.
- **Las tres casillas que la referencia declara sin destino** (`noBurnMarks`,
  `infiniteBuildArea`, `el recorte de solapes`) y `infiniteOxygen`: no existen en
  `SandboxOptions` por decision del 536, asi que no hay rama que mutar.

## Evidencia literal

Linea base antes de tocar nada, y cierre:

`text
dotnet test <repo>-worktrees\ors-filas-sandbox\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build   (antes)
  Correctas! - Con error:     0, Superado:  1063, Omitido:     0, Total:  1063, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1   (antes)
   suites con auditoria: 126 / 127
   suites sin auditoria: 1
   pruebas auditadas: 375 de 1063 (35,3 %)
== Huecos abiertos (0)
== Suites sin auditoria (1), orden alfabetico
     1. SandboxTests (13)
`

`text
dotnet build Ors.slnx -t:Rebuild   (al cerrar)
    1 Advertencia(s)
    0 Errores
dotnet test <repo>-worktrees\ors-filas-sandbox\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:  1063, Omitido:     0, Total:  1063, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
`

`text
pwsh tools/cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 62
   tablas de auditoria: 66
   tablas ignoradas (no son de auditoria): 45
   suites con auditoria: 127 / 127
   suites sin auditoria: 0
   pruebas auditadas: 387 de 1063 (36,4 %)
   veredictos (filas): muerde 615 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   387 auditadas + 676 en suites auditadas sin auditar + 0 en suites sin auditar = 1063   [OK]
== Suites sin auditoria (0), orden alfabetico
== Filas no resueltas: 13
== Filas sin prueba concreta (no cuentan): 36
`

Las **13 filas no resueltas** y las **36 filas sin prueba concreta** son las
mismas de antes (`PRUEBAS-DIENTES-ANILLO.md:44`, `PRUEBAS-DIENTES-BANDA.md:33`);
ninguna es de este archivo. Las tres tablas de este informe que no son de
auditoria (inventario, aserciones y ramas no mutadas) quedan en `tablas
ignoradas`: 45 en total, tres mas que las 42 del informe de los eventos de
vuelo.

Las 74 corridas de la suite filtrada dejaron 74 en rojo. Cada aplicacion se
revertio copiando el archivo leido antes de mutar: **74 restauraciones, 74
SHA-256 identicos al de linea base.**

## `src/` identico

`text
src, 105 archivos.cs, SHA-256 agregado antes de la primera mutacion: 10934E2F2735B6681AD4C8D460599E7636B96CA727059A79091D3BC5B96C8E99
src, 105 archivos.cs, SHA-256 agregado al cerrar:                    10934E2F2735B6681AD4C8D460599E7636B96CA727059A79091D3BC5B96C8E99
Vessel.cs antes y despues:            B1D6FF0D641E1956FBC3571AA8EEB3198DD5E9E1B33CB7E48B03C6D95ADAEC0B
FlightSimulator.cs antes y despues:   AB24EAA53F92AE80B74D2BF495A203450BB890B0DDC1DCBC70B59C63908EF0FB
SandboxOptions.cs antes y despues:    8DFC1E51639E613C76337EC83D3AC56410048F5A2C537D9AE1973C641345AB34
SaveGame.cs antes y despues:          BD7B2A59AFBF5B4F95DC4C20703DCC00B2DB0DE92D62C963B153A28FA06C4150
VesselFleet.cs antes y despues:       5ECF7CA8927D96D2A1CB8C16A0F6C260FC6BAEE15AAB9D40F8C5C8BA93871E7B
WorldSettings.cs antes y despues:     E2F8A2E1694EEE22F718314DC4E5619977DD0DA1F822E5730E48070F1D701FC3
SandboxTests.cs al cerrar:            B06D0AE3EF2FCF26F315C7F9CC4BFC14BC2991BFA41B4DE07303D35B9EA8CE1F
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`).

## Key Learnings

- Una mutacion que queda verde no siempre es un hueco de la prueba: `Clone`
  quedo verde porque ninguna de las 13 pruebas copiaba una nave, y el cierre
  costo una linea. La sonda se corre igual, aunque no parezca del sujeto.
- Agregar una asercion **puede tapar otra**: la de pieza desprendida, puesta
  antes de la de tanque lleno, dejo verde la mutacion de `:120` porque el tanque
  ya no estaba unido. El orden de las aserciones dentro de una prueba es parte
  de la cobertura.
- El borde de una excepcion se mide desde los dos lados: `NoGravity` con
  `!InOrbit` necesito una conica abierta y una orbita que roza el aire para que
  `:374` y `:379` cayeran, y sin esos dos fixtures las dos ramas eran invisibles.
