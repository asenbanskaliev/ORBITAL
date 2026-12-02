# C08 — Verificación visual: qué se mira, con qué comando y qué cuenta como aprobado

Ítem 518 (ciclo C08). Preparación, **sin ventana**: este documento no ejecuta ni simula la
verificación visual; fija qué se mira, con qué comando y qué decide cada fila. Referencia:
worktree `ors-c08-visual` en disco el 01/12/2026.

## Método y límites de este documento

Ejecutado para escribirlo: `pwsh tools/verify.ps1 -ListarEscenas` → 26 banderas. **Ninguna
escena se ejecutó y no se abrió ninguna ventana.** Toda cifra de este documento se cita de una
salida ya registrada en el árbol o de una línea de código; no hay mediciones nuevas. Las filas
de la sección 2 se numeran `V1`…`V16` y son la unidad de devolución: quien haga la
ventana responde aprobado o fallido por `V#`, nunca por pantalla suelta.

## 0. Vigencia de `UI-433.md` antes de usar sus cifras

`UI-433.md` se midió el 30/11/2026 sobre otro checkout. Dos hallazgos ya están cerrados y
varias citas se movieron: usar sus líneas sin este cuadro lleva a la línea equivocada.

| Hallazgo de `UI-433.md` | Estado en este árbol | Evidencia |
|---|---|---|
| R2, Ajustes entra por 1 px | **Cerrado**: la columna se centra en el alto real. La cifra `alto=719/720` de `UI-433.md:36` es anterior a la corrección y no debe repetirse como vigente | `SettingsPanel.cs:260-277`; el comentario declara 633 px y 671 px con la fila del paracaídas (`SettingsPanel.cs:270-273`) |
| R5, pausa, menú, editor y carrera sin geometría | **Cerrado**: existen `PAUSATEST medida`, `MENUTEST geometria`, `MENUTEST dificultad medida` y `EDITORTEST medidas_pantalla` | `SelfTest.Pause.cs:197-199`; `Menu.cs:194-196`; `SelfTest.Screens.cs:968-971`; `Editor.cs:846-853` |
| R1, el aviso del HUD se dibuja encima de la telemetría | **Abierto** | `Hud.cs:124` (y=168 fijo) contra `HUDTEST... alto=321/720` (`UI-433.md:34`) |
| R3, el aviso del menú se dibuja encima de dos botones | **Abierto** | `Menu.cs:135` (0,42·720+190 = 492) contra la columna `Menu.cs:96-105` y el botón de 44 px (`Menu.cs:223`) |
| R4, nombres largos sin envoltura ni tope | **Abierto** | `Hud.cs:393-402` (sin `AutowrapMode`); avisos concatenados en `Main.cs:305` |
| R6, literales de `Main` fuera de la tabla | **Abierto** | `Main.cs:3117`, `Main.cs:3440` |
| R7, paleta del editor con desplazamiento horizontal | **Abierto** | `Editor.cs:1661` (210 px), `Editor.cs:1723` (190 px) |
| R8, la lista de teclas muestra ~3,9 de 30 filas | **Abierto** | `SettingsPanel.cs:223` (110 px), `SettingsPanel.cs:519` (28 px por fila) |
| R9, comentario con cifras vencidas | **Abierto** | `SelfTest.Hud.cs:3016-3017` dice 826/173; la línea impresa da 915/84 (`UI-433.md:281`) |

Citas de `UI-433.md` que se movieron en este árbol: `Main.cs:225`→`Main.cs:305`,
`Main.cs:763`→`Main.cs:3440`, `Main.cs:785`→`Main.cs:3117`, `Editor.cs:742-744`→`Editor.cs:846-853`,
`Editor.cs:1494`→`Editor.cs:1598`, `SettingsPanel.cs:78-84`→`SettingsPanel.cs:124-125` y `:260-277`.

## 1. Inventario: las 26 escenas y su superficie visual

Una escena sin superficie no aporta fila visual: se declara, no se saltea en silencio. Trece de
las 26 no dibujan interfaz; cuatro (`--mixed-test`, `--revert-test`, `--base-test`,
`--career-test`) sólo tocan el HUD como texto y comparten las filas del HUD.

