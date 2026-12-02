# Revision independiente de la tanda 481-485 (item 488, ciclo C11)

Revision de contexto fresco sobre el worktree. No se modifico codigo, pruebas ni estado de
git; no se ejecuto `dotnet test` ni Godot: cada veredicto sale de lectura, con cita de
linea. El revisor no escribio este archivo por su rol de solo lectura; el padre transcribe su
informe sin cambios de contenido.

Alcance: lo que cambio despues de `REVISION-479.md` (481, 482, 483, 484, 485).

## Recuento por gravedad

| gravedad | cantidad |
|---|---:|
| `defecto` | 0 |
| `deuda` | 11 |
| `correcto` | 10 |
| **total** | **21** |

## Hallazgos, ordenados por lo que pierde el jugador

| # | gravedad | archivo:linea | hallazgo | unidad propuesta |
|---|---|---|---|---|
| 1 | `deuda` | `SaveGame.cs:587-591`; `Main.cs:2002`, `:3495`, `:3803`, `:161` | **El mundo guardado se escribe en cada guardado y solo se lee al arrancar.** `F9` carga las naves con `FleetSaveService.LoadFile(path, _system)`, en el sistema de la sesion, y despues `ApplySettings` compone el perfil con `_world`, que nadie reasigna. Una partida Dificil abierta con `F9` en una sesion Normal deja las naves en planetas Normal y el siguiente `F5` reescribe la dificultad a Normal. Preexistente al 481; el 481 hace que el dato descartado sea real. | `fix(mundo): cargar una partida no reescribe su mundo` |
| 2 | `deuda` | `Editor.cs:2197` frente a `Main.cs:466` | **La dificultad de la partida tiene dos lectores en el juego**: el vuelo compone con `world.Difficulty` y el editor escala cada pieza nueva con `GameFlow.Settings.Difficulty`. Continuar una partida Dificil y construir una nave deja piezas con ISP y masa seca de Normal dentro de un vuelo Dificil. | `fix(editor): la pieza se escala con la dificultad de la partida` |
| 3 | `deuda` | `KeyBindings.cs:352-388`; `KeyBindingsStore.cs:136` | **Una fila invalida mueve una fila valida sin aviso.** Con `{"Transfer":"Shift","Save":"G"}`, la reparada toma G y desplaza a `Save` a `F5`. El mapa ya no se pierde entero (482), pero un remapeo declarado valido se mueve por culpa de otra fila y `ToJson` lo persiste. | `feat(teclas): al cargar se informa que fila se movio` |
| 4 | `deuda` | `SelfTest.Fleet.cs:525`, `:530-531`, `:543-544` | **El caso 5d arma la expectativa con la misma dificultad que pasa como argumento**: ajustes en Hard, expectativa de `EffectiveHeatMultiplier`, llamada con `Difficulty.Hard`. La mutacion `apply` a `settings.EffectiveHeatMultiplier` (el defecto del 472) **sobrevive**. | `test(flota): 5d con los ajustes en Normal y la partida en Dificil` |
| 5 | `deuda` | `Main.cs:438`, `:441` | **El 483 movio un hueco de medicion una linea**: `ApplySettings` es privado y ya nadie lo aprieta, asi que la mutacion `_world` a `WorldSettings.Default` en `:441` sobrevive. Declarado en `analisis/cambios/483-sin-reflexion.md:101-105`. | `refactor(escena): ApplySettings recibe el mundo y se mide` |
| 6 | `deuda` | `KeyBindings.cs:352-356`, `:196`; `KeyBindingsTests.cs:23-51` | **La particion sin colisiones que el 482 usa como prueba de terminacion no tiene prueba**: el algoritmo depende de que la tabla de fabrica no repita teclas y `used.Add` ignora su resultado. La prueba fija 29 literales y deja afuera `Gimbal a Q`. | `test(teclas): la tabla de fabrica es una particion` |
| 7 | `deuda` | `SolarSystemLoader.cs:406-421` frente a `DefaultSolarSystem.cs:129` | **`WorldSettings.Difficulty` significa dos cosas**: en un mundo de fabrica es el preset que escala los cuerpos; en un sistema propio es solo balance con `Scaling` neutra. Hoy no existe el lector que las confunda. | `refactor(mundo): el mundo declara si su dificultad escala` |
| 8 | `deuda` | `SelfTest.Screens.cs:88-105`, `:85-86`; `GameSettingsStore.cs:25-31` | **La guarda del 483 no cubre su propio `finally`**: la restauracion del archivo del jugador tambien escribe y no tiene `catch`. No es verde silencioso porque `verify.ps1:114` cuenta las lineas `ERROR:`. | `refactor(escena): la guarda cubre la restauracion` |
| 9 | `deuda` | `KeyBindings.cs:229-230`, `:292`; `KeyMap.cs:56` | **El 485 retiro una sobrecarga sin lector y dejo dos**: produccion usa la de cuatro parametros; las variantes silenciosas las llaman pruebas y dos autotests. | `refactor(teclas): un solo TryBind con motivo` |
| 10 | `deuda` | `FleetSave.cs:384`; `SelfTest.Fleet.cs:432` | **El literal del 484 es `const` en otro ensamblado**: con un `Ors.Game.dll` viejo la escena escribe los bytes viejos y el testigo vive en el mismo ensamblado viejo, asi que coincide. `static readonly` cierra la ventana. | `refactor(flota): el literal se lee, no se incrusta` |
| 11 | `deuda` | `COLA-UNIDADES.md:93-97` frente a `TODO.md:446`, `verify.ps1:114` | **La cola dice que el item 313 sigue abierto y que una escena con `ERROR:` y codigo 0 pasa verde.** El item esta cerrado y el patron de `ERROR:` decide el veredicto. | Correccion de texto |
| 12 | `correcto` | `SolarSystemLoader.cs:416-421`; `SaveGame.cs:589` | El 481 cierra el defecto del 479: el mundo del sistema propio copia las dos cosas y la dificultad vuelve por `ReadWorld`. | — |
| 13 | `correcto` | `SolarSystemLoader.cs:416-421`; `Main.cs:161-162` | `_world.Difficulty` y `system.Settings.Difficulty` coinciden en las dos ramas de `LoadSolarSystem`. | — |
| 14 | `correcto` | `KeyBindings.cs:357-405` | El 482 quedo idempotente: una segunda pasada de `Clamped` no mueve nada mas. | — |
| 15 | `correcto` | `Main.cs:441` frente a `SelfTest.Screens.cs:1477` | `ApplyFlightProfile` **si** es puerta de juego: `ApplySettings` la llama con el mismo orden de argumentos. | — |
| 16 | `correcto` | `SelfTest.Screens.cs:70-87` | La guarda del 483 no convierte un fallo de asercion en verde: las mediciones se combinan antes de la guarda. | — |
| 17 | `correcto` | `FleetSaveTests.cs:297`, `:306-317` | El literal del 484 tiene un solo dueno y sigue clavado por expectativas escritas a mano. | — |
| 18 | `correcto` | `FleetSaveTests.cs:283-291` | La prosa del 479 #8 quedo corregida. | — |
| 19 | `correcto` | `KeyBindings.cs:283-289`; `SettingsPanel.cs:588` | El 485 dejo una sola explicacion y la tecla de la frase es la etiqueta visible. | — |
| 20 | `correcto` | `GameSettings.cs:77-85`; `SelfTest.Screens.cs:1461-1483` | `HeatMultiplierFor` y lo que la escena espera coinciden por construccion; `readingsDiffer` exige que Normal y Dificil difieran. | — |
| 21 | `correcto` | `SaveGame.cs:759-778` | El bloque de mundo ausente cae en `WorldSettings.Default` y el nombre desconocido lanza, atrapado por `WorldForStart`. | — |

