# Revision independiente de la tanda 536-551 (item 553, ciclo C11)

Novena pasada de contexto fresco sobre `feat/revision-553`. Alcance: el diff
`c8d1061..4193c36` —del cierre del 535 a la apertura del 553— y los archivos
vivos. El 535 cubrio hasta su propia tanda; esta pasada mira lo que entro
despues: 536 (sandbox), 537 (bitacora con tope), 539/542 (relevo: pilotos y
plan), 540 (hub de carrera), 544 (rotulo y paleta), 546/548 (cifras vivas),
547/549 (censo de C04) y 551 (filas de la tabla).

**Fuera de esta pasada:** lo que el 543 tiene en vuelo —`Localization.cs`,
`Hud*.cs`, `Menu.cs`, `PauseMenu.cs`, `SelfTest.Hud.cs`— y la ventana del 550.
Aunque el diff toca esos archivos por 536/537/540/544, no se revisa su estado
actual porque el 543 los va a reescribir. Tambien quedan abiertas, ya con fila
en `TODO.md`, el 545 (filas de `SandboxTests` en el indice de mutacion) y el 552
(filas de `--save-test`/`--fleet-test`): no se reabren.

Verificacion: `dotnet test <repo>-worktrees\ors-revision-553\tests\Ors.Core.Tests\Ors.Core.Tests.csproj`
devuelve `Con error: 0, Superado: 1063, Total: 1063`. No se ejecuto Godot.

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 1 |
| `deuda` | 5 |
| `cita` | 3 |
| **total** | **9** |

## Hallazgos