| Bandera | Superficie que dibuja | Qué mide hoy | Fila |
|---|---|---|---|
| `--autotest` | ninguna (vuelo simulado) | — | — |
| `--menu-test` | menú, ajustes, dificultad, teclas, idioma | geometría de menú, ajustes y dificultad; textos por idioma | V1 V2 V3 V13 |
| `--pause-test` | pausa | geometría de la columna; etiquetas ES/EN | V7 V13 |
| `--burn-test` | ninguna | — | — |
| `--moon-test` | ninguna | — | — |
| `--node-test` | ninguna | — | — |
| `--band-test` | ninguna | — | — |
| `--transfer-test` | ninguna | — | — |
| `--system-test` | vista del sistema | encuadre en píxeles con 1280x720 fijo | V9 |
| `--design-test` | ninguna (guardado de planos) | — | — |
| `--abort-test` | ninguna | — | — |
| `--eva-test` | ninguna | — | — |
| `--mixed-test` | HUD (avisos) y teclas | texto del aviso y estado tras cada tecla | V12 |
| `--hud-test` | HUD de vuelo | geometría y texto de telemetría, franja, aviso, bitácora, marcas, idioma | V5 V6 V10 V13 V16 |
| `--revert-test` | HUD (aviso de F4) | texto del rechazo y estado | V12 |
| `--teleport-test` | ninguna | — | — |
| `--base-test` | HUD (avisos de base) | texto de zona y motivo | V6 |
| `--save-test` | ninguna (archivos) | — | — |
| `--fleet-test` | mapa y vista del sistema | cantidad, tono y separación de las marcas | V8 V9 |
| `--mar-test` | capas de superficie | orden mar/terreno | V15 |
| `--career-test` | HUD (carrera) | línea de fondos y de desafío | V10 |
| `--perf-test` | ninguna (tiempos) | — | — |
| `--editor-test` | editor | geometría de paleta y status, clics reales, textos, idioma | V4 V13 |
| `--click-test` | vuelo (Alt+clic) | aviso y estado tras el clic | V11 |
| `--color-test` | renderer (color por pieza) | colores de la lista de dibujo | V15 |
| `--world-test` | ninguna (mundo determinista) | — | — |

## 2. Comprobaciones visuales

Resoluciones: **R-A** 1280x720, lienzo lógico 1:1 (`project.godot:22-24`); **R-B** 1920x1080,
1,5× (`UI-433.md:76-82`); **R-C** 960x540, 0,75×, la ventana se achica a mano
(`UI-433.md:83-86`). «Aprobado» sólo se escribe si se observó; una fila que no se pudo
alcanzar se informa **no ejecutada**, nunca aprobada. El contraste, el tamaño efectivo de la
fuente y la respuesta a la entrada real no son medibles con lo que hay hoy: se declaran en la
sección 4 y no se estiman acá.

