# Pruebas dientes de la dificultad de la partida

Item 478. Cierra los dos agujeros que dejo el 472:

1. **El cableado de la escena no tenia diente.** La prueba del 472 entra por
   `Main.ApplyFlightSettings` con la dificultad que dicta el archivo, pero no
   mira el punto donde `Main.ApplySettings` elige el argumento
   (`Main.cs:466`). Cambiar `world.Difficulty` por `GameFlow.Settings.Difficulty`
   dejaba `--menu-test` en verde.
2. **`GameDifficultyTests` no tenia fila de auditoria.** `cobertura-mutacion`
   daba **121 de 122** suites con auditoria.

La suite tiene un solo metodo,
`PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida`, y `--list-tests` lista una
sola fila. Los tres tramos de regla que ese metodo fija son los tres casos de la
tabla: el eje del jugador (`HeatDifficulty`) en la puerta, la composicion con el
nivel del argumento (`DifficultyPresets.For(level)`) y la caida a Normal de un
nivel fuera del enum. No se inventa un nombre de prueba por tramo.

El item 486 retiro `EffectiveHeatMultiplier`, que era la lectura del primer
tramo; la puerta viva es `HeatMultiplierFor(difficulty)` y el nivel del argumento
manda. Las citas de abajo son las del arbol del 1/12/2026 (item 489).

Metodo por fila: una edicion de una o dos lineas en
`src/Ors.Core/Settings/GameSettings.cs`, `dotnet build
tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild` y `dotnet test
--no-build --filter "FullyQualifiedName~GameDifficultyTests"`, y restauracion con
SHA-256 contra el archivo leido antes de mutar. **3 mutaciones, 3 aplicaciones y 3
restauraciones con SHA-256 identico.**

## Inventario de ramas

`rama` es el codigo del nucleo que ese tramo mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| GameDifficultyTests | `PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida` | `GameDifficultyTests.cs:34-37` | `GameSettings.cs:82` el eje del jugador en la puerta |
| GameDifficultyTests | `PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida` | `GameDifficultyTests.cs:38-41` | `GameSettings.cs:83` la composicion con el nivel del argumento |
| GameDifficultyTests | `PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida` | `GameDifficultyTests.cs:54-61` | `GameSettings.cs:78-80` la caida a Normal de un nivel fuera del enum |

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
aserción que fallo, con el archivo de prueba final.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | GameDifficultyTests | `PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida` | `GameSettings.cs:82` el eje del jugador compone el multiplicador de la partida | `:82` se elimina el ajuste del jugador: `return Ors.Core.Career.DifficultyPresets.For(level).el multiplicador termico;` (la fila mutaba `EffectiveHeatMultiplier`, retirado por el 486) | FALLO en `GameDifficultyTests.cs:34` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 0,40000000000000002` / `Actual: 0,80000000000000004` / `Con error: 1, Superado: 0` | muerde |
| 2 | GameDifficultyTests | `PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida` | `GameSettings.cs:83` la composicion con el nivel del argumento | `DifficultyPresets.For(level)` → `DifficultyPresets.For(Ors.Core.Career.Difficulty.Normal)` en `HeatMultiplierFor` | FALLO en `GameDifficultyTests.cs:34` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 0,40000000000000002` / `Actual: 0,5` / `Con error: 1, Superado: 0` | muerde |
| 3 | GameDifficultyTests | `PerfilDeVuelo_SeComponeConLaDificultadDeLaPartida` | `GameSettings.cs:78-80` la caida a Normal de un nivel fuera del enum | se borra `System.Enum.IsDefined(difficulty)` y queda `level = difficulty` | FALLO en `GameDifficultyTests.cs:54` | `System.ArgumentOutOfRangeException: La dificultad no tiene preset definido. (Parameter 'difficulty')` / `Actual value was 99.` / `Con error: 1, Superado: 0` | muerde |

Las filas 1 y 2 caen en la misma linea porque el 486 retiro la lectura que hacia
el primer `Assert` independiente del nivel: hoy los dos tramos entran por
`HeatMultiplierFor`, y el primero que se rompe es el `Assert` del eje del jugador.

## Citas re-ancladas (item 489, 1/12/2026)

El 486 retiro `EffectiveHeatMultiplier`, que era la `rama` de la fila 1, y corrio
las lineas de `GameSettings.cs` que citaba el resto de la tabla. Las tres filas se
reescribieron contra el arbol de hoy y **las tres se volvieron a medir**: el rojo
de arriba es el observado hoy, con la linea viva de la asercion. La fila 1 ya no
muta un miembro -no existe-: muta el eje del jugador en la puerta viva.

`text
dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -t:Rebuild
  Compilación correcta.  0 Errores
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   989, Omitido:     0, Total:   989
pwsh tools/cobertura-mutacion.ps1
  suites con auditoria: 122 / 122
  == Huecos abiertos (0)
`

## Medición de escena del cableado

Esta tabla es de escena: la bandera no pasa por `--list-tests`, asi que el
script la excluye del recuento de suites.

`MENUTEST escena_dificultad` mide el tramo del arranque de la escena: monta un
`Main` fuera del arbol, le deja el mundo Dificil que traeria el archivo, los
ajustes en Normal que dejaria la pantalla y una flota con una nave, y llama al
mismo metodo privado que llama `_Ready` (`ApplySettings`). El perfil observado
tiene que ser el de Dificil. Se entra por reflexion porque el metodo y el campo
son privados y esta unidad no puede tocar `Main.cs`; el camino medido es el de la
escena, no una copia de la cuenta. La medicion anterior del 472 queda intacta.

