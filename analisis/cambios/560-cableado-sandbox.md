# 560 — el cableado del sandbox tiene sonda y su comentario dice la verdad

## Fragmentos

`text
archivo: PRUEBAS.md
donde: fila de `--pause-test` en la tabla de banderas (PRUEBAS.md:322), después de `PAUSATEST 8 en=`
antes:...`PAUSATEST 8 es=`, `PAUSATEST 8 esperado=`, `PAUSATEST 8 en=`, y el cierre `PAUSATEST OK`/`PAUSATEST FALLIDO`
despues:...`PAUSATEST 8 es=`, `PAUSATEST 8 esperado=`, `PAUSATEST 8 en=`, `PAUSATEST 9 sandbox_vuelo abre=<bool> partida=<bool> sim=<bool> caida=<n>/<n>/<n> m/s entera=<bool> tanques=<n> lleno=<bool> aviso=<bool> ok=<bool>`, `PAUSATEST 9 aviso="<texto>" esperado="<texto>"`, y el cierre `PAUSATEST OK`/`PAUSATEST FALLIDO`
comando: godot --headless --path game -- --pause-test
estado: consumido (ítem 571, 1/12/2026); las dos líneas `PAUSATEST 9` quedaron en `PRUEBAS.md:324`, después de `PAUSATEST 8 en=`
`

Sin cifra nueva: la escena sigue siendo la misma y no cambia ningún conteo de
pruebas (1073) ni de escenas (27).

## El camino completo, eslabón por eslabón

| # | archivo:línea | qué hace |
|---|---|---|
| 1 | `PauseMenu.cs:83` | el botón `pause.sandbox` dispara `SandboxRequested` |
| 2 | `Main.cs:310` | `_Ready` llama a `InstallSandboxScreen` |
| 3 | `Main.cs:1356` | `_pause.SandboxRequested += OpenSandbox` |
| 4 | `Main.cs:1366-1370` | `OpenSandbox`: cierra la pausa y abre el panel con `_world.Sandbox` |
| 5 | `SandboxPanel.cs:164-175` | `Open` marca las cinco casillas con `SetPressedNoSignal` |
| 6 | `SandboxPanel.cs:100` | `box.Toggled += _ => Changed?.Invoke(Current)` |
| 7 | `Main.cs:1357` | `_sandboxPanel.Changed += ApplySandbox` |
| 8 | `Main.cs:1389-1393` | `ApplySandbox`: `_world = _world with { Sandbox }` y `ApplyFlightProfile` |
| 9 | `Main.cs:681` (o `:676`) | el perfil escribe `fleet.Sandbox = sandbox`; sin flota, `sandbox.ApplyTo(sim)` |
| 10 | `VesselFleet.cs:72-84` | el setter aplica a todos los simuladores (`:81`) |
| 11 | `SandboxOptions.cs:89-94` | `simulator.Sandbox = this` |
| 12 | `FlightSimulator.cs:394-398`, `Vessel.cs:85` | el estado vive en la nave y el simulador lo reenvía |
| 13 | `FlightSimulator.cs:414` | `Sandbox.NoGravity && !InOrbit` → `GravityAt` devuelve cero |
| 14 | `SandboxPanel.cs:113` | el botón de relleno dispara `RefillRequested` |
| 15 | `Main.cs:1358` | `_sandboxPanel.RefillRequested += RefillTanks` |
| 16 | `Main.cs:1400-1408` | `RefillTanks` → `SandboxOptions.Refill(_sim.Vessel)` (`SandboxOptions.cs:105-137`) |
| 17 | `SaveGame.cs:691` / `:1177` | el disco lo escribe `F5` y lo lee `F9`; no hay otro escritor |

## Qué cambió y por qué

`--pause-test` armaba un `SandboxPanel` suelto y disparaba la señal del menú
contra un sumidero: medía la pantalla, no la puerta. Cambiar `ApplySandbox` o
`RefillTanks` dejaba la escena verde (hallazgo 3 de `REVISION-553.md`).

