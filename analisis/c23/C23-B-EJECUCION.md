# C23-B — Regresión visual y heurística: parte automatizada

Unidad `C23-B`, worktree `ors-c23-b`, 02/12/2026. No se usó `git`. **No se editó**
`game/`, `src/`, `tests/`, `tools/`, `TODO.md` ni otro informe. Alcance: **solo
lo automatizado**; la parte humana es `C23-H` y no se tocó. Resoluciones: las del
bloque E, `1280x720` y `1920x1080` (`DECISIONES-APROBADAS-02DIC.md:16`).

## Método

- `dotnet build` de `Ors.slnx` → `Compilación correcta`; `Ors.Game.dll`
  687 616 bytes, SHA-256 `DBE63425…A5DA`.
- **Solo `--hud-test`**, la única escena que la puerta corre con ventana
  (`tools/verify.ps1:1253`). Sin `--headless`.
- Cuatro corridas, dos por resolución:

  `powershell
  Godot_v4.7.2-stable_mono_win64_console.exe --path <repo>-worktrees\ors-c23-b\game `
    res://Scenes/Main.tscn --resolution 1280x720 --quit-after 200000 -- --hud-test
  `

  `Main.tscn` no aplica ajustes guardados (`GameFlow.ApplyVideo` solo corre en
  `Menu.cs:43`): la ventana mide lo pedido. La segunda resolución es el mismo
  comando con `--resolution 1920x1080`.
- **`APPDATA` propio** por corrida en `%TEMP%\ors-c23b-ap-<guid>`, borrado en el
  `finally` (`apdata_borrado=True` en las cuatro). La carpeta del jugador no se
  abrió. Se esperó a que cerrara un `--click-test` ajeno (07:25:46–07:26:50);
  `Get-Process Godot*` vacío después de cada corrida.
- Ventana medida con `GetClientRect`/`GetWindowRect` desde un lector
  *per-monitor DPI aware* (escritorio 1920x1080 al 125 %).

## Las cuatro corridas

| corrida | pedido | cliente | ventana total | código | stderr |
| --- | --- | --- | --- | ---: | ---: |
| 1280-A | 1280x720 | `1024x576` (lector sin DPI: ×1,25 = 1280x720) | — | 0 | 0 |
| 1280-B | 1280x720 | `1280x720` | `1298x767@311,112` | 0 | 0 |
| 1920-A | 1920x1080 | `1920x1055` | `1938x1102@-9,-38` | 0 | 0 |
| 1920-B | 1920x1080 | `1920x1055` | `1938x1102@-9,-38` | 0 | 0 |

Los cuatro stdout son **idénticos byte a byte** (14 099 bytes, SHA-256
`142784E2…AF7D`): el instrumento mide el lienzo (1280x720), no la ventana.
Pantalla: `pantalla_fisica=1920x1080 area_util=1920x1020`.

## Literales por corrida

`text
1280-A
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
HUDTEST OK

1280-B
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
HUDTEST OK

1920-A
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
HUDTEST OK

