# 722 — la ventana a 1920x1080: medición con ventana real, origen del tamaño y veredicto

Unidad `ors-ventana-1920`, 02/12/2026. No se usó `git`. La superficie usada fue
`analisis/PRUEBAS-DIENTES-722.md` (este archivo); **no se entregó ningún cambio** en
`game/project.godot` ni en `game/Scripts/`: `GameFlow.cs` se tocó sólo para la
mutación de la sección «Dientes» y volvió con el mismo SHA-256 del inicio. No se
tocó `src/`, `tests/`, `tools/`, `TODO.md`, `analisis/pre19/`, `analisis/c19/`,
`analisis/c21/`, `analisis/c22/` ni otro informe.

El `706` midió `cliente=1920x1055 total=1938x1102@-9,-38 area_util=1920x1020` y
dejó `X17` en **FALLA** (`C23-B-EJECUCION.md:106`). Este informe mide la ventana
real por dos caminos distintos, encuentra de dónde sale el número y decide.

## Las dos mediciones, antes de decidir

Escritorio de la corrida, leído con un proceso *per-monitor DPI aware*:

`text
PANTALLA: fisica=1920x1080 area_util=1920x1020@0,0
dpi_sistema=120 escala=1.25
SM_CXMAXTRACK = 1942
SM_CYMAXTRACK = 1102
`

`GetClientRect` y `GetWindowRect` sobre la ventana de `Orbital Rocket Simulator
(DEBUG)`, con `APPDATA` propio por corrida (borrado al cerrar; la carpeta del
jugador no se abrió) y una ventana por vez (`Get-Process Godot*` vacío antes y
después de cada corrida).

**1. `1280x720`, el camino del `706`** (`--resolution`, sin ajustes guardados):

`text
Godot_v4.7.2-stable_mono_win64_console.exe --path <repo>-worktrees\ors-ventana-1920\game res://Scenes/Main.tscn --resolution 1280x720 -- --hud-test
  t+1269ms hwnd=0x5CB0822 cliente=1280x720 total=1298x767@311,112
  SALIDA: t+2201ms EXIT=0
HUDTEST OK
`

**2. `1920x1080`, el camino del `706`** (el mismo comando con `--resolution 1920x1080`):

`text
Godot_v4.7.2-stable_mono_win64_console.exe --path <repo>-worktrees\ors-ventana-1920\game res://Scenes/Main.tscn --resolution 1920x1080 -- --hud-test
  t+611ms hwnd=0x5CF0822 cliente=1920x1055 total=1938x1102@-9,-38
  t+866ms hwnd=0x5CF0822 cliente=1280x720 total=1298x767@-9,-38
  SALIDA: t+1580ms EXIT=0
HUDTEST OK
`

El `1920x1055` del `706` se reproduce **exacto** (misma ventana, mismos 1938x1102
en `-9,-38`), y a los 866 ms la **misma ventana** (`hwnd=0x5CF0822`) mide otra
vez `1280x720`: el `1920x1055` que ese informe publicó sólo existe en los primeros
255 ms de una corrida con `--hud-test`.

Sin `--hud-test` el flag **no** se revierte: 900 cuadros, `EXIT=0`, y la misma
ventana mide `1920x1055` desde `t+1293ms` hasta el cierre en `t+16837ms` (15,5 s
sin una sola lectura distinta):

`text
Godot_v4.7.2-stable_mono_win64_console.exe --path <repo>-worktrees\ors-ventana-1920\game res://Scenes/Main.tscn --resolution 1920x1080 --quit-after 900 --
  t+1293ms hwnd=0x3C3020E cliente=1920x1055 total=1938x1102@-9,-38
  ASENTADO: hwnd=0x3C3020E cliente=1920x1055 total=1938x1102@-9,-38
  SALIDA: t+16837ms EXIT=0
`

La reversión la produce la escena de prueba y no el paso del tiempo. La causa
interna no se afirma: se informa lo medido.

**3. `1280x720`, el camino del juego** (`Menu.tscn`, que es la escena de arranque
y la única que aplica lo guardado; `ajustes.json` con `Fullscreen false`,
`Resolution 1280x720`):

`text
Godot_v4.7.2-stable_mono_win64_console.exe --path <repo>-worktrees\ors-ventana-1920\game res://Scenes/Menu.tscn -- --hud-test
  t+623ms hwnd=0x5D10822 cliente=1280x720 total=1298x767@311,112
  SALIDA: t+1471ms EXIT=0
HUDTEST OK
`

**4. `1920x1080`, el camino del juego** (mismo comando, `Resolution 1920x1080`):