| Fila | Pantalla o interacción · resolución | Qué debe verse y cuándo se aprueba | Ya medido en headless (línea literal) | Sólo visible en ventana (motivo) |
|---|---|---|---|---|
| **V1** | Menú principal · R-A, R-B | Título `ORBITAL ROCKET SIMULATOR` (`Localization.cs:53`), lema `Construye. Despega. Explora.` (`:54`), tagline (`:55`), los seis botones `Construir un cohete`, `Partida rápida`, `Continuar partida`, `Ajustes`, `Dificultad`, `Salir` (`:56-62`), el encabezado `Naves de ejemplo` (`:61`) con sus dos naves. **Aprobado si** las seis etiquetas se leen completas, no se solapan entre sí ni con el aviso, y todo queda dentro del lienzo | `MENUTEST botones=6 titulo="ORBITAL ROCKET SIMULATOR" naves=2` (`UI-433.md:37`; lo imprime `Menu.cs:175-176`). La geometría la imprime `MENUTEST geometria ancho=.../1280 alto=.../720 margen=... entra=...` (`Menu.cs:194-196`), sin cifra registrada en el árbol | El aviso `menu.noSave` (`Localization.cs:63`) se dibuja en `Menu.cs:135` encima de la columna de botones (`Menu.cs:96-105`, botón de 44 px en `:223`): ninguna escena mide ese solape (R3). El contraste del título y del tagline con alfa 0,55 (`Menu.cs:78`, `:90`) no lo rasteriza nadie |
| **V2** | Selector de dificultad · R-A | `DIFICULTAD` (`Localization.cs:304`), la ayuda (`:305`), los cuatro niveles `Fácil`, `Normal`, `Difícil`, `Realista` (`:307-310`), la marca `(elegida)` (`:311`), `Semilla del terreno` (`:315`) y `Volver` (`:82`). En inglés son `Easy`, `Medium`, `Hard`, `Realistic`: **la palabra `Normal` no existe en inglés**, pasa a `Medium` (`:631-634`). **Aprobado si** los cuatro niveles y `Volver` entran en el lienzo, la marca aparece en uno solo y la ayuda se lee entera | `MENUTEST dificultad primero=... despues=... guardado=... marcada=Realista ok=True` (`SelfTest.Screens.cs:965-967`) y `MENUTEST dificultad medida ancho=.../1280 alto=.../720 margen=... entra=...` (`:968-971`); sólo la forma está registrada | Que la marca `(elegida)` se vea pegada a su botón y no recortada por el ancho de la columna |
| **V3** | Ajustes · R-A, R-B | `AJUSTES` (`Localization.cs:70`), tres deslizadores, casillas de silencio, `Pantalla completa` (`:78`), la línea `Aplicado: <modo> <ancho>x<alto>` (`:79`, `SettingsPanel.cs:496`), la fila de idioma, la lista de teclas y `Volver` (`:82`). **Aprobado si** `Aplicado:` coincide con el tamaño real de la ventana, `Volver` y la línea de estado se ven sin desplazar, y la lista de teclas se mueve con la rueda | `MENUTEST ajustes... ancho=.../1280 alto=.../720 margen=... alto_ok=True` (`SelfTest.Screens.cs:418-430`). La corrida de `UI-433.md:36` dio `alto=719/720`, anterior al centrado (`SettingsPanel.cs:260-277`): no es cifra vigente. En headless imprime `aplicado="Minimized 0x0"` (`UI-433.md:51-53`) | `Aplicado:` sólo significa algo con ventana. La lista de teclas muestra 110/28 ≈ 3,9 filas de 30 (`SettingsPanel.cs:223`, `:519`, R8) y ninguna escena mueve la rueda |
| **V4** | Editor · R-A | Paleta de 210 px (`Editor.cs:1661`), rejilla, barra de estado con `Fondos: <n>` (`Editor.cs:974` comprueba ese texto) y, en inglés, `Part: <pieza>` (`Editor.cs:1598-1602`); los nombres de pieza siguen en español y **eso está declarado** (`UI-433.md:169-172`). **Aprobado si** paleta y barra entran en el lienzo y cada botón de 190 px (`Editor.cs:1723`) muestra su etiqueta sin cortar, o con una forma de leerla completa, y la paleta no necesita barra horizontal (R7) | `EDITORTEST medidas_pantalla paleta_ancho=.../1280 paleta_alto=.../720 paleta_margen=... status_ancho=.../1280 status_alto=.../720 status_margen=... entra=...` (`Editor.cs:846-853`); clics reales `EDITORTEST clics boton="..." piezas_tras_paleta=...` (`Editor.cs:626-630`); forma registrada, sin cifra | El corte del texto dentro del botón de 190 px (R7) no lo mide nadie: `EDITORTEST` mide el rectángulo de la paleta, no el de cada etiqueta |
| **V5** | Vuelo: telemetría · R-A, R-B | Columna izquierda a 17 px (`Hud.cs:123`) con las líneas de estado del vuelo y, con carrera, `Fondos:` y `Desafío`. **Aprobado si** ninguna línea se sale del lienzo, la columna no se solapa con el aviso y el texto se lee sin acercarse a la pantalla | `HUDTEST ancho=915/1280 alto=102/720 lineas=5 con_eva=0 entra=True` (`UI-433.md:32`, `SelfTest.Hud.cs:582-585`); `HUDTEST telemetria ancho=756/1280 alto=321/720 entra=True caso=piezas` (`UI-433.md:34`); `HUDTEST ancho peor=915/1280 tope=999 cuota=0,78 margen=84 libre=281 ok=True` (`UI-433.md:281`) | Contraste: headless no rasteriza (`UI-433.md:129-131`). El aviso está fijo en y=168 (`Hud.cs:124`) y la telemetría llega a y≈335 en el peor caso medido (321 + 14): el solape se deduce, no se mide (R1) |
| **V6** | Vuelo: franja, aviso y bitácora · R-A, R-B, R-C | Franja inferior a 13 px (`Hud.cs:126`) con las cinco líneas de `ControlsText` (`Hud.cs:295-339`) y una sexta con EVA (`:341-344`); aviso a 15 px en amarillo (`Hud.cs:124-125`); bitácora a la derecha con F1 (`Hud.Log.cs:130-131`). **Aprobado si** la franja no toca el borde ni la telemetría, el aviso se lee entero mientras dura (5 s, `Hud.cs:373-379`) y la bitácora se abre y cierra con F1 | `HUDTEST ancho=915/1280 alto=123/720 lineas=6 con_eva=1 entra=True` (`UI-433.md:33`); `HUDTEST bitacora... ancho=305/1280 alto=81/720 entra=True` (`UI-433.md:35`); `HUDTEST texto modo_apoyada=...` (`SelfTest.Hud.cs:2078`) | El aviso amarillo sobre terreno claro o agua; los 5 s de vida y la lectura apurada; R-C comprime la franja a 0,75, o sea 9,75 px de fuente (`UI-433.md:83-86`) |
| **V7** | Pausa · R-A | `PAUSA` / `PAUSED` (`Localization.cs:64`, `:388`) y sus cinco entradas: `Continuar`, `Guardar partida (F5)`, `Cargar partida (F9)`, `Volver al editor`, `Menú principal` (`:65-69`). **Aprobado si** la columna entra con margen y el panel tapa el vuelo sin dejar restos ilegibles | `PAUSATEST medida ancho=280/1280 alto=341/720 margen=177 entra=True` (`UI-433.md:39`, `SelfTest.Pause.cs:197-199`); `PAUSATEST es="..." en="..." filtradas="..."` (`SelfTest.Pause.cs:200-204`) | El orden de capas (pausa sobre HUD sobre renderer) no lo imprime ninguna escena |
| **V8** | Mapa orbital (M) · R-A | La órbita de la nave activa, la flota con las otras naves más tenues, el nodo si hay. **Aprobado si** la activa se distingue de las demás, las marcas no quedan encimadas y el mapa no tapa la telemetría | `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>` (`SelfTest.Fleet.cs:704`; forma en `PRUEBAS.md:312`) | Que las marcas se vean, con su color y tamaño. No hay etiquetas de nombre: el renderer no llama `DrawString` en ningún punto (`WorldRenderer.cs`), y las etiquetas del mapa son una decisión de alcance de C04 (`COLA-UNIDADES.md:280`), no un defecto de C08 |
| **V9** | Vista del sistema (V) · R-A, R-B | La Tierra con la Luna dentro del lienzo, el foco marcado con su anillo blanco (`WorldRenderer.cs:707-710`) y anillos o nubes si el cuerpo los tiene (`:642-705`). **Aprobado si** ningún cuerpo se sale del lienzo y la Luna se distingue de la Tierra | `SYSTEMTEST foco_tierra_hijos=2 luna_px=150 foco_sol_hijos=10 pluton_px=330` (`PROGRESO.md:357`), con `SYSTEMTEST OK`. El encuadre se calcula con 1280x720 fijos (`SelfTest.World.cs:813-815`), no con el viewport | R-B y R-C: el tamaño real en píxeles y la separación de los discos. La escena no usa el viewport de la ventana |
| **V10** | Carrera en el HUD · R-A | `Fondos: <n> créditos` y `Desafío <nombre>: <paso>` (`Hud.Telemetry.cs:194-195`, `Hud.cs:66-77`). **Aprobado si** la cifra coincide con la del editor y sube al acreditar un premio | `HUDTEST telemetria ancho=540/1280 alto=267/720 entra=True con_fondos=... caso=carrera` (`UI-433.md:41`); `CAREERTEST... linea="Fondos: <n> creditos"` (`SelfTest.World.cs:1172`) | Legibilidad sobre el terreno: la línea es texto sin fondo |
| **V11** | Alt+clic sobre una pieza · R-A | `Paracaídas 2×1: Desplegar paracaídas.` (`SelfTest.Click.cs:35`) y `No hay ninguna pieza de la nave en ese punto.` (`:38`). **Aprobado si** sin Alt no pasa nada, a 200 px el aviso es el de fallo, y sobre la pieza el paracaídas se despliega con el aviso literal | `CLICTEST 1 sin_alt desplegado=... aviso="..." ok=..., `CLICTEST 2 desvio_200..., `CLICTEST 3 alt_clic...` (`SelfTest.Click.cs:171-176`). Los eventos se inyectan con `Input.ParseInputEvent` y la coordenada se convierte a mano con `GetFinalTransform` (`:203-245`) | El ratón y el Alt reales, el foco de la ventana y el DPI del sistema: la escena calcula la transformación del lienzo a la ventana, no la recibe del dispositivo |
| **V12** | Teclas de vuelo · R-A | Cada tecla con su aviso: `Vista del sistema` / `Vista de vuelo` (`Main.cs:3117`), `Audio silenciado` / `Audio activado` (`:3440`), `Maniobra completada:...` (`:1378`), y el estado que cambia (ESC abre y cierra la pausa). **Aprobado si** cada tecla produce el aviso y el estado esperado, y el aviso se lee en pantalla | `MIXEDTEST 11 teclas pausa=... destino=... ejecutar=... transferir=... eva=... ok=...` (`SelfTest.Flight.cs:1371`), `MIXEDTEST 12 teclas_vuelo...` (`:1622`), `MIXEDTEST 12c abortar aviso="..."` (`:1631`), `MIXEDTEST 14 vista zoom=... editor=...` (`:1953`), `MIXEDTEST 16 ventana salto=...` (`:2013`), `REVERTTEST 4 tecla f4=...` (`SelfTest.Revert.cs:159`); forma registrada, sin cifra | El teclado real: repetición, distribución y foco. Además, `Main.cs:3117` y `Main.cs:3440` siguen en castellano con la interfaz en inglés (R6), y el barrido inglés del HUD no los recorre (`UI-433.md:161-168`) |
| **V13** | Idioma ES/EN · R-A | Menú, pausa, ajustes, dificultad, HUD y editor en inglés (`Localization.cs:377-406`). **Aprobado si** no queda ninguna etiqueta en español salvo los nombres de pieza del catálogo, que están declarados (`UI-433.md:169-172`) | `HUDTEST ingles... restan_espanol=ninguna faltan_ingles=ninguna restaurado_espanol=True ok=True` (`UI-433.md:151`); `MENUTEST ingles franja=... dificultad=... naves=... tabla=... halladas="..." ok=...` (`SelfTest.Screens.cs:1080-1081`); `EDITORTEST ingles_editor medidas=... restan_espanol=...` (`Editor.cs:1598-1602`); `PAUSATEST en="..." filtradas="..."` (`SelfTest.Pause.cs:202-204`) | Los literales de `Main` (R6) sólo se ven al pulsar F2 o V con la interfaz en inglés; ninguna de las cuatro líneas inglesas los cubre |
| **V14** | Resolución y escala · R-A, R-B, R-C | El mismo reparto en las tres: nada recortado, ningún solape nuevo a R-B, nada desaparecido a R-C. **Aprobado si** a R-B el texto crece sin reordenar las pantallas y a R-C no se pierde ningún elemento, aunque el texto sea chico | **Nada.** `--resolution` no cambia el viewport en headless (`UI-433.md:68-74`: la misma corrida sigue imprimiendo `/1280` y `/720`) y ninguna bandera acepta un tamaño: el barrido sólo conoce banderas de prueba (`SelfTest.cs:206-208`, `UI-433.md:92-93`) | Todo. El lienzo lógico es 1280x720 (`project.godot:22-24`) con `canvas_items` (`:24`); `window/stretch/aspect` no está declarado, así que el comportamiento al achicar (barras negras o estiramiento) sólo se ve en ventana |
| **V15** | Color por pieza y capas de superficie · R-A | Dos tanques del mismo tipo con dos colores distintos y una pieza sin color propio con el del catálogo; el mar por delante del terreno. **Aprobado si** los dos colores se distinguen a simple vista y el agua tapa el terreno | `COLORTEST piezas=3/3 primera=#RRGGBB segunda=#RRGGBB tercera=#RRGGBB catalogo=#RRGGBB distintos=... colores_propios=... usa_catalogo=... ok=...` (`SelfTest.Color.cs:123-125`; forma en `PRUEBAS.md:313`); los valores que usa la escena son `#1C5EBA` y `#D92633` (`SelfTest.Color.cs:29-31`). `MARTEST orden=mar,terreno esperado=mar,terreno` (`SelfTest.World.cs:43`) | `COLORTEST` lee la lista de colores de la llamada de dibujo, no el píxel (`SelfTest.Color.cs:16-18`): el aspecto final y el contraste contra el fondo no se miden |
| **V16** | Nombres largos · R-A | Un nombre de cuerpo o de nave largo en la línea de destino, EVA o acople, y un aviso concatenado. **Aprobado si** la línea se queda dentro del lienzo o se recorta con una señal visible | El peor ancho de hoy, `915/1280` con `margen=84` (`UI-433.md:281`) y el tope `tope=999` (`SelfTest.Hud.cs:3031-3032`), miden los nombres actuales, **no un nombre largo**: ningún caso usa uno | Exige sembrar un sistema propio o una partida con el nombre largo, que es entrada realista: `DisplayName` no tiene tope (`UI-433.md:113-114`), los avisos se concatenan en `Main.cs:305` y la etiqueta no envuelve (`Hud.cs:393-402`). Sin siembra, la fila se informa **no ejecutada** |