1920-B
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
HUDTEST OK
`

`text
HUDTEST ancho=915/1280 alto=102/720 lineas=5 con_eva=0 entra=True sin_bloque_eva=True
HUDTEST telemetria ancho=756/1280 alto=321/720 entra=True caso=piezas
HUDTEST aviso caso=piezas telemetria_fin=335 aviso_y=343 cruce=False separacion=8 entra=True banda=False
HUDTEST aviso caso=luna telemetria_fin=173 aviso_y=181 cruce=False separacion=8 entra=True banda=False margen_min=8 texto="Paracaidas 2x1: Desplegar paracaidas." ok=True
HUDTEST franja_centro ventana=1582x853 lienzo=1336x720 banda=10,6 643x445 borde_x=653 borde_y=451 centro=668,360 texto=627x429 fuera=True cubre=True
HUDTEST franja_centro ventana=1920x991 lienzo=1395x720 banda=10,6 678x445 borde_x=688 borde_y=451 centro=698,360 texto=662x429 fuera=True cubre=True
HUDTEST franja_centro halo=4 ok=True
HUDTEST mapa etiquetas=3/3 fuera=0 cuerpo=True destino=True nave=True nombres="Tierra | Luna | Nave mapa" borde=3 fuera_borde=0 borde_nombrado=True ok=True
HUDTEST ingles ancho=895/1280 alto=123/720 lineas=6 entra=True restan_espanol=ninguna faltan_ingles=ninguna restaurado_espanol=True ok=True
HUDTEST ingles_vuelo lineas=15 restan_espanol=ninguna faltan_ingles=ninguna datos_cambian=True espanol_igual=foto ok=True
HUDTEST ancho peor=990/1280 tope=999 cuota=0,78 margen=9 libre=281 ok=True
`

## Tabla por criterio y resolución

34 filas, una por criterio de `C23-VISUAL.md:154-201`. La columna de resolución
dice si el criterio queda cubierto en esa corrida; `—` = atado a la otra.
`NO_MEDIDO` nunca es un pasa.

| # | Criterio | Instrumento | 1280x720 | 1920x1080 | Literal o causa |
| --- | --- | --- | --- | --- | --- |
| X1 | Telemetría 17 px legible y dentro del lienzo | `--hud-test` | NO_MEDIDO | NO_MEDIDO | Desborde medido `ancho=915/1280 … entra=True`; el glifo de 17 px no tiene instrumento. |
| X2 | Franja 13 px legible a R-A y R-C (9,75 px) | ninguno | NO_MEDIDO | — | Sin instrumento de tamaño efectivo; R-C (960x540) no se ejecutó. |
| X3 | Aviso legible entero durante 5 s | `--hud-test` (texto) | NO_MEDIDO | NO_MEDIDO | Texto medido completo (`texto="Paracaidas 2x1: Desplegar paracaidas."`); lectura y duración no. |
| X4 | Lema 12 px alfa 0,55 legible | ninguno | NO_MEDIDO | NO_MEDIDO | Sin instrumento de contraste ni alfa compuesta. |
| X5 | Telemetría legible sobre cielo, terreno y agua | ninguno | NO_MEDIDO | NO_MEDIDO | Sin capturas ni contraste en esta unidad. |
| X6 | Banda del mapa ≤ 0,20 | `--hud-test mapa_banda` | PASA | PASA | `tinta=0,00/0,20 … ok=True` |
| X7 | Etiquetas del mapa legibles sobre el disco | `--hud-test mapa` | NO_MEDIDO | NO_MEDIDO | Presencia `etiquetas=3/3 fuera=0 … ok=True`; legibilidad sin instrumento. |
| X8 | La banda no tapa la nave en el centro | `--hud-test franja_centro` | PASA | PASA | `fuera=True cubre=True` en 1582x853 y 1920x991; `halo=4 ok=True` |
| X9 | La nave se ve, contando píxeles | `--hud-test franja_pixeles` | PASA | PASA | `nave_px=32 … tapada=False ok=True` (ventana real, `SubViewport`) |
| X10 | El aviso no se cruza con telemetría ni banda | `--hud-test aviso` | PASA | PASA | `cruce=False separacion=8 … banda=False ok=True` en los dos casos |
| X11 | Aviso del menú no toca los botones | `--menu-test` (`Menu.cs:236`) | NO_MEDIDO | NO_MEDIDO | Instrumento en otra escena, no ejecutada. |
| X12 | Paleta del editor sin barra horizontal | `--editor-test` (`Editor.cs:947`) | NO_MEDIDO | NO_MEDIDO | Otra escena, no ejecutada. |
| X13 | Aviso del editor sobre la línea de estado | ninguno (captura) | NO_MEDIDO | NO_MEDIDO | Corregido por construcción (`Editor.cs:2346-2349`), sin línea de medición ni captura. |
| X14 | Pausa: la columna entra | `--pause-test` (`SelfTest.Pause.cs:222`) | NO_MEDIDO | NO_MEDIDO | Otra escena, no ejecutada. |
| X15 | Hub: tres bloques y cuatro acciones | `--hub-test` (`SelfTest.Hub.cs:282`) | NO_MEDIDO | NO_MEDIDO | Otra escena, no ejecutada. |
| X16 | 1280x720 sin recortes | `--hud-test` + `GetClientRect` | PASA | — | `ventana_cliente=1280x720`; `ancho peor=990/1280 tope=999 margen=9 libre=281 ok=True` |
| X17 | 1920x1080 sin reordenar ni perder elementos | `--hud-test` + `GetClientRect` | — | **FALLA** (ventana) / PASA (lienzo) | `cliente=1920x1055 total=1938x1102@-9,-38 area_util=1920x1020`: 25 px menos de cliente y ventana bajo la barra. Lienzo: todas `entra=True`. |
| X18 | 1600x900 | ninguno ejecutado | NO_MEDIDO | NO_MEDIDO | No ejecutada: la corrida autorizó solo 1280x720 y 1920x1080. |
| X19 | 2560x1440 | ninguno | NO_MEDIDO | NO_MEDIDO | No ejecutada; excede la pantalla física. |
| X20 | 3840x2160 | ninguno | NO_MEDIDO | NO_MEDIDO | Ídem X19. |
| X21 | 960x540 por arrastre | ninguno | NO_MEDIDO | NO_MEDIDO | No ejecutada. |
| X22 | Ventana no 16:9 (1024x540) | ninguno | NO_MEDIDO | NO_MEDIDO | No ejecutada. |
| X23 | La línea `Aplicado:` coincide | `MENUTEST ajustes_video` (`SelfTest.Screens.cs:434`) | NO_MEDIDO | NO_MEDIDO | Otra escena; `--hud-test` no imprime esa línea. |
| X24 | EN en menú, ajustes, dificultad, HUD y pausa | `--hud-test` (solo HUD) | NO_MEDIDO | NO_MEDIDO | HUD en verde (`ingles … ok=True`); las otras cuatro pantallas exigen captura en EN y no se tomaron. |
| X25 | EN en el hub | código (`Localization.` = 0) | **FALLA** | **FALLA** | `Hub.cs:68 "CARRERA"`, `:74 "DESAFIOS"`, `:80 "MEJORAS"`; 0 `Localization.` en el archivo. |
| X26 | EN en la tienda `F7` | código (`Localization.` = 0) | **FALLA** | **FALLA** | `UpgradeShop.cs:60 "TIENDA DE MEJORAS"`; 0 `Localization.` en el archivo. |
| X27 | Avisos de vuelo en inglés | `ingles_vuelo` + código | **FALLA** | **FALLA** | 15 líneas en inglés (`ok=True`), pero el aviso cobrado es literal: `Main.cs:2015 "Aterrizaje completo: +{reward:0} creditos. "`. |
| X28 | Construir sin ratón | ninguno | NO_MEDIDO | NO_MEDIDO | 0 coincidencias de `GrabFocus\|FocusMode\|FocusNeighbor\|_Input(` en 38 archivos. |
| X29 | El foco se ve | ninguno | NO_MEDIDO | NO_MEDIDO | 0 coincidencias de `StyleBox\|new Theme\|SetTheme`. |
| X30 | Recorrer el hub sin ratón | ninguno | NO_MEDIDO | NO_MEDIDO | `Hub.cs:47` solo `_Ready`; sin código ni instrumento de foco. |
| X31 | Alt+Tab conserva la entrada | ninguno | NO_MEDIDO | NO_MEDIDO | Sin instrumento de foco de ventana. |
| X32 | 15 teclas de vuelo con teclado real | teclado real | NO_MEDIDO | NO_MEDIDO | El árbol inyecta (`Input.ParseInputEvent`, `--c22-test p5`), que no es teclado real. |
| X33 | `Alt`+clic con ratón real | ratón real | NO_MEDIDO | NO_MEDIDO | Sin instrumento; medición humana previa de C08. |
| X34 | Repetición, gamepad e IME | ninguno | NO_MEDIDO | NO_MEDIDO | Fuera de alcance declarado (`C08-VERIFICACION-VISUAL.md:179`). |

## Resumen

| resolución | pasan | fallan | no medidos | no aplica |
| --- | ---: | ---: | ---: | ---: |
| 1280x720 | 5 | 3 | 25 | 1 |
| 1920x1080 | 4 | 4 | 24 | 2 |

**1280x720: 5 / 3 / 25** (pasan X6, X8, X9, X10, X16; fallan X25, X26, X27).
**1920x1080: 4 / 4 / 24** (pasan X6, X8, X9, X10; fallan X17, X25, X26, X27).
Los cuatro `--hud-test` cierran `OK` con `codigo=0` y `stderr` vacío.

## Lo no medido y su causa

**A. Sin instrumento automatizado (15):** X1–X5, X7, X13, X24, X28–X34.

- Contraste y WCAG: sin cifra y no se inventa (`C08-VERIFICACION-VISUAL.md:177`);
  la única luminancia es la compuesta de la banda (`SelfTest.Hud.cs:3347-3355`).
  Tamaño efectivo y glifo tampoco se imprimen
  (`C08-VERIFICACION-VISUAL.md:178`).
- Foco y teclado: 0 coincidencias de foco y 0 de tema en 38 archivos; cobertura
  ausente, no defecto demostrado. Z-order: ninguna escena lo imprime
  (`C08-VERIFICACION-VISUAL.md:180`).
- X13 y X24 solo se cierran con captura (aviso del editor con `Estado` visible;
  las cuatro pantallas en EN). X32/X33 exigen dispositivo real: medición humana,
  no automatizable aquí.

**B. Instrumento automatizado no ejecutado (10):** X11, X12, X14, X15, X18–X23.
X11/X12/X14/X15/X23 se cierran con `--menu-test`, `--editor-test`,
`--pause-test`, `--hub-test`. X18–X22 se cierran con `--hud-test` a esa
resolución más la lectura de ventana ya usada aquí; X19/X20 exceden la pantalla
física. El lienzo es invariante (las cuatro corridas imprimen `1280`).

## Hallazgos de producto (no se corrige: `game/` está fuera de la superficie)

1. **X17**: pedida 1920x1080, el cliente queda en `1920x1055` y la ventana en
   `-9,-38`, 44 px bajo el área útil (`1920x1020`); reproducible en las dos
   corridas. Confirma `C08-VENTANA-RESULTADO.md:66`, `:94-95`. Ningún elemento
   medido se pierde: el corte cae bajo el último (`alto=321/720`, aviso en
   `aviso_y=343`).
2. **X25/X26**: 0 `Localization.` en `Hub.cs` y `UpgradeShop.cs`; los literales
   son castellanos fijos.
3. **X27**: el aviso de aterrizaje cobrado sigue en castellano (`Main.cs:2015`)
   y las 15 sondas de `ingles_vuelo` no lo incluyen: su `ok=True` no lo absuelve.

## Key Learnings

1. **`--hud-test` mide el lienzo, no la ventana**: los cuatro stdout son
   idénticos aunque la ventana sea de 1280x720 o de 1920x1055. Para juzgar la
   resolución hace falta otra lectura (`GetClientRect`).
2. **«Ventana a 1920x1080» no es lo que el sistema entrega**: en un escritorio de
   1920x1080 el cliente se recorta a 1920x1055. Es la primera medición con
   número propio de ese defecto.
3. **Solo 9 de las 34 filas tienen veredicto medido** (X6, X8, X9, X10, X16, X17,
   X25, X26, X27). Tomar `HUDTEST OK` como aprobación de C23 sería falso.

## Correccion posterior: X17 no sostiene un defecto del juego (722)

La unidad 722 re-midio la ventana por dos caminos con lectura externa y encontro que **el instrumento del 706 midio el alta de la ventana**, no el tamano que el juego pide:

- Con la opcion de resolucion en la linea de comandos el tamano es de creacion: cliente=1920x1055 total=1938x1102@-9,-38, y la propia prueba lo devuelve a 1280x720 a los 866 ms; sin prueba se queda en 1055 durante 15,5 s.
- Por el camino del jugador (game/Scripts/GameFlow.cs:261, DisplayServer.WindowSetSize) el cliente es **1920x1080 exacto**, y la escena imprime el mismo HUDTEST OK con stdout identico byte a byte.
- Los 25 px no son el borde: 1127 - 1102 = 25 con SM_CYMAXTRACK = 1102 medido en este monitor. Un cliente de 1080 px de alto no entra con su marco en un area util de 1020.

**Consecuencia**: la fila X17 de la tabla de arriba queda como **NO APLICA** para el cliente y el defecto se reclasifica como **del escritorio**, no del juego. Lo que si sigue siendo del juego es la **colocacion** (ventana 329 px a la derecha y 219 px bajo el area util, con la franja de controles detras de la barra de tareas), ya registrada en C08-VENTANA-RESULTADO.md:94-95.

**Leccion**: --hud-test no ve la ventana. Un verde de escena no dice nada sobre el tamano del cliente, y medir el alta de una ventana no es medir lo que el juego entrega.