Las cuatro conexiones de `_Ready` pasaron a `Main.InstallSandboxScreen`
(`Main.cs:1350-1360`), que `_Ready` llama en `:310` y la prueba llama también.
La prueba (`SelfTest.Pause.cs:320-445`) arma un `Main` fuera del árbol —como
`CheckSceneFieldsReachArguments`—, le instala el mundo, la flota, el simulador,
el HUD y el panel, aprieta los nodos reales del menú y del panel y mide **el
vuelo**: la velocidad que la nave gana en medio segundo de caída libre desde el
reposo (`SpeedGainedInFall`, `:447-462`). Con `Sin gravedad` encendida es cero y
la nave no cae; apagada vuelve a caer.

El comentario de `SandboxPanel.cs` decía «cada casilla guarda en el acto» y citaba
`WorldReference.SaveWorldSettings`: el archivo solo lo toca `F5`
(hallazgo 4). Ahora dice que la casilla se aplica al vuelo **en memoria** y que
se guarda con `F5`, que es lo que ocurre; el mismo párrafo se agregó a
`Main.ApplySandbox` (`:1380-1387`). No se cambió el comportamiento: guardar en el
acto sería una decisión de producto y el aviso de la pantalla
(`sandbox.hint` = «Se guardan con la partida.») ya describe lo que hay.

## Rojo

Se quita `_sandboxPanel.Changed += ApplySandbox` de `InstallSandboxScreen`, la
casilla deja de llegar al vuelo y la prueba cae aunque el panel siga mostrando
lo mismo:

`text
PAUSATEST 9 sandbox_vuelo abre=True partida=True sim=False caida=2,823/2,822950/2,823 m/s entera=False tanques=1 lleno=True aviso=True ok=False
PAUSATEST 9 aviso="Tanques rellenados: 1" esperado="Tanques rellenados: 1"
PAUSATEST FALLIDO
codigo=1
`

## Verde

Con el cableado completo:

`text
PAUSATEST 9 sandbox_vuelo abre=True partida=True sim=True caida=2,823/0,000000/2,823 m/s entera=True tanques=1 lleno=True aviso=True ok=True
PAUSATEST 9 aviso="Tanques rellenados: 1" esperado="Tanques rellenados: 1"
PAUSATEST OK
codigo=0
`

`caida=` son las tres mediciones: sin la casilla, con la casilla y después de
apagarla. `0,000000` es la casilla encendida: la gravedad del paso vale cero y
la nave no gana velocidad. `entera=True` compara el struct completo
(`Sin arrastre atmosférico` sigue puesta): la casilla que se tocó viaja con las
demás y no sola.

## Mutación

Se quita `ApplyFlightProfile(...)` de `ApplySandbox` —la casilla actualiza el
mundo en memoria pero no llega nunca al `Sim`— y se recompila con `-t:Rebuild`:

`text
PAUSATEST 9 sandbox_vuelo abre=True partida=True sim=False caida=2,823/2,822950/2,823 m/s entera=False tanques=1 lleno=True aviso=True ok=False
PAUSATEST FALLIDO
codigo=1
`

Restituido con `-t:Rebuild`; el verde de abajo es de la restitución.

## Cierre

`text
Correctas! - Con error:     0, Superado:  1073, Omitido:     0, Total:  1073, Duración: 3 s - Ors.Core.Tests.dll (net8.0)
PAUSATEST OK codigo=0
MIXEDTEST OK codigo=0
SAVETEST OK codigo=0
[verde] verificacion COMPLETA en verde: build, suite y 27 verificaciones de escena.
Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll -> True
`

## Límite

La prueba mide el cableado, no el alta del cableado: si `_Ready` dejara de llamar
a `InstallSandboxScreen`, la escena seguiría verde porque la prueba arma su propio
`Main`. Ese único llamador (`Main.cs:310`) no tiene sonda porque medirlo pide
instanciar la escena de vuelo completa, y su `AudioSystem` deja una fuga de
recursos en headless que `tools/verify.ps1` cuenta como fallo
(`SelfTest.Pause.cs:55-59`).