V16 no se puede aprobar de paso: o se siembra el archivo con el nombre largo y se mira, o la fila
queda como no ejecutada. Es la única fila que exige preparar datos además de recorrer pantallas.

## 3. Procedimiento mínimo para la ventana

Una sola sesión, en este orden. Cada paso produce filas de la sección 2; el que no se pueda
ejecutar se informa no ejecutado.

### 3.1 Preparación

1. Compilar la solución: `dotnet build <repo>-worktrees\ors-c08-visual\Ors.slnx`. Sin
   este build la escena no falla: queda viva para siempre sin código de salida
   (`CONTRATO-HANDOFF.md:80-89`).
2. Comprobar el ensamblado:
   `Test-Path <repo>-worktrees\ors-c08-visual\game\.godot\mono\temp\bin\Debug\Ors.Game.dll`
   debe dar `True` (`CONTRATO-HANDOFF.md:82-85`).
3. Respaldar los datos de usuario. El juego lee y escribe
   `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator\ajustes.json` y
   `partida.json` (`GameFlow.cs:51`, `:60`). Al escribir esto el directorio
   tenía sólo `ajustes.json`, `logs\` y `shader_cache\`, sin `partida.json`.
   Copiar lo que exista y restaurarlo al terminar; borrar la partida que cree la sesión.
4. No se pasa `--resolution`: `Menu.cs:43` aplica el ajuste guardado al abrir y pisa
   el tamaño de la línea de comandos (`GameFlow.cs:231-242`). Con `ajustes.json`
   apartado, el arranque es 1280x720 en ventana, el valor de fábrica (`GameSettings.cs:115`,
   `VideoModes.cs:37`).

### 3.2 Lanzamiento

`powershell
& '%LOCALAPPDATA%\Programs\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe' `
  --path <repo>-worktrees\ors-c08-visual\game --quit-after 200000
`

