# 481 — la dificultad de la partida sobrevive al guardado con sistema propio

## Problema

`FileWorld` (`SolarSystemLoader.cs:409-414`) forzaba `Difficulty = Normal` dentro
de `SolarSystem.Settings`, y `SaveGameService.Capture` (`SaveGame.cs:589`) escribe
`simulator.World.Settings.Difficulty`. El vuelo de una partida nueva con
`sistema.json` componia el perfil con `Main._world.Difficulty` (Dificil), pero al
guardar el archivo decia Normal: al continuar, el calor y el paracaidas volvian a
Normal.

## Donde vive la dificultad de la partida

**En `SolarSystem.Settings.Difficulty`, que para un sistema propio es el balance
de la partida y no la escala de sus cuerpos.**

El archivo declara geometria, no balance (467): `SolarSystem.Scaling` sigue siendo
la neutra en un sistema propio, asi que el preset no reescala un solo cuerpo;
`Settings.Difficulty` viaja como el nivel que compone calor, paracaidas y piezas y
que la partida guardada tiene que devolver (472 y 481). Una dificultad que el
mundo guardado no devuelve es un balance que el jugador solo descubre al reabrir,
que es exactamente el defecto del 479.

Descarte: guardar la dificultad en `Main` y pasarla aparte a `Capture`. El
escritor de partidas no conoce la escena y hoy toma el mundo del vuelo; agregar un
parametro habria dejado dos duenos del mismo dato, que es lo que el 472 cerro.

## Mediciones

Rojo de la sonda (`dotnet test --filter "FullyQualifiedName~WorldSettingsTests"`,
antes del arreglo):

`text
[xUnit.net 00:00:00.88]     Ors.Core.Tests.WorldSettingsTests.UnSistemaPropio_ElMundoGuardadoConservaLaDificultadDeLaPartida [FAIL]
  Mensaje de error:
   Assert.Equal Failure: Values differ
Expected: Hard
Actual:   Normal
Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11, Duración: 190 ms - Ors.Core.Tests.dll (net8.0)
`

Verde (misma sonda, despues del arreglo):

`text
Correctas! - Con error:     0, Superado:    11, Omitido:     0, Total:    11, Duración: 139 ms - Ors.Core.Tests.dll (net8.0)
`

Con la guarda que fija el otro lado de la regla, `WorldSettingsTests` queda en 12:

`text
Correctas! - Con error:     0, Superado:    12, Omitido:     0, Total:    12, Duración: 171 ms - Ors.Core.Tests.dll (net8.0)
`

La sonda es `WorldSettingsTests.UnSistemaPropio_ElMundoGuardadoConservaLaDificultadDeLaPartida`:
`SolarSystemLoader.FromFile` del sistema de fabrica guardado con `Hard/4242`,
`SaveGameService.Capture`, `ToJson` y `ReadWorld` devuelven `Hard/4242`. Fija
ademas el otro lado de la regla: el radio de la Tierra es el del archivo (no el
duplicado de Dificil), asi que la dificultad viaja sin reescalar la geometria.

La escena del 467 cambia de expectativa por necesidad: `CheckOwnSystemSeed`
afirmaba `own.Settings.Difficulty == Difficulty.Normal` (`SelfTest.Screens.cs:1574`),
que es la mitad de codigo del defecto. Ahora afirma `== chosen.Difficulty` y
conserva `radio` y `como_fabrica=360/360`, que son la parte del 467 que sigue
vigente: el archivo manda sobre la geometria.

## Evidencia de escena

`text
MENUTEST semilla_sistema archivo=ok semilla=4242 dificultad=Realistic alturas_distintas=360/360 como_fabrica=360/360 radio=314970/314970 aviso=True ok=True
MENUTEST pantallas OK
MENUTEST OK
SAVETEST 7 arranque nueva=Normal/0 continuar=Hard/4242 tutorial_nueva=0 tutorial_continuar=True ok=True
SAVETEST OK
WORLDTEST 4 dificultad=Hard semilla=4242 releida=Hard/4242 terreno_igual=True vuelo=True archivo_borrado=True ok=True
WORLDTEST OK
`

La pantalla no cambia su promesa: `difficulty.statusOwn` dice que el archivo manda
y que la dificultad no escala el mundo, y las dos cosas siguen siendo ciertas.

## Fragmentos

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner», linea del total (linea 23)
antes: Total: 986 casos en 122 suites
despues: Total: 988 casos en 122 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla «Cada cifra tiene un solo origen», fila «Casos y suites» (linea 539)
antes: | Casos y suites | 986 casos en 122 suites |
despues: | Casos y suites | 988 casos en 122 suites |
comando: dotnet test --list-tests
`

El campo `dificultad=<nivel>` de la linea `MENUTEST semilla_sistema` (fila de
`--menu-test` que agrega `467-semilla-prometida.md:50`) ya no es siempre
`Normal` sino el nivel de la partida; el texto de la fila no cambia. Aplicar
despues del fragmento del 467 y del 472. Las demas menciones de 986 (`ESTADO.md`,
`ARQUITECTURA.md`, `README.md`, `PLAN.md`,
quedan para la pasada de cifras del padre.
