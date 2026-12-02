# 483 — la dificultad de la partida se mide sin reflexion sobre nombres privados

## Problema

`CheckSceneProfileUsesSaveDifficulty` entraba con `GetField("_world")`,
`GetField("_sim")`, `GetField("_fleet")` y `GetMethod("ApplySettings")`: cuatro
nombres privados con `!`. Un renombre lanzaba `NullReferenceException`,
`RunScreensTest` no la capturaba y `Menu._Ready` llama sin `try`, asi que la
escena no llegaba a `SelfTest.Quit` y quedaba viva hasta el tope. Ademas el
fixture armaba el sistema con la misma dificultad que el archivo, de modo que
cambiar `_world.Difficulty` por `_sim.World.Settings.Difficulty` seguia pasando.

## Costura elegida

`Main.ApplyFlightProfile(settings, world, fleet, sim, career)`, `internal static`.
Recibe el `WorldSettings` de la partida, elige `world.Difficulty` y llama a
`ApplyFlightSettings`. La escena la usa desde `ApplySettings`
(`Main.cs:441`), que ya no elige la dificultad; la prueba la llama directo y no
hay reflexion ni nombres privados en juego. Costo: una funcion de una linea y el
cambio de una llamada en `Main.cs`; no cambia API publica ni datos guardados.

El fixture arma ahora el sistema con `Difficulty.Normal` y el archivo con
`Difficulty.Hard`, y la linea informa `sistema=` para que el cruce se vea.

## Mediciones

Prueba anterior, `Main.cs:441` mutado (`_world.Difficulty` a
`_sim.World.Settings.Difficulty`): **no cae**.

`text
MENUTEST escena_dificultad archivo=Hard ajustes=Normal flota=x0,80/x0,85 esperado=x0,80/x0,85 normal=x1,00 ok=True
MENUTEST pantallas OK
MENUTEST OK
exit=0
`

Prueba anterior, `ApplySettings` renombrada: la escena no imprime veredicto.

`text
godot --headless --path game --quit-after 600 -- --menu-test
ERROR: System.NullReferenceException: Object reference not set to an instance of an object.
exit=0 seg=6
`

Costura nueva, la misma mutacion en `ApplyFlightProfile`: cae.

`text
MENUTEST escena_dificultad archivo=Hard sistema=Normal ajustes=Normal flota=x1,00/x1,00 esperado=x0,80/x0,85 normal=x1,00 ok=False
MENUTEST pantallas FALLIDO
MENUTEST FALLIDO
exit=1
`

Guarda de `RunScreensTest`: una excepcion imprime y sale con 1.

`text
MENUTEST FALLIDO: excepcion InvalidOperationException: guarda provisional
MENUTEST pantallas FALLIDO
MENUTEST FALLIDO
exit=1 seg=3
`

## Fragmentos

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--menu-test`, antes de `MENUTEST pantallas OK`
antes: `MENUTEST dificultad medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST pantallas OK` |
despues: `MENUTEST dificultad medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST escena_dificultad archivo=<nivel> sistema=<nivel> ajustes=<nivel> flota=x<n>/x<n> esperado=x<n>/x<n> normal=x<n> ok=<bool>`, `MENUTEST pantallas OK` |
comando: godot --headless --path game -- --menu-test
nota: la fila tampoco lista `MENUTEST dificultad_partida` (item 472) ni `MENUTEST semilla`, `MENUTEST semilla_continuar`, `MENUTEST semilla_sistema`, `MENUTEST teclas`, `MENUTEST ajustes_fila`, `MENUTEST ajustes_dueno` y `MENUTEST idioma`; esos quedan en sus propios fragmentos. Este agrega solo la linea que esta unidad cambia.
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: seccion "Medicion de escena del cableado", parrafo de `MENUTEST escena_dificultad`
antes: `MENUTEST escena_dificultad` mide el tramo del arranque de la escena: monta un
  `Main` fuera del arbol, le deja el mundo Dificil que traeria el archivo, los
  ajustes en Normal que dejaria la pantalla y una flota con una nave, y llama al
  mismo metodo privado que llama `_Ready` (`ApplySettings`). El perfil observado
  tiene que ser el de Dificil. Se entra por reflexion porque el metodo y el campo
  son privados y esta unidad no puede tocar `Main.cs`; el camino medido es el de la
  escena, no una copia de la cuenta. La medicion anterior del 472 queda intacta.
despues: `MENUTEST escena_dificultad` mide el tramo del arranque de la escena: llama a
  `Main.ApplyFlightProfile`, la misma funcion que usa `ApplySettings` (`Main.cs:441`),
  con el mundo Dificil que traeria el archivo, los ajustes en Normal que dejaria la
  pantalla y una flota con una nave. El sistema se arma Normal a proposito: su
  dificultad difiere de la del archivo, asi que leer el simulador en vez del archivo
  cae en vez de pasar por casualidad. La medicion anterior del 472 queda intacta.
  Desde el item 483 no hay reflexion sobre nombres privados.
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: seccion "Lo que estas pruebas no cubren", vineta de la reflexion
antes: - **La reflexion sobre nombres privados.** La medicion depende de que
  `Main.ApplySettings`, `_world`, `_sim` y `_fleet` conserven el nombre. Si se
  renombran, la prueba falla al invocar y hay que ajustarla. La alternativa sin
  reflexion es extraer un ayudante estatico en `Main.cs`, que esta unidad no
  puede tocar.
despues: - **La llamada de `ApplySettings` sigue sin medirse linea por linea.** La
  prueba aprieta `Main.ApplyFlightProfile`, que es lo que `ApplySettings` llama; si
  esa llamada pasara otro mundo, la medicion no lo veria. El tramo que queda entre
  las dos es una linea con un campo, y una excepcion ahi ya no puede colgar la
  escena: `RunScreensTest` la imprime y sale con 1.
`

`text
archivo: analisis/PRUEBAS-DIENTES-DIFICULTAD-PARTIDA.md
donde: tabla "Medicion de escena del cableado", fila 1, celda de la mutacion
antes: `Main.cs:433` `_world.Difficulty` → `GameFlow.Settings.Difficulty`
despues: `Main.cs:466` `world.Difficulty` → `sim.World.Settings.Difficulty`
`