| # | gravedad | archivo:linea | hallazgo | por que |
|---|---|---|---|---|
| 1 | `defecto` | `SelfTest.Pause.cs:216` frente a `:209` y `:211`; `tools/verify.ps1:524` | **El cierre del sandbox imprime FALLIDO y la puerta lo cuenta verde.** El 536 agrego `bool sandboxOk = RunSandboxPanelCase(...)` en `:209` y el mensaje `ok && sandboxOk ? "PAUSATEST OK": "PAUSATEST FALLIDO"` en `:211`, pero `:216` sigue devolviendo `ok ? 0: 1`. | `Get-EstadoCorrida` decide `OK` con `Codigo -eq 0` (`verify.ps1:524`); el texto de `:211` solo alimenta `Detalle` (`:527`). Un fallo del caso sandbox no cambia el codigo de salida: `--pause-test` cierra en verde con la linea diciendo FALLIDO. |
| 2 | `deuda` | `SelfTest.Pause.cs:331-333`, `:366` | **El margen del sandbox se imprime pero no se exige.** El caso calcula `columnMargin` y lo publica en la linea `PAUSATEST 8`, pero `fits` solo llama a `InsideScreen`; no hay `columnMargin >= 8`. | Las otras pantallas si ponen piso: `SelfTest.Hub.cs:225` exige `margin >= HubRequiredMargin` (8) y `SelfTest.Screens.cs:382-384` exige `columnMargin >= requiredMargin`. Con el sandbox, una columna pegada al borde sigue en `entra=True`. |
| 3 | `deuda` | `Main.cs:302`, `:311`, `:1331-1334`, `:1348-1351`, `:1359-1366`; `SandboxPanel.cs:188` frente a `Main.cs:959-963` | **El cableado pantalla-juego no tiene sonda.** `--pause-test` arma un `SandboxPanel` suelto (`SelfTest.Pause.cs:280-373`) y dispara la senal del menu (`:288-293`), pero nunca pasa por `OpenSandbox`, `ApplySandbox` ni `RefillTanks`. | `SandboxPanel.ToggleOnKey` (`:188`) solo lo llama la prueba (`SelfTest.Pause.cs:326-327`); el juego cierra con su propio `IsOpen && Escape` (`Main.cs:959-963`). Cambiar `ApplySandbox` (que deberia escribir `_world` y la flota) o `RefillTanks` deja la escena verde: la prueba mide la pantalla, no la puerta. |
| 4 | `deuda` | `SandboxPanel.cs:15-16`, `:95-97`; `Main.cs:1348-1351` | **El comentario promete guardado instantaneo y el codigo no escribe archivo.** Dice "cada casilla guarda en el acto" y cita `SandboxSettings.OnToggle -> SaveWorldSettings`; `ApplySandbox` solo hace `_world = _world with { Sandbox = sandbox }` y aplica a la flota. | El estado llega al disco unicamente con `F5`: `SaveGameService.Capture` lo lee de `simulator.Sandbox` (`SaveGame.cs:691`). El texto de la tabla `sandbox.hint` dice "Se guardan con la partida", que es lo que ocurre; el comentario del codigo es el que miente. Encender un truco y salir sin guardar lo pierde. |
| 5 | `deuda` | `tests/Ors.Core.Tests/SandboxTests.cs:501-508` | **El indicador del HUD se mide leyendo la fuente, no el comportamiento.** `ElIndicadorDelHud_LeeLasCasillasDelVuelo` afirma que aparecen las subcadenas `"Sim.Sandbox.Any"` y `"SandboxFlags.ActiveNames(Sim.Sandbox)"` en `Hud.Telemetry.cs`. | Un comentario que contenga esas cadenas, o una linea calculada y no dibujada, deja la prueba verde. No mide que el HUD oculte la linea con las cinco apagadas ni que nombre la casilla encendida; la sonda real del texto vive en `--hud-test`, que el 543 tiene en vuelo. |
| 6 | `deuda` | `SelfTest.Hub.cs:69-71`, `:172-178`, `:253-275`; `GameFlow.cs:63`, `:70`, `:77` | **La prueba del hub escribe y borra archivos reales del jugador.** Siembra `carrera.json`, `mejoras.json` y `desafios.json` en `OS.GetUserDataDir`, los borra en el caso "sin carrera" y los restaura en el `finally`. | La restauracion no corre si `verify.ps1` mata la escena al vencer `$limiteSegundos` (`tools/verify.ps1:97`, `:604-606`): un timeout entre las dos salidas deja la carrera borrada o con los datos sembrados. Las pruebas de `--save-test` usan un directorio temporal (`SelfTest.Save.cs:742-745`); esta no. |
| 7 | `cita` | `SelfTest.Pause.cs:13-14`, `:69` frente a `:16-25` | **El conteo de textos quedo en el estado previo al sandbox.** `PauseKeys` tiene siete entradas y `TextsOf` compara siete textos; los comentarios dicen "el titulo y despues los cinco botones" y "Las seis etiquetas". | `PauseMenu.cs:115` ya dice "seis botones". El numero no cambia el comportamiento, pero describe mal el contrato que la prueba afirma. |
| 8 | `cita` | `analisis/cambios/536-sandbox.md:27`; `analisis/cambios/542-plan-relevo.md:26`; `SelfTest.Fleet.cs:655`, `:925` | **Los fragmentos numeran mal las lineas del relevo.** El 536 propone `FLEETTEST 5e sandbox`, pero la escena imprime `5f sandbox`; el 542 propone `FLEETTEST 5f plan`, pero imprime `5g plan`. | Aplicados en una pasada, el `despues` del 542 (que incluye `5e piloto`) pisa la linea del sandbox, y `5e` queda dos veces. La tabla viva (`PRUEBAS.md:343`) ya trae `5f sandbox`; el fragmento que la justifica es el que esta corrido. |
| 9 | `cita` | `analisis/cambios/537-bitacora-tope.md:16`, `:24`; `540-hub.md:5`, `:31`, `:39`, `:47`; `544-rotulo-paleta.md:9`, `:15` | **Los `donde:` de los fragmentos envejecieron con la tanda.** La fila de `--hud-test` esta en `PRUEBAS.md:336`, no en 330; el parrafo del conteo arranca en `:510`, no en 502; README tiene la linea en 132, no 131; el parrafo de banderas esta en `PRUEBAS.md:352`, no en 345-348; la fila de cifras esta en 592, no 572; `--menu-test` esta en 321, no 316; `--editor-test` en 324, no 318. | El `archivo:` y el `antes` siguen siendo el contrato del aplicador, pero el numero de linea ya no ubica el bloque; quien lo lea para verificarlo cae en otra fila. |

