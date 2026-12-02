# 495 — la guarda del 483 cubre su propio `finally`

## Problema

`RunScreensTest` protegia el cuerpo de las mediciones con `try`/`catch`, pero la
restauracion corre en el `finally` y escribe dos veces: `GameFlow.SaveSettings`
(`GameFlow.cs:164`, que llega a `File.WriteAllText` en `GameSettingsStore.cs:31`)
y el archivo del jugador (`File.WriteAllText` / `File.Delete`). Ninguna de las dos
estaba bajo guarda. `Menu._Ready` llama a la prueba sin `try` (`Menu.cs:201`), asi
que una excepcion ahi subia hasta Godot, no se imprimia veredicto y la escena
seguia viva hasta el tope: el mismo modo de falla que el 483 prometia cerrado.

## Lo que si puede fallar

`GameFlow.SaveSettings` **si** puede fallar en la practica: guarda el mismo
archivo `ajustes.json` con `File.WriteAllText`. Un archivo bloqueado por otro
proceso, sin permiso de escritura o un disco lleno lo hacen lanzar. No hace falta
un `SaveSettings` simulado: la simulacion de la medicion usa un bloqueo
exclusivo real del archivo, y la escritura falla sola.

## Guarda

`RestorePlayerState` hace las dos restauraciones por separado, cada una bajo
`TryRestore(what, action)`. Cada una convierte la excepcion en
`MENUTEST FALLIDO: excepcion <lo que se estaba haciendo>: <tipo>: <mensaje>` y
devuelve `false`; `RunScreensTest` combina ese `false` con el veredicto de las
mediciones y devuelve un solo `bool` al final. Un fallo al restaurar deja la
corrida en fallo: no hay camino por el que un rojo se vuelva verde. Las dos
escrituras van separadas para que un fallo en la primera no se lleve la segunda.

## Mediciones

Rojo, codigo anterior, archivo del jugador bloqueado en el `finally` (bloqueo
exclusivo real, no un `throw`):

`text
ERROR: System.IO.IOException: The process cannot access the file '%USERPROFILE%\AppData\Roaming\Godot\app_userdata\Orbital Rocket Simulator\ajustes.json' because it is being used by another process.
exit=0 seg=5
`

La corrida imprimio 19 lineas `MENUTEST` y ninguna de veredicto: no hay
`MENUTEST pantallas` ni `MENUTEST FALLIDO`. La termino el tope de cuadros
(`--quit-after 600`), con codigo 0.

Verde, misma simulacion con la guarda nueva:

`text
MENUTEST FALLIDO: excepcion restaurando los ajustes del jugador: IOException: The process cannot access the file '%USERPROFILE%\AppData\Roaming\Godot\app_userdata\Orbital Rocket Simulator\ajustes.json' because it is being used by another process.
MENUTEST FALLIDO: excepcion restaurando el archivo de preferencias del jugador: IOException: The process cannot access the file '%USERPROFILE%\AppData\Roaming\Godot\app_userdata\Orbital Rocket Simulator\ajustes.json' because it is being used by another process.
MENUTEST pantallas FALLIDO
MENUTEST FALLIDO
exit=1 seg=1.6
`

No silencia: con la guarda puesta, una medicion que falla sigue en rojo y la
restauracion no la tapa (mutacion `seeded.MasterVolume = 0.42` a `0.43` en
`CheckSettingsOpenKeepsStored`):

`text
MENUTEST ajustes_abrir paracaidas=1,35 control=135 abrir_ok=True archivo_abrir_ok=True cerrar_ok=True archivo_cerrar_ok=True resto_ok=False releido=False ok=False
MENUTEST pantallas FALLIDO
MENUTEST FALLIDO
exit=1 seg=3
`

Sin la mutacion, la salida es identica byte a byte a la del codigo anterior
(`dotnet build --no-incremental` en las dos corridas, mismo archivo de jugador de
partida): 21 lineas `MENUTEST`, `MENUTEST OK`, `exit=0` en las dos.

## Fragmentos

`text
archivo: PRUEBAS.md
donde: seccion "Que vigilan `--menu-test` y `--design-test`", final del parrafo
antes: El autotest falla si una nave no valida, si falta un boton o si una nave pierde una pieza: perder una punta no invalida la estructura, asi que el numero es lo unico que lo delata.
despues: El autotest falla si una nave no valida, si falta un boton o si una nave pierde una pieza: perder una punta no invalida la estructura, asi que el numero es lo unico que lo delata. Una excepcion en el cuerpo de las mediciones o al restaurar los ajustes del jugador se imprime como `MENUTEST FALLIDO: excepcion <lo que se estaba haciendo>: <tipo>: <mensaje>` y termina la escena con codigo 1: ni una medicion que revienta ni una restauracion que falla pueden dejar la escena girando o pasar por verdes. La restauracion fallida cuenta como fallo de la corrida.
comando: Godot... --headless --path game -- --menu-test
`
