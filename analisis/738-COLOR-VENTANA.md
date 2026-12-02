# 738 — El autotest de color depende del cursor real en Windows

**Veredicto: defecto del autotest con ventana**, no del color por pieza. Con la misma DLL y sin foco, mover solo el cursor físico dentro o fuera del tanque cambió el resultado de `EXIT=1` a `EXIT=0` y viceversa.

## Reproducción

`dotnet build '<repo>-worktrees\ors-color-ventana\Ors.slnx'`: `Compilación correcta.`, `2 Advertencia(s)`, `0 Errores`. Godot `v4.7.2.stable.mono.official.ed1daf0bf`; una escena a la vez, `APPDATA` temporal por corrida. SHA-256 de la DLL en las reproducciones y los controles: `F55FAEE44D1AF43FFFF7751FC382E166B5BDCB54827955094FC2A6086CC02B17`.

`powershell
& '%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe' --path '<repo>-worktrees\ors-color-ventana\game' res://Scenes/Editor.tscn --quit-after 1200 -- --editor-test
`

`text
CORRIDA 1
t+2919ms EXIT=1 primer_hwnd= ultimo_hwnd=
EDITORTEST tienda mensajes espanol=True ingles=True ok=True
EDITORTEST color pintada=ninguno catalogo=#9ea8b2 dibujada=False guardada=True deshecha=False ciclos=0 vacia=True ok=False
EDITORTEST FALLIDO: color por pieza: C no pinta, el editor no lee el color propio o el diseno no lo conserva
GodotDespues=0

CORRIDA 2
t+1455ms EXIT=1 primer_hwnd= ultimo_hwnd=
EDITORTEST tienda mensajes espanol=True ingles=True ok=True
EDITORTEST color pintada=ninguno catalogo=#9ea8b2 dibujada=False guardada=True deshecha=False ciclos=0 vacia=True ok=False
EDITORTEST FALLIDO: color por pieza: C no pinta, el editor no lee el color propio o el diseno no lo conserva
GodotDespues=0
`

El primer lector buscaba en el PID del lanzador. Los controles midieron la ventana `Engine` del proceso hijo. El árbol ejecutado muestra la guarda bilingüe del `727` (`PRUEBAS-DIENTES-727.md:22-32,39`). El fallo coincide con el literal que ese ítem reportó; no se fechó su introducción con una compilación anterior al `727`.

## Mecanismo y origen