El tope es obligatorio: una corrida sin tope que se cuelga cuesta una plaza entera
(`CONTRATO-HANDOFF.md:86`).

### 3.3 Orden

| Paso | Acción | Filas |
|---|---|---|
| 1 | Menú en español | V1 |
| 2 | Ajustes: deslizadores, `Aplicado: Windowed 1280x720`, lista de teclas con la rueda | V3 |
| 3 | Dificultad: cuatro niveles, marca y semilla | V2 |
| 4 | Construir un cohete: paleta, barra de estado, tienda | V4 |
| 5 | En el editor, pintar dos tanques iguales con dos colores y lanzar | V15 |
| 6 | Vuelo: telemetría, franja, aviso y F1 para la bitácora | V5, V6, V10 |
| 7 | Alt+clic sobre una pieza; Alt+clic 200 px al costado; el mismo clic sin Alt | V11 |
| 8 | `F2`, `V`, `M`, `P`, `T`/`,`/`R`, `Tab`, `N`, `E`, `F4`, `F5`/`F9`, `Q`, `Esc` | V12 |
| 9 | `M` mapa y `V` vista del sistema | V8, V9 |
| 10 | `Esc` pausa | V7 |
| 11 | Ajustes, idioma inglés; repetir 1, 2, 3, 6 y 10; pulsar `F2` y `V` | V13, y R6 de la sección 0 |
| 12 | Ajustes, resolución 1920x1080; repetir 1, 3, 6 y 9 | V14, y V1, V3, V5, V9 en R-B |
| 13 | Achicar la ventana a 960x540 arrastrando el borde; mirar 1, 6 y 7 | V14 en R-C |
| 14 | Restaurar `ajustes.json` y borrar la partida creada | — |

