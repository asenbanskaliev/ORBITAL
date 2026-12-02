# 529 — la bitácora es del vuelo y no de la escena (C04/P8)

Ítem 529, hallazgo #1 de `analisis/REVISION-525.md` (`defecto`). `HandleFleetOutcome`
cambiaba `_sim` sin tocar la telemetría, mientras revertir y cargar sí la limpiaban.
Con un solo recorder por escena, la nave que tomaba el mando heredaba los eventos de
la anterior y, peor, el primer fotograma comparaba el modo de una contra el de la
otra (`TelemetryRecorder.Track`): pasar de una nave apoyada a una en órbita escribía
«órbita alcanzada» y al revés escribía «aterrizaje».

## La decisión

La herencia **no** es correcta. La bitácora no es de la misión sino del vuelo: el
recorder guarda el estado observado de **un** vuelo (`TelemetryRecorder.cs:104-144`,
`_mode`/`_insideAtmosphere`/`_inOrbit` son campos de instancia), así que compartirlo
entre dos naves inventa transiciones. Pero borrarlo en cada relevo también está mal:
la nave a la que se vuelve con `C` perdería su historial. Se elige **una bitácora por
nave** (`Main._logs`), elegida en un único punto, `Main.ActivateFlight`.

Las cuatro puertas que ponen un vuelo al mando —arranque (`Main.cs:281`), relevo
(`Main.cs:3633`), revertir (`Main.cs:4011`) y cargar (`Main.cs:4355`)— entran por esa
función, que es la que elige el recorder y lo deja en el panel. Ninguna puede
olvidarse de la telemetría porque ninguna escribe los campos por su cuenta.

Revertir y cargar siguen dejando la bitácora vacía sin `Clear`: el simulador
restaurado es otra instancia (`RevertStack.RevertToLaunch` reconstruye desde el JSON
con `SaveGameService.Load`; cargar pasa por `LoadStartVessels` →
`FleetSaveService.LoadFile`) y estrena su propio recorder.

## El rojo, medido en la escena

`--hud-test`, familia `bitacora`. Flota de dos naves: la primera cae y se apoya en la
Luna (aterrizaje real), la segunda queda en órbita circular a 200 km sobre la Tierra.
El relevo se aprieta por la puerta de la escena (`Main.HandleFleetOutcome`).

`text
antes   HUDTEST bitacora... cerrada=True relevo=False sin_heredar=False sin_fantasma=False vuelta=False ok=False
        HUDTEST FALLIDO            (código de salida 1)

mutación «reinicia la bitácora en cada relevo» (`_telemetry = new TelemetryRecorder`):
        HUDTEST bitacora... cerrada=True relevo=True sin_heredar=True sin_fantasma=True vuelta=False ok=False
        HUDTEST FALLIDO            (código de salida 1)

después HUDTEST bitacora... cerrada=True relevo=True sin_heredar=True sin_fantasma=True vuelta=True ok=True
        HUDTEST OK                 (código de salida 0)
`

`relevo` = la nave nueva tiene su propio recorder; `sin_heredar` = su bitácora no
trae el aterrizaje de la anterior; `sin_fantasma` = su primer fotograma no escribe
ninguna transición; `vuelta` = al volver con `C` la nave recupera su aterrizaje y no
suma ninguna línea. La mutación del medio prueba que `vuelta` muerde: la corrección
naíf —reiniciar la bitácora en cada relevo— pasa las otras tres y falla esta.

## Fragmentos para el padre

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite `--hud-test`», fila de `bitacora` (línea 538)
antes: | `bitacora` | 1 | `muestras=<n> renglones=<n> esperados=<n> tope=<n>/<n> lineas_tope=<n> ancho=<n>/<n> alto=<n>/<n> entra=<bool> ultima=<bool> vacia=<bool> tecla=<bool> cerrada=<bool> ok=<bool>` |
despues: | `bitacora` | 1 | `muestras=<n> renglones=<n> esperados=<n> tope=<n>/<n> lineas_tope=<n> ancho=<n>/<n> alto=<n>/<n> entra=<bool> ultima=<bool> vacia=<bool> tecla=<bool> cerrada=<bool> relevo=<bool> sin_heredar=<bool> sin_fantasma=<bool> vuelta=<bool> ok=<bool>` |
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: sección «Qué vigila `--hud-test`», viñeta «Bitácora de vuelo» (línea 495), final de la viñeta
antes: la tecla se comprueba por su tabla (`Main.ApplyLogKey`), con `F1` abriendo y cerrando y otra tecla sin tocarla; y las dos mediciones entran en el viewport y van sin acentos.
despues: la tecla se comprueba por su tabla (`Main.ApplyLogKey`), con `F1` abriendo y cerrando y otra tecla sin tocarla; y las dos mediciones entran en el viewport y van sin acentos. El relevo con `C` se aprieta por la puerta de la escena (`Main.HandleFleetOutcome`) sobre una flota de dos naves, una apoyada en la Luna y otra en órbita sobre la Tierra: la que toma el mando tiene que estrenar bitácora (`relevo`), no traer el aterrizaje de la anterior (`sin_heredar`), no escribir ninguna transición en su primer fotograma (`sin_fantasma`) y, al volver con `C`, la nave que retoma el mando tiene que recuperar su aterrizaje sin sumar líneas (`vuelta`).
comando: Godot... --headless --path game -- --hud-test
`

## Lo que no se tocó

- El recuento de líneas y familias de `--hud-test` no cambia con esta unidad: se
  extiende la línea `bitacora` que ya existía. Hoy el árbol emite **47 líneas en 26
  familias** porque el 526 sumó la familia `aviso`; la cifra de `PRUEBAS.md`
  (`45`/`25`) la actualiza el fragmento de esa unidad.
- `Hud.cs`, `Hud.Format.cs` y `Hud.Log.cs` no se tocaron: el panel ya leía
  `Hud.Telemetry`, y lo que cambia es cuál recorder se le entrega.
- `src/Ors.Core/Telemetry/` no se tocó: `TelemetryRecorder` ya servía una instancia
  por vuelo sin cambios.
- `docs/MANUAL.md:212` describe el panel pero no dice de quién es el historial; la
  unidad no invalida ese texto, lo completa el manual cuando describa los eventos
  del 517.