`text
Godot_v4.7.2-stable_mono_win64_console.exe --path <repo>-worktrees\ors-ventana-1920\game res://Scenes/Menu.tscn -- --hud-test
  t+711ms hwnd=0x5D30822 cliente=1280x720 total=1298x767@311,112
  t+964ms hwnd=0x5D30822 cliente=1920x1080 total=1938x1127@311,112
  SALIDA: t+1565ms EXIT=0
HUDTEST OK
`

Las dos resoluciones, en el camino del juego: **pedido 1280x720 → cliente
1280x720 (diferencia 0)** y **pedido 1920x1080 → cliente 1920x1080 (diferencia 0)**.

## De dónde sale el tamaño

| origen | cita | qué hace |
| --- | --- | --- |
| `game/project.godot:22-23` | `window/size/viewport_width=1280` / `viewport_height=720` | tamaño del lienzo **y** de la ventana de arranque: sin `window_width_override`, el tamaño inicial de la ventana **es** el del cliente (medido: cliente 1280x720, total 1298x767) |
| `game/project.godot:24` | `window/stretch/mode="canvas_items"` | el lienzo queda en 1280x720 y se escala a la ventana; no se tocó |
| `game/Scripts/GameFlow.cs:261` | `DisplayServer.WindowSetSize(new Vector2I(...))` | pide el tamaño **de cliente** en tiempo de ejecución |
| `game/Scripts/Menu.cs:43` | `GameFlow.ApplyVideo(GameFlow.Settings)` | el único llamador en el arranque |
| `src/Ors.Core/Settings/VideoModes.cs:31` | `new VideoResolution(1920, 1080)` | de dónde sale el número 1920x1080 que ofrece la pantalla de ajustes |

**El proyecto no pide 1920x1080.** Pide `1280x720` (`project.godot:22-23`) y el
`1920x1080` del `706` salió de `--resolution 1920x1080` en la línea de comandos,
que Godot aplica al crear la ventana. La cuenta del borde, con las dos mediciones
de la misma máquina y el mismo pedido:

`text
cliente 1920x1080 -> total 1938x1127   (WindowSetSize, medido)
    1920x1080 -> total 1938x1102       (--resolution,    medido)
SM_CYMAXTRACK = 1102, SM_CXMAXTRACK = 1942
1127 - 1102 = 25  = los 25 px de cliente que faltan
`

Los 25 px son el alto que el gestor de ventanas no concedió por encima del tope
del monitor (`SM_CYMAXTRACK=1102`); el ancho sí entraba (1938 ≤ 1942). Cuando el
juego pide lo mismo por `WindowSetSize`, el total medido (1938x1127) **excede**
ese tope y el cliente sale entero: el tope no ata al camino del juego, solo al
alta de la ventana con `--resolution`.

## El cambio: ninguno, y por qué

No hay defecto que corregir en el tamaño de cliente. El juego ya pide el tamaño
**de cliente** (`GameFlow.cs:261`, `DisplayServer.WindowSetSize`), que es
justamente la corrección que el ítem describe para el caso «el SO recorta por el
borde»; agrandar el número o pasar `content_scale` habría empeorado el pedido.
Cambiar `project.godot:22-23` habría movido el lienzo o el tamaño de arranque, y
el ítem prohíbe tocar la escala del lienzo.

Lo que sí queda medido es que **`--resolution` no sirve como instrumento en este
proyecto**: entrega `1920x1055` y lo pierde a los ~250 ms con `--hud-test`. La
medición de 1920x1080 se hace con el camino del juego (`Menu.tscn` + `ajustes.json`
con `Resolution 1920x1080`), que es el que el jugador usa.

## Las dos mediciones, después

Mismo lector, mismas dos resoluciones, camino del juego. El dibujo no se deforma:
el lienzo sigue siendo 1280x720 (`imagen=1280x720` en las dos) y el cliente de
1920x1080 lo escala 1,5× en los dos ejes (1920/1280 = 1080/720 = 1,5), sin barras
ni estiramiento. Los dos `stdout` son **idénticos byte a byte** (62 líneas,
comparados con `Compare-Object`; sin diferencias).

`text
1280x720  cliente=1280x720   total=1298x767@311,112
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
HUDTEST OK
EXIT=0   stderr vacio

1920x1080 cliente=1920x1080 total=1938x1127@311,112
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
HUDTEST OK
EXIT=0   stderr vacio
`

La escena `--hud-test` está en verde a las dos resoluciones y `nave_px=32`,
`tapada=False` y `mapa_banda... tinta=0,00/0,20... ok=True` son los mismos
números: el instrumento de la escena mide el **lienzo**, que es invariante.

## Dientes

