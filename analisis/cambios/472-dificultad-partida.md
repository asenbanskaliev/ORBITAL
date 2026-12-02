# 472 — la dificultad de la partida es una sola

## Problema

El mundo se reconstruia con la dificultad del archivo (`Main.cs:322` antes de esta
unidad, `WorldForStart` -> `DefaultSolarSystem.Create`) y el perfil de vuelo con
`GameFlow.Settings.Difficulty` (`Main.cs:424-426` antes de esta unidad), que la
pantalla de partida nueva escribe al pulsar, sin confirmar
(`DifficultySelector.cs:245-246`). Elegir Dificil, guardar, tocar Normal en la
pantalla, salir y continuar dejaba los planetas escalados con Dificil y el calor y
el paracaidas con Normal.

## Dueno elegido

**Manda el archivo de la partida.** Es el dato de esa partida: viaja en su
archivo, escala sus planetas y es el que el jugador ve al reabrirla. El ajuste
global sigue siendo la preferencia para la proxima partida nueva (y lo que escala
las piezas en el editor); por eso `Choose` lo sigue escribiendo, pero el perfil de
vuelo ya no lo lee.

El tramo que lo hace cierto: `Main` guarda el `WorldSettings` con el que arranco
la escena (`Main.cs:156`, el mismo que construye el sistema) y
`ApplyFlightSettings` compone el perfil con esa dificultad
(`Main.cs:433` y `Main.cs:475-477`). El ajuste del jugador
(`HeatDifficulty`, `ParachuteDifficulty`) sigue saliendo de los ajustes: es su
preferencia, no el balance de la partida.

Descarte: hacer que el mundo leyera los ajustes al abrir. El sistema se construye
antes de que exista el vuelo y el archivo ya declara su dificultad; leer los
ajustes habria hecho que tocar la pantalla reescalara una partida guardada.

## Mediciones

Rojo (misma escena, antes del arreglo: la linea nueva del `--menu-test`):

`text
MENUTEST dificultad_partida nueva=Hard guardada=Hard pantalla=Normal continuar=Hard radio=629940/629940 perfil=x1,00/x1,00 esperado=x0,80/x0,85 ok=False
MENUTEST pantallas FALLIDO
MENUTEST FALLIDO
`

Verde (misma escena, misma corrida):

`text
MENUTEST dificultad_partida nueva=Hard guardada=Hard pantalla=Normal continuar=Hard radio=629940/629940 perfil=x0,80/x0,85 esperado=x0,80/x0,85 ok=True
MENUTEST pantallas OK
MENUTEST OK
`

La partida nueva sigue en Dificil (`nueva=Hard`), el archivo dice Dificil
(`guardada=Hard`), la pantalla quedo en Normal (`pantalla=Normal`) y el continuar
sale en Dificil para el mundo y para el perfil (`perfil` igual a `esperado`). El
radio de la Tierra es el de Dificil (629940 m contra 314970 de Normal), asi que el
mundo tambien se midio.

Mutacion (post-arreglo): `ApplyFlightSettings` compone con
`settings.EffectiveHeatMultiplier` y `settings.EffectiveParachuteMultiplier` en vez
de `HeatMultiplierFor(difficulty)` y `ParachuteMultiplierFor(difficulty)`. Rojo
observado, la misma linea del recorrido:

`text
MENUTEST dificultad_partida nueva=Hard guardada=Hard pantalla=Normal continuar=Hard radio=629940/629940 perfil=x1,00/x1,00 esperado=x0,80/x0,85 ok=False
MENUTEST pantallas FALLIDO
`

Cifras del nucleo: `dotnet test` da 977 casos antes y 978 despues; el caso nuevo
es `GameDifficultyTests.PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida`, que
fija la composicion con el nivel de la partida y la caida a Normal de un nivel
fuera del enum. `--save-test` y `--fleet-test` siguen en OK (el 5d pasa la
dificultad de la partida a la puerta).

## Fragmento de documentacion

Aplicar **despues** del fragmento de `467-semilla-prometida.md` sobre la misma
fila de `--menu-test`; el ancla de abajo existe igual en la fila vigente y en la
que deja el 467.

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--menu-test`, al final de la lista de lineas
antes: `MENUTEST pantallas OK` |
despues: `MENUTEST dificultad_partida nueva=<nivel> guardada=<nivel> pantalla=<nivel> continuar=<nivel> radio=<m>/<m> perfil=x<n>/x<n> esperado=x<n>/x<n> ok=<bool>`, `MENUTEST pantallas OK` |
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner», linea del total (linea 23)
antes: Total: 916 casos en 114 suites
despues: Total: 978 casos en 122 suites
comando: dotnet test --list-tests
nota: el documento ya estaba en 916 cuando el arbol medía 977 casos en 121 suites antes de esta unidad (la tabla no tiene fila de `DifficultyHeatTests`, ni de `GameDifficultyTests`): este fragmento solo actualiza el total a la cifra medida hoy. Las dos menciones de `860` que hablan de la suma de la tabla quedan pendientes de que la tabla se regenere; esta unidad no las toca.
`
