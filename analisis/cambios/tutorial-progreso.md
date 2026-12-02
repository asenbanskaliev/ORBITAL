# Tutorial: el progreso no está cableado (ítem 420)

Hallazgo 1 de `analisis/REVISION-C11.md`. Decisión tomada: **declarar**, no
cablear. Este archivo explica la decisión y deja escrito el cableado para la
unidad que pueda tocar `game/Scripts/Main.cs`.

## Qué es cierto y qué era falso

Cierto, y no cambió: los dos tutoriales existen y avanzan solos en la partida.
`BuildTutorial.Evaluate` corre en `game/Scripts/Editor.cs:1441` y
`FlightTutorial.Evaluate` en `game/Scripts/Main.cs:1338`; el paso pendiente se
muestra en el editor (`Editor.cs:1443-1446`) y en el HUD
(`Main.cs:1345-1349`).

Falso, y es lo que se corrigió: que ese progreso se guarde. `TutorialProgress`
(`ToJson`, `FromJson`, `Complete`, `IsCompleted`) no tiene una sola llamada en
`game/`; sólo lo ejercita `tests/Ors.Core.Tests/TutorialTests.cs:209-224`. No
existe `GameFlow.TutorialPath`, no hay `tutoriales.json` y la partida no lo
lleva: `SaveGame` no declara ningún campo de tutoriales. Por eso el tutorial
vuelve a empezar en cada partida.

## Por qué se declaró y no se cableó

Cablear el camino real exige una llamada por escena, y una de ellas vive en
`game/Scripts/Main.cs`, que esta unidad tenía prohibido:

1. `game/Scripts/Editor.cs`, después de `BuildTutorial.Evaluate` (`:1441`): si
   `_buildTutorial.IsComplete`, `progress.Complete(BuildTutorial.TutorialId)` y
   guardar; al arrancar, si ya está completado, no volver a mostrarlo.
2. `game/Scripts/Main.cs`, al cerrar `AdvanceFlightTutorial` (`:1330-1350`): lo
   mismo con `FlightTutorial.TutorialId` y la misma relectura al arrancar.

Las dos alternativas que quedaban dentro de la superficie permitida eran peores:
una puerta que sólo llamaran los autotests repite el patrón `CanWarpAtAltitude`
que la revisión condena; una que cubriera sólo la construcción dejaría media
afirmación en pie y agregaría una asimetría entre los dos tutoriales. Con
`Main.cs` fuera de alcance, la salida honesta es corregir la afirmación y dejar
el cableado escrito.

## Receta para cablearlo (unidad futura, con `game/Scripts/Main.cs`)

`GameFlow` ya es el hogar de las rutas y de los guardados compartidos
(`CareerPath`, `ChallengePath`, `SaveKeyBindings`). Agregar allí:

- `TutorialPath => Path.Combine(OS.GetUserDataDir, "tutoriales.json")`.
- Un `TutorialProgress` perezoso (`_tutorials ??=...`) que lea con
  `TutorialProgress.FromJson` y caiga al progreso vacío si el archivo no existe
  o no valida, con el mismo aviso que usan `LoadCareer`/`LoadChallenges`.
- `CompleteTutorial(string id)`: llama a `Complete` y guarda **sólo** cuando
  devuelve verdadero, para no reescribir el archivo en cada cuadro.

Después, las dos llamadas de arriba. Prueba de escena (`--tutorial-test` en
`game/Scripts/SelfTest*.cs`, registrado en `SelfTest.TryRun`): un destino
temporal, un tutorial completado que deja `tutoriales.json` con su id, y una
carga nueva que lo relee y arranca el tutorial como completado. Ida y vuelta en
el núcleo ya la cubre `TutorialTests`; la escena aporta la puerta.

## Fragmento de documento

~~~text
archivo: ESTADO.md
donde: sección 4 «Qué está cerrado», fila de Tutorial
antes: - **Tutorial**: construcción y vuelo, con progreso guardado - `TutorialTests`.
despues: - **Tutorial**: construcción y vuelo, con pasos que avanzan solos en la partida; el progreso completado no se persiste todavía (`TutorialProgress` sólo lo usan las pruebas) - `TutorialTests`, `--editor-test`.
comando: no hay cifra
~~~

`PRUEBAS.md:175` dice «el progreso se guarda y se carga» de `TutorialProgress`:
describe lo que hace la prueba del núcleo, sigue siendo cierto y no requiere
cambio.