## Ya documentado y no reabierto

- `ApplyFlightSettings` con `fleet is null` inalcanzable: `REVISION-466.md:25`.
- `Effective*` sin lector de juego: `REVISION-479.md:29`, **cerrado por el 486**.
- `Main.IsFleetSave` repite la forma de `FleetSaveService.FromJson`: `REVISION-455.md:26`.
- La reflexion sobre nombres privados del 478: **cerrada por el 483**.
- La prosa del fixture de flota: **cerrada por el 484**.

## Veredicto por item

| item | veredicto |
|---|---|
| 481 | cumplido con deuda (#1, #2, #7) |
| 482 | cumplido con deuda (#3, #6) |
| 483 | cumplido con deuda (#4, #5, #8) |
| 484 | cumplido con deuda (#10) |
| 485 | cumplido con deuda (#9) |

## Limites

- Sin `dotnet test`, sin Godot y sin copia de linea base: no hay rojo ni verde observado.
- Los hallazgos 1, 2, 7 y 11 describen comportamiento previo; se listan como deuda por la
  regla de preexistencia, no como defecto de la tanda.

## Sondas propuestas

- `KeyBindingsTests.LasTeclasDeFabrica_NoSeRepiten` (#6): 30 valores y 30 distintos, mas
  `Gimbal a Q`.
- `FleetSaveTests.ElLiteralViejo_NoSeEditaSinRomperLaExpectativa` (#17): fijar el literal por
  hash, para que cambiarlo no pase inadvertido al leerse desde el mismo ensamblado.
- Escena 5d (#4): ajustes en Normal y partida en Dificil; la mutacion `:519` a
  `EffectiveHeatMultiplier` tiene que caer.

## Key Learnings

- Un mundo que se escribe en cada guardado y se lee solo al arrancar deja la puerta de `F9` cargando naves en un sistema que no es el del archivo: el dato no esta perdido, esta ignorado por una de las dos puertas.
- Una prueba de escena que arma su expectativa con la misma constante que pasa como argumento mide esa constante, no la puerta; el 483 lo corrigio en un caso y el 5d lo conserva con las dos dificultades iguales.
- Retirar una sobrecarga sin lector de juego no cierra la clase mientras queden variantes silenciosas de la misma API, y una guarda de dos bloques no protege lo que corre en el `finally`.
