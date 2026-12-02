# C04 — Cierre del censo de dueños (ítem 547)

Medición de solo lectura del 1/12/2026 en el worktree `ors-c04-censo`. No se
editó código, pruebas ni escenas: el censo de
sin dueño y esta unidad mide cada una y le asigna destino. El entorno no trae
`rg`; las búsquedas se hicieron con `Select-String` sobre `*.cs` de `src/`,
`game/` y `tests/` y se pega el recuento, no el comando entero.

## Filas medidas hoy

| fila | qué pide | medido hoy | veredicto | evidencia |
| --- | --- | --- | --- | --- |
| **P3** | `Landmark`/`LandmarkData`: 31 cuerpos con etiquetas de superficie | `Landmark` = **0 apariciones** en `src/`, `game/` y `tests/`. El 516 dibujó los **nombres del mapa** —cuerpo central, destino y nave activa—, que es P4, no etiquetas de superficie. `--system-test` no mide nombres | **declarada fuera de alcance**: es contenido (31 nombres y ángulos nuevos) | `WorldRenderer.cs:860-911` (tres etiquetas y ninguna más), `:1086` (`DrawString`); `SelfTest.Hud.cs:2986` («Etiquetas del mapa (item 516, paridad P4)»); `:3038` (`HUDTEST mapa etiquetas=`); `SelfTest.cs:111` (`--hud-test`); `SelfTest.World.cs:828` (`SYSTEMTEST` mide foco y escala); y `:165` |
| **W2** | `flatZones`: zonas planas de terreno | `flatZone` = **0 apariciones** en `src/`, `game/` y `tests/`. `HeightAtAngle` suma tres octavas de ruido y no consulta ninguna zona; `PlanetFeatures` solo expone anillos y nubes | **declarada fuera de alcance**: contenido de terreno | `TerrainGenerator.cs:48-57`; `PlanetFeatures.cs:216-241`;») |
| **P2** | menú de objeto del mapa: renombrar, enfocar, terminar misión | `PopupMenu`/`ContextMenu`/`TrySelect`/`MapFlag`/`CanRename`/`EndMission` = **0 apariciones**. El único clic sobre el vuelo es `Alt + izquierdo`, que activa una pieza; el derecho solo borra en el editor | **declarada fuera de alcance**: es interfaz de producto | `Main.cs:937-948`; `Editor.cs:2288`; |
| **M3** | `MultiStepToggleSequenceModule`: ciclo que vuelve al primer paso | `MultiStep`/`ToggleSequence`/`ActivationSequence` = **0 apariciones**; no hay motor de secuencias (`class.*Sequence` = 0) | **declarada fuera de alcance**: misma raíz que `ToggleModule`, menú de pieza y estado animado |, `:65` («es interfaz de pieza») |
| **M7** | cuatro detalles menores: `gimbalOn`, `cannotDetachIfSurfaceCovered`, `overwriteOnStage`, `CrewModule.seats` | `gimbalOn` **implementado**: conmutable con `Q`, viaja en el guardado y tiene suite. `cannotDetachIfSurfaceCovered` **declarado** en el documento canónico. `overwriteOnStage` = **0**; `seats` = **0** (ORS tiene `CrewCapacity` por pieza) | **cerrada 2/4 por 440 y 443**; `overwriteOnStage` y `seats`: **declaradas fuera de alcance** (menú de pieza y vista interior) | `PartInstance.cs:108`, `GimbalRules.cs:82`, `Vessel.cs:637`, `GimbalToggleTests.cs:29`, `TODO.md:573`;
| **E1** |l**, ahora en `:116` (el censo citaba `:115`, que hoy es el menú de fallo). El área se suma por pieza y con el eje real del flujo | **unidad nueva** (documentación) |85` |
| **P18** | tutoriales sin fila en y editor. La fila sigue ausente: `tutorial` = **0 apariciones** en para la fila | `TODO.md:34`; `BuildTutorial.cs:14`; `FlightTutorial.cs:16`; `SaveGame.cs:295`; `Editor.cs:2098`; `Main.cs:1851`; `TutorialTests.cs:18` |
| **música** |: lista de pistas, fundido y volumen separado | `music` = **0 apariciones** en `src/` y `game/`; **0** archivos `.ogg/.wav/.mp3`; cinco sonidos sintetizados y un solo volumen con un silencio | **declarada fuera de alcance**: contenido de audio y una decisión de ajustes | `AudioSystem.cs:11`, `:44-51`; `GameSettings.cs:15` (`MasterVolume`), `:18` (`Muted`) |
| **traducción externa** | archivo por idioma y fuentes por idioma | Dos idiomas en **tabla compilada**, **330 claves cada uno**; `Language` con dos valores; `SetLanguage` y `MissingKeys`; **sin** lectura de archivo | **declarada fuera de alcance**: el archivo por idioma es un formato nuevo, no una pérdida | `Localization.cs:4-8`, `:51`, `:395`, `:752`, `:758-775` |

Nota: el censo contaba 289 claves por idioma; hoy son 330. Crecieron con las
unidades posteriores; no es un error del censo, es deriva.

## Filas que ya estaban cerradas (anclas vivas)

| fila | cerrada por | ancla viva |
| --- | --- | --- |
| **A3** dificultad térmica | 436 | `Main.cs:668` (`settings.HeatMultiplierFor(difficulty)`); el censo citaba `:620`, hoy un comentario |
| **P4** nombres del mapa | 516 | `WorldRenderer.cs:1086` (`DrawString`) y `:860-911` (tres nombres: cuerpo, destino, nave) |
| **P8** eventos de bitácora | 517 | `FlightEvent.cs:18-34`: cinco de los once tipos; `:8-12` declara que los otros seis esperan la mecánica que los produce |
| **P12** sandbox | 536 | `SandboxOptions.cs:26-34`; `Vessel.cs:145`; `FlightSimulator.cs:781`; `Main.cs:1334` (`_sandboxPanel.Open`) |
| **P16** hub de carrera | 540 | `Hub.cs:21` (`public partial class Hub: Control`); `SelfTest.RunHubTest` en `:83` |

## Recuento

| destino | filas del censo |
| --- | --- |
| cerradas por ítem | **5** (A3, P4, P8, P12, P16) más dos de los cuatro detalles de M7 (440, 443) |
| declaradas fuera de alcance | **6** (P2, P3, W2, M3, música, traducción) más los otros dos detalles de M7 |
| unidad nueva (documentación) | **2** (E1, P18) |

Las catorce filas «sin dueño» del censo quedan así: cinco cerradas, seis
declaradas, una cerrada a medias y dos con unidad documental. De C04 no queda
código: quedan dos filas de

## Búsquedas: comando y salida

`rg` no está instalado en el entorno (`rg: The term 'rg' is not recognized as a
name of a cmdlet, function, script file, or executable program.`), así que
todas las búsquedas se hicieron con `Select-String` sobre `*.cs` de `src/`,
`game/` y `tests/`. Recuentos literales:

| búsqueda | salida |
| --- | --- |
| `Select-String game/Scripts/WorldRenderer.cs -Pattern 'DrawString'` | `1082: DrawStringOutline(`, `1086: DrawString(` (más el comentario de `:1073`) |
| `landmark` (sin distinguir mayúsculas) | `0` |
| `flatzone` (sin distinguir mayúsculas) | `0` |
| `PopupMenu\|ContextMenu\|TrySelect\|MapFlag\|CanRename\|EndMission` | `0` |
| `MultiStep\|ToggleSequence\|ActivationSequence` | `0` |
| `class.*Sequence` en `src/` | `0` |
| `overwriteOnStage` | `0` |
| `seats\|Seats` | `0` |
| `music` en `src/` y `game/` | `0` |
| `*.ogg/*.wav/*.mp3/*.opus` en todo el worktree (sin `bin`, `obj`, `.godot`, `.git`) | `0` |
| `tutorial` en
| claves de la tabla por idioma | `claves_es=330 claves_en=330` |

## Suite

`Correctas! - Con error: 0, Superado: 1063, Omitido: 0, Total: 1063, Duración: 3 s - Ors.Core.Tests.dll (net8.0)`

Comando: `dotnet test <repo>-worktrees\ors-c04-censo\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --nologo`.

## Key Learnings

- **Una etiqueta en el mapa no es una etiqueta de superficie.** El 516 cerró P4
  (cuerpo, destino y nave) y P3 sigue en cero: `Landmark` es contenido con nombre
  y ángulo por cuerpo, no texto de presentación.
- **Lo que quedaba sin dueño era interfaz o contenido, no física.** Seis de las
  nueve filas se declaran fuera de alcance por esa razón; sólo dos son documentos.
- **Las citas del censo envejecieron en tres lugares.** A3 pasó de `Main.cs:620` a
  `:668`, E1 de `:115` a `:116` y la tabla de idioma de 289 a 330 claves.
