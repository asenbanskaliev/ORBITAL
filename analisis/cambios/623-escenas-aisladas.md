# Fragmentos de documento — ítem 623 (todas las escenas con `APPDATA` aislado)

`tools/verify.ps1` redirige ahora el `APPDATA` de **las 28 escenas**, no solo el de
`--hud-test` (ítem 649). Cada corrida headless recibe un scratch propio sembrado
con una copia de los archivos del jugador, y la huella de los nueve archivos de
estado —contenido y fecha— se compara antes y después de cada escena. Una
diferencia es rojo (`CODIGO`). La serialización contra otros procesos Godot sigue
siendo exclusiva de la corrida con ventana.

Medición de esta unidad: `--menu-test` es la escena que más escribe. Con la
redirección quitada, la huella delata `ajustes.json`, `ajustes.json.bak`,
`sistema.json` y `sistema.json.bak` con **el mismo hash y otro mtime**; con la
redirección puesta, las 28 escenas cierran en verde y la huella queda intacta.

`partida.json`, `carrera.json` y `desafios.json` **no** los escribe
`--menu-test` en este árbol: las partidas de esa escena van a
`%TEMP%\ors-semilla-*.json` y `%TEMP%\ors-dificultad-*.json`
(`SelfTest.Screens.cs:1326-1327`, `:1565-1566`), y `--hub-test` ya aísla carrera,
mejoras y desafíos con `GameFlow.UseUserDataDir` (`SelfTest.Hub.cs:66-73`). La
lista de la huella los cubre igual, porque es barata y una escena nueva no tiene
que acordarse de sumar su archivo.

## 1. La sección «Verificación sin ventana» ya no distingue una sola escena

`text
archivo: PRUEBAS.md
donde: sección «Verificación sin ventana (capa Godot)», líneas 307-313 (después del fragmento del 649)
antes: Las pruebas de `dotnet test` no tocan Godot. Para no dar por buena una capa que
nadie ejecutó, cada escena tiene un autotest que devuelve código de salida; 27 de
las 28 corren en modo headless y `--hud-test` corre con ventana, porque su familia
de píxeles necesita framebuffer para medir (ítem 649). La puerta la lanza sola,
serializada y con un `APPDATA` propio redirigido a un scratch: la escena escribe
`ajustes.json` del jugador y los archivos reales se hashean antes y después de esa
corrida, y una diferencia es rojo.
despues: Las pruebas de `dotnet test` no tocan Godot. Para no dar por buena una capa que
nadie ejecutó, cada escena tiene un autotest que devuelve código de salida; 27 de
las 28 corren en modo headless y `--hud-test` corre con ventana, porque su familia
de píxeles necesita framebuffer para medir (ítem 649). La puerta lanza las 28 con
un `APPDATA` propio redirigido a un scratch sembrado con una copia de los archivos
del jugador, y solo serializa la corrida con ventana contra otros procesos Godot.
De cada escena se comparan el contenido y la fecha de los nueve archivos de estado
del jugador antes y después, y una diferencia es rojo (ítems 623 y 649).
comando: pwsh -NoProfile -File tools/verify.ps1
`

## 2. `--menu-test` sigue siendo el que más escribe, pero ya no en la carpeta real

No hace falta cambiar la fila de `--menu-test` en la tabla de banderas: la línea
que publica y su aserción no cambian. Lo que cambia es la evidencia de la puerta:
el registro `analisis/ejecuciones/<id>/ejecucion.txt` deja, por escena,
`escena_<bandera>_archivos_jugador_antes`, `..._despues` y
`..._archivos_jugador: intactos`. No hay fragmento de texto para esa tabla.

## Recuentos que NO cambian

- `pwsh -File tools/verify.ps1 -ListarEscenas` sigue listando **28** banderas.
- La suite sigue en **1220** pruebas y el cierre sigue diciendo «28
  verificaciones de escena».
- El README no cambia: su cifra es de escenas, no de archivos vigilados.