- `game/Scripts/Editor.cs:678-699,1163-1164,1210-1220`: coloca dos tanques directamente, inyecta **movimiento** (no clic), vacía el búfer y llama directamente a `_UnhandledInput` con `C`. Lee `CustomColor` de inmediato.
- `game/Scripts/Editor.cs:708-765,2826`: espera hasta ocho `ProcessFrame` para la marca de dibujo, no captura píxeles. `guardada=True` en rojo compara `null` antes y después; no demuestra que se haya conservado pintura.
- **Desacople en `game/Scripts/Editor.cs:1214` ↔ `:2615`**: `ParseInputEvent` no mueve el cursor del SO. El viewport raíz [consulta el cursor del SO en Windows y usa `Input` sin soporte de ratón](https://github.com/godotengine/godot/blob/ed1daf0bf/scene/main/viewport.cpp#L1483-L1499); el backend Windows llama a [`GetCursorPos`](https://github.com/godotengine/godot/blob/ed1daf0bf/platform/windows/display_server_windows.cpp#L1040-L1044), el [headless no anuncia esa capacidad](https://github.com/godotengine/godot/blob/ed1daf0bf/servers/display/display_server_headless.h#L59-L60).

## Hipótesis y controles

| Hipótesis | Evidencia y descarte |
|---|---|
| Defecto del juego | Con cursor real sobre el tanque, el mismo handler pinta, registra el dibujo, conserva el color y completa seis pasos. No se probó el despacho de una tecla física ni se midieron píxeles. |
| Falta de foco | `GetForegroundWindow` dio `False` en todas las muestras de ambos controles estables. El handler no depende de que Windows entregue `C` (`Editor.cs:1163-1164`). |
| Recorte del `722`/`706` | Cliente observado `1280x720`, no `1920x1055`; objetivo `(657,602)` dentro del cliente (`Editor.cs:29,112,2870-2875`). El rojo ocurre sin recorte. |
| Lectura demasiado temprana | `--frame-delay 100` no cambia el rojo. Ese retardo es entre cuadros, no entre `MoveMouse` y `C`; esperar ahí tampoco convierte un movimiento sintético en uno del SO. |

Mismo comando base. Para cada par, `SetCursorPos` al aparecer el título, sin clic, con restauración en `finally`. El control temprano al crear la ventana no mantuvo el puntero quieto y no se usó para el contraste.

`text
CURSOR_CONTROL_TITULO=dentro GodotAntes=0
t+1212ms SetCursorPos=True cliente_xy=657,602 cursor_pantalla=977,752 foco=False
t+2084ms EXIT=0 ultimo_hwnd_ms=1877
FOCO=False MUESTRAS=43
CURSOR=977,752 MUESTRAS=43
POSICIONES_DISTINTAS=1
EDITORTEST color pintada=#3A6EBE catalogo=#9ea8b2 dibujada=True guardada=True deshecha=True ciclos=6 vacia=True ok=True
EDITORTEST aviso_texto aviso="Color de la pieza: #3A6EBE." mostrado=True salto=True no_barra=True ok=True
EDITORTEST OK
STDERR=[]
GodotDespues=0
CursorRestaurado=True

CURSOR_CONTROL_TITULO=fuera GodotAntes=0
t+663ms SetCursorPos=True cliente_xy=950,350 cursor_pantalla=1270,500 foco=False
t+1565ms EXIT=1 ultimo_hwnd_ms=1381
FOCO=False MUESTRAS=47
CURSOR=1270,500 MUESTRAS=47
POSICIONES_DISTINTAS=1
EDITORTEST color pintada=ninguno catalogo=#9ea8b2 dibujada=False guardada=True deshecha=False ciclos=0 vacia=True ok=False
EDITORTEST aviso_texto aviso="No hay ninguna pieza bajo el puntero." mostrado=True salto=True no_barra=True ok=True
EDITORTEST FALLIDO: color por pieza: C no pinta, el editor no lee el color propio o el diseno no lo conserva
STDERR=[]
GodotDespues=0
CursorRestaurado=True
`

Controles adicionales: añadir `--frame-delay 100` o `--headless` antes del separador `--`.

`text
CONTROL=fuera-lento GodotAntes=0 DLL=F55FAEE44D1AF43FFFF7751FC382E166B5BDCB54827955094FC2A6086CC02B17
t+719ms launcher=8388 pid=344 hwnd=0x5F102D6 clase=Engine titulo="Orbital Rocket Simulator (DEBUG)" cliente=1280x720@320,150 foco=False
t+2483ms EXIT=1
ULTIMA t+2290ms cliente=1280x720 foco=False cursor_pantalla=831,729
EDITORTEST color pintada=ninguno catalogo=#9ea8b2 dibujada=False guardada=True deshecha=False ciclos=0 vacia=True ok=False
EDITORTEST FALLIDO: color por pieza: C no pinta, el editor no lee el color propio o el diseno no lo conserva
STDERR=[]
GodotDespues=0

CONTROL=headless GodotAntes=0 DLL=F55FAEE44D1AF43FFFF7751FC382E166B5BDCB54827955094FC2A6086CC02B17
t+821ms EXIT=0
EDITORTEST color pintada=#3A6EBE catalogo=#9ea8b2 dibujada=True guardada=True deshecha=True ciclos=6 vacia=True ok=True
EDITORTEST OK
STDERR=[]
GodotDespues=0
`

## Propuesta sin aplicar

Pasar una posición de lienzo explícita solo en el `C` sintético (`Editor.cs:1163-1164,2457-2459,2613-2615`). Conservar la lectura real para el teclado del jugador y compartir la búsqueda de pieza y la pintura. Añadir solo `GetViewport.WarpMouse(canvas);` en `:1212` requiere foco previo: [Windows puede no mover el puntero si no tiene una ventana enfocada](https://github.com/godotengine/godot/blob/ed1daf0bf/platform/windows/display_server_windows.cpp#L1018-L1036).

**Mutación esperada, no aplicada:** volver a usar la consulta real para el `C` sintético; con cursor fuera del tanque, la ventana debe volver al literal `pintada=ninguno` y a `EXIT=1`, mientras headless conserva `EDITORTEST OK`.

## Key Learnings

- Una entrada sintética no sustituye al cursor que consulta Windows.
- El verde headless y la marca de dibujo no equivalen a verificar la posición del cursor ni los píxeles de la ventana.