El diente es **de escena y va con `bandera`**, como los del `716`
(`PRUEBAS-DIENTES-716.md`), y se declara así: la bandera pone la ventana y la
lectura del tamaño es externa (`GetClientRect` sobre el `hwnd` de la corrida),
porque `--hud-test` no imprime el tamaño de la ventana. Es un diente mixto y se
dice: en el rojo la escena **sigue verde** y el que muerde es el lector.

La mutación se aplicó sobre `game/Scripts/GameFlow.cs:261` (se neutralizó la
llamada a `WindowSetSize`), se compiló, se midió, se restituyó y se volvió a
compilar y medir. `GameFlow.cs` quedó con el SHA-256 del inicio:
`059D00D02B921C0190EF81C3619744A2749E7E1E78180C0768235D88463CED97`, y el `build`
de cierre dio `0 Errores`.

| bandera | caso | mutación | rojo observado | restitución | veredicto |
| --- | --- | --- | --- | --- | --- |
| `--hud-test` | `Menu.tscn` + `ajustes.json` `Resolution 1920x1080` | `GameFlow.cs:261` neutralizado (`// MUTACION 722` + `_ = settings.Resolution;`) | `t+1875ms hwnd=0x161058A cliente=1280x720 total=1298x767@311,112` / `ASENTADO: cliente=1280x720` y `HUDTEST OK` con código 0: el cliente **no** es el pedido y la escena no lo ve | `dotnet build` de `Ors.slnx`, `0 Errores`; SHA-256 de `GameFlow.cs` idéntico al de la corrida verde; verde: `t+2651ms cliente=1920x1080 total=1938x1127@311,112` + `HUDTEST OK` | muerde |

No hay fila de prueba de núcleo: no se cambió ninguna regla de `src/`, así que
este informe no mueve el recuento del runner.

## Veredicto

**El defecto es del escritorio, no del juego.** En un escritorio de 1920x1080 al
125 % (área útil 1920x1020) un cliente de 1920x1080 no entra con su borde: la
ventana mide 1938x1127, 18 px más de ancho y 107 px más de alto que el área útil,
así que el borde inferior y el derecho del lienzo no son alcanzables por el
jugador. Eso no se arregla pidiendo otro número: pedir 1920x1080 ya es pedir el
cliente, y el sistema lo entrega entero. El `1920x1055 total=1938x1102` del `706`
es el tope `SM_CYMAXTRACK=1102` de este monitor aplicado al alta de la ventana con
`--resolution`, no lo que el juego entrega.

Queda **fuera de esta unidad y con número** la colocación: en la corrida del juego
la ventana conserva la posición de la ventana anterior (`311,112`), así que su
borde inferior derecho cae en `2249,1239` — 329 px a la derecha y 219 px por debajo
del área útil — y la franja de controles (600..660 del lienzo, 900..990 del cliente
a 1,5×) queda detrás de la barra de tareas. Es el defecto 10 de
`C08-VENTANA-RESULTADO.md:94-95` sin cambios: `WindowSetSize` cambia el tamaño y no
recoloca, y recolocar no agranda el área útil (la ventana sigue midiendo 107 px de
alto más que el área). Arreglarlo es otra decisión —recolocar, o dejar de ofrecer
un tamaño que no entra— y este ítem no la toma: su criterio es
**cliente == pedido**, y se cumple.

Sigue anotado como riesgo, sin cambio, que `VideoModes.Supported` ofrece 1920x1080
como cliente en un escritorio cuya superficie lógica es 1536x864 (125 %): es una
decisión de producto sobre qué tamaños ofrecer, no un error de tamaño de ventana,
y corregirla exige elegir entre ofrecer menos resoluciones o recortar el cliente al
área útil — cambiaría el significado del ajuste y el criterio `X17`.

## Key Learnings

- **El instrumento del `706` midió el alta de la ventana, no el juego**: con
  `--resolution 1920x1080 --hud-test` la ventana mide `1920x1055` durante ~250 ms
  y la misma `hwnd` pasa a `1280x720`; pedido por `GameFlow.cs:261`, el cliente es
  `1920x1080`.
- **Los 25 px son una cuenta, no una impresión**: `1127 − 1102 = 25` con
  `SM_CYMAXTRACK = 1102` medido en el mismo escritorio; el borde no se come 25 px
  «porque sí», se come el alto que el monitor no concede por encima de su tope.
- **Un `--hud-test` verde no dice nada del tamaño de la ventana**: en el rojo de
  la mutación la escena siguió imprimiendo `HUDTEST OK` y solo el `GetClientRect`
  del lector distinguió `1280x720` de `1920x1080`.