| # | bandera | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|
| 1 | `--menu-test` | `Main.cs:466` `world.Difficulty` → `GameFlow.Settings.Difficulty` (antes `Main.cs:433` `_world.Difficulty`; el 483 lo paso a `ApplyFlightProfile`) | `MENUTEST escena_dificultad archivo=Hard ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 normal=x1,00 ok=False` | `MENUTEST pantallas FALLIDO` / `MENUTEST FALLIDO` / exit 1, con `MENUTEST dificultad_partida... ok=True` en la misma corrida | muerde |

La misma corrida deja el agujero a la vista: con la mutacion, la linea del 472
sigue en `ok=True` y la unica que cae es la nueva.

## Lo que estas pruebas no cubren

- **La eleccion del argumento en el arranque real.** La medicion instancia `Main`
  sin entrar al arbol, para no leer ni escribir la partida del jugador. No mide
  `_Ready` completo ni la carga de la partida desde disco; eso lo miden
  `--save-test` y `--fleet-test`, que pasan la dificultad del archivo a la
  puerta.
- **La reflexion sobre nombres privados.** La medicion depende de que
  `Main.ApplySettings`, `_world`, `_sim` y `_fleet` conserven el nombre. Si se
  renombran, la prueba falla al invocar y hay que ajustarla. La alternativa sin
  reflexion es extraer un ayudante estatico en `Main.cs`, que esta unidad no
  puede tocar.
- **`ParachuteMultiplierFor` fuera del enum.** El metodo tiene el mismo guard que
  `HeatMultiplierFor` y la prueba lo compara contra Normal, pero las tres
  mutaciones se aplicaron sobre el calor. El guard del paracaidas queda sin
  mutar en esta tanda.

## Evidencia literal

Linea base antes de tocar nada:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   982, Omitido:     0, Total:   982, Duracion: 3 s
pwsh tools/cobertura-mutacion.ps1
  pruebas (filas de --list-tests): 982
  suites con auditoria: 121 / 122
  suites sin auditoria: 1
  pruebas auditadas: 340 de 982 (34,6 %)
  filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  == Huecos abiertos (0)
     1. GameDifficultyTests (1)
Godot --headless --path game -- --menu-test
  MENUTEST dificultad_partida nueva=Hard guardada=Hard pantalla=Normal continuar=Hard radio=629940/629940 perfil=x0,80/x0,85 esperado=x0,80/x0,85 ok=True
  MENUTEST pantallas OK
  MENUTEST OK
  exit=0
`

La medicion nueva, en verde:

`text
Godot --headless --path game -- --menu-test
  MENUTEST escena_dificultad archivo=Hard ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 normal=x1,00 ok=True
  MENUTEST pantallas OK
  MENUTEST OK
  exit=0
`

Con `Main.cs:433` mutado (`_world.Difficulty` → `GameFlow.Settings.Difficulty`):

`text
Godot --headless --path game -- --menu-test
  MENUTEST dificultad_partida nueva=Hard guardada=Hard pantalla=Normal continuar=Hard radio=629940/629940 perfil=x0,80/x0,85 esperado=x0,80/x0,85 ok=True
  MENUTEST escena_dificultad archivo=Hard ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 normal=x1,00 ok=False
  MENUTEST pantallas FALLIDO
  MENUTEST FALLIDO
  exit=1
`

Restaurado `Main.cs` (SHA-256 identico al leido antes de mutar) y con
`-t:Rebuild`:

`text
Godot --headless --path game -- --menu-test
  MENUTEST escena_dificultad archivo=Hard ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 normal=x1,00 ok=True
  MENUTEST pantallas OK
  MENUTEST OK
  exit=0
Godot --headless --path game -- --mixed-test
  MIXEDTEST OK
  exit=0
`

Cierre, sin mutaciones:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:   982, Omitido:     0, Total:   982, Duracion: 3 s
pwsh tools/cobertura-mutacion.ps1
  suites con auditoria: 122 / 122
  suites sin auditoria: 0
  pruebas auditadas: 341 de 982
  filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
  == Huecos abiertos (0)
  == Suites sin auditoria (0), orden alfabetico
`

## `src/` idéntico

`text
src, 102 archivos.cs, SHA-256 agregado antes de la primera mutacion: 87C911D1D1186E6136E64B74117834BBFB0B62FF7B6F24011E4A97348CA1981B
src, 102 archivos.cs, SHA-256 agregado al cerrar:                    87C911D1D1186E6136E64B74117834BBFB0B62FF7B6F24011E4A97348CA1981B
GameSettings.cs antes de la primera mutacion:                        0BFA08F5368E41FD12B8453FE1FADC0DE196D5992A3DC6C57B80CE21F7E9C4F7
GameSettings.cs tras la tercera restauracion:                         0BFA08F5368E41FD12B8453FE1FADC0DE196D5992A3DC6C57B80CE21F7E9C4F7
Main.cs antes de la mutacion de cableado:                             CFDF09408B83668D4984C8F0995DE999737399D35DB5608A803955638BA77E28
Main.cs tras restaurarlo:                                             CFDF09408B83668D4984C8F0995DE999737399D35DB5608A803955638BA77E28
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`).

## Key Learnings

- Una prueba que entra por la funcion que compone el perfil no vigila quien
  elige el argumento: hay que medir el punto de llamada, no solo el destino.
- Cuando la superficie no permite tocar el archivo que cablea, la reflexion
  sobre el mismo metodo de la escena sigue siendo una medicion del camino real;
  conviene dejarla documentada con su limite (nombres privados) en riesgos.
- Un metodo de prueba con tres tramos de regla aporta tres filas de auditoria
  aunque `--list-tests` lo cuente una vez; el recuento de suites sube por la
  fila, no por el metodo.