## Veredicto por item

| item | veredicto |
|---|---|
| 536 | **incompleto**: el sandbox funciona en el nucleo y persiste v5, pero su cierre de escena no gatea (#1) y la pantalla no tiene sonda del cableado (#3, #4). Deuda #2 y #5; citas #7 y #8 |
| 537 | cumplido en el arbol: el conteo vivo es 51 impresiones / 30 familias, y `Hud.Log.cs`/`Hud.cs` quedan fuera por el 543. Cita #9 en el `donde:` del fragmento |
| 539 | cumplido: `FLEETTEST 5e piloto` mide las tres armas y `Main.Piloting`; cita #8 en el fragmento del 536 |
| 540 | cumplido en lectura: `HUBTEST` compara los archivos sembrados, no los escribe, y deshabilita "Reanudar" sin partida. Deuda #6; cita #9 |
| 542 | cumplido: `FLEETTEST 5g plan` mide nodo, transferencia y prediccion, y la vuelta con `C` no los recupera. Cita #8 |
| 544 | cumplido: `MENUTEST ajustes_video` y `EDITORTEST medidas_pantalla` tienen fila viva (`PRUEBAS.md:321`, `:324`) y miden el defecto V3/V4. Cita #9 |
| 546/548 | cifras verificadas: 1063/127 (`PRUEBAS.md:23`), 27 escenas (`-ListarEscenas`), 29 coincidencias / 28 banderas, y `AUDITORIAS-POR-MUTACION.md` en 375/1063 |
| 547/549 | anclas vivas verificadas: `Hub.cs:21`, `Main.cs:668`, `Main.cs:1334`, `FlightSimulator.cs:781`; no se reabre |
| 551 | la fila viva de `--fleet-test` trae `5f sandbox` pero le faltan `5e` y `5g`; el 552 ya lo tiene abierto |

## Ya documentado, no reabierto

- La bitacora sin eventos medidos y el marcador `{0}` del acople: `REVISION-525.md:25`, `:31`.
- Los eventos del nucleo sin tope: `REVISION-525.md:30`.
- `MapLabels` sin lector y el dibujo del mapa no medido: `REVISION-525.md:32`, `:24`.
- El podado de `_logs` sin sonda y el ancla del mapa medida contra su constante: `REVISION-535.md:27`, `:21`.
- `SandboxTests` sin fila en el indice de mutacion (545) y las filas de `--save-test`/`--fleet-test` (552): abiertos en `TODO.md`.
- La ventana del 550 y las cadenas en castellano del hub (V13, 543): fuera de esta pasada.

## Limites

- Sin Godot: no hay rojo ni verde observado de `--pause-test`, `--fleet-test`
  ni `--hub-test`. El #1 sale de leer el retorno de `RunPauseTest` y de
  `Get-EstadoCorrida`, no de una corrida.
- El conteo 51/30 de `--hud-test` se verifico con `Select-String` de lectura
  sobre `SelfTest.Hud.cs`; coincide con el fragmento del 537 y con
  `PRUEBAS.md:515-520`.
- No se creo ni modifico otro archivo que este informe.

## Key Learnings

- Un caso nuevo que se suma a un `Test` viejo no cambia el veredicto mientras
  el `return` siga mirando la variable anterior: el sandbox imprimia FALLIDO y
  la puerta leia `ok`.
- Un comentario que dice "guarda en el acto" es una promesa verificable: si el
  unico escritor es `F5`, la promesa es del comentario y no del juego.
- Los fragmentos de `analisis/cambios/` son codigo para el aplicador: un `5e`
  que la escena imprime como `5f` no es una errata, es una fila que se pisa.