### 3.4 Devolución

La persona devuelve una tabla con una línea por fila, sin prosa:

| Fila | Resultado | Evidencia |
|---|---|---|
| V1 | aprobado / fallido / no ejecutada | texto o elemento visto; captura si falló |
|... |... |... |

Reglas de la devolución: **aprobado** sólo si se observó en esta sesión; **no ejecutada** si el
paso no se alcanzó o no se sembró el dato, y esa fila no se aprueba. Un **fallido** lleva captura
y el texto literal observado. Se agregan las dos cifras que sólo existen en ventana: la línea
`Aplicado:` de Ajustes y el tamaño de la ventana en cada tramo (R-A, R-B, R-C). Ninguna fila
se aprueba por lo que dice este documento: lo que dice es qué mirar, no el resultado.

## 4. Lo que ninguna medición cubre

Estas cinco cosas se declaran, no se estiman. Ninguna escena las mide y este documento no les
asigna un número: la ventana las decide con criterio de observador, y esa decisión se registra
como observación, no como medición.

| Cobertura ausente | Por qué no se mide hoy | Cómo se decide en ventana | Qué no se podrá afirmar |
|---|---|---|---|
| Contraste | Headless no rasteriza fuentes ni compone colores (`UI-433.md:129-131`); el HUD usa `Modulate` con alfa (`Hud.cs:125-133`) sobre cielo, estrellas, terreno y agua | Criterio de observador: leer las cinco o seis líneas del HUD y el aviso sin acercarse a la pantalla; ninguna línea se pierde contra el fondo claro (día, agua, nubes) | Nada sobre relación de contraste, daltonismo ni brillo de pantalla: no hay cifra y no se va a inventar |
| Tamaño efectivo de la fuente | Se mide el rectángulo con la fuente del tema (`Hud.cs:204-209`), no el glifo rasterizado ni el DPI del sistema; los tamaños declarados son 17, 15 y 13 px lógicos (`Hud.cs:123-131`) | Ver si la franja de 13 px se lee a R-A y a R-C, donde queda en 9,75 px (`UI-433.md:83-86`) | No hay tamaño físico ni nitidez medidos: sólo la lectura del observador en su pantalla |
| Respuesta a la entrada | `CLICTEST` y `MIXEDTEST` inyectan eventos por `Input.ParseInputEvent` (`SelfTest.Click.cs:203-245`, `SelfTest.Flight.cs:1371`): no hay teclado ni ratón reales | Pulsar cada tecla del paso 8 y el Alt+clic del paso 7 con el dispositivo real, incluido el foco de la ventana al volver de otra aplicación | Nada sobre repetición de tecla, distribución del teclado, IME, gamepad ni el mapeo DPI a píxeles reales |
| Orden de capas y oclusión | Ninguna escena imprime el orden de dibujo ni el z-order de las capas | Mirar pausa sobre HUD sobre renderer, y el aviso sobre el mundo, en los estados ricos del paso 6 | No hay prueba automática de oclusión; si dos textos se pisan, sólo lo dice una captura |
| Aspecto de estirado | `window/stretch/aspect` no está declarado en `project.godot:22-24`: se conoce el modo `canvas_items`, no qué pasa al cambiar la relación de aspecto | Achicar la ventana a R-C y ver si aparecen barras negras o si la imagen se estira | No se sabe hasta verlo; no se puede deducir de las constantes del proyecto |

## 5. Recuento

- **16 filas** de comprobación (`V1` a `V16`), una por pantalla o interacción.
- **9 filas con salida literal registrada** en el árbol: V1, V3, V5, V6, V7, V9, V10, V13, V16.
- **6 filas con sólo la forma impresa** por la escena, sin cifra registrada: V2, V4, V8, V11, V12, V15.
- **1 fila sin ninguna medición**: V14, resolución y escala.
- **16 de 16** tienen algo que sólo se ve en ventana.
- **13 de las 26 escenas** no dibujan interfaz y no aportan fila.
- **0 filas verificadas en ventana**: no existe todavía la corrida que produce la tabla de §3.4.

## 6. Qué impide declarar C08 cerrado

1. **No hay corrida con ventana.** Las 26 escenas se ejecutan con `--headless`
   (`verify.ps1:603-604` y `:666-667`); ninguna rasteriza y ninguna recorre el paso 1 al
   13 de §3.3. La evidencia de cierre que falta es la tabla de §3.4 devuelta por quien haga la
   ventana, no otro documento de preparación.
2. **Cinco coberturas no tienen medición posible con lo que hay** (§4): contraste, tamaño
   efectivo de fuente, respuesta real a la entrada y orden de capas. Se declaran; no se cierran
   con una estimación.
3. **Seis hallazgos de `UI-433.md` siguen abiertos** y la ventana los va a mostrar: R1, el
   aviso del HUD sobre la telemetría (`Hud.cs:124` contra 321 px medidos); R3, el aviso del
   menú sobre dos botones (`Menu.cs:135` contra `:96-105`); R6, castellano con la interfaz en
   inglés (`Main.cs:3117`, `:3440`); R7, etiqueta de pieza en 190 px (`Editor.cs:1723`);
   R8, 3,9 de 30 filas de teclas (`SettingsPanel.cs:223`, `:519`); R4, sin envoltura ni caso de
   nombre largo (`Hud.cs:393-402`, `Main.cs:305`). Si el criterio de aceptación los incluye,
   C08 no cierra hasta corregirlos; si no, hay que decir cuál queda fuera y por qué.
4. **Las cifras de `UI-433.md` son del 30/11.** R2 y R5 ya están cerrados y varias citas se
   movieron (§0): cerrar C08 citando ese documento tal cual es cerrar con evidencia vencida.

## Key Learnings

- El headless mide rectángulos con la fuente real del tema: geometría y texto sí; contraste,
  tamaño físico y píxeles, no. Por eso 9 filas tienen cifra y las 16 igual necesitan la ventana.
- Trece de las 26 escenas no dibujan interfaz: el inventario de pantallas son trece, y de ellas
  sólo cuatro (menú, HUD, pausa y vista del sistema) tienen hoy una salida literal registrada; el
  resto sólo tiene la forma impresa.
- `--resolution` no sirve para verificar la escala: `Menu.cs:43` aplica el ajuste guardado
  al abrir y pisa la línea de comandos. La resolución se cambia en Ajustes y la confirma la línea
  `Aplicado:`.
