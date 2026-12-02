# C08 — verificación en ventana real (item 534)

Corrida del **01/12/2026** sobre `<repo>-worktrees\ors-ventana-c08`, con ventana y
entrada real (ratón y teclado del sistema), siguiendo el procedimiento de
`analisis/C08-VERIFICACION-VISUAL.md` §3.3. No se tocó código ni pruebas.

## Método, para que la evidencia se pueda repetir

- `dotnet build Ors.slnx` → `Compilación correcta`, `0 Errores`; `Ors.Game.dll`
  presente (542720 bytes, SHA256 `AC97A7CF…7C00`).
- Se apartó `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator\ajustes.json`
  (hash original `1209D06B…4C91`) para arrancar en fábrica: 1280x720 en ventana.
- Lanzamiento: `Godot_v4.7.2-stable_mono_win64_console.exe --path <worktree>\game --quit-after 200000`,
  sin `--headless`. Sin `--resolution`: la resolución se cambió desde Ajustes.
- Capturas con `CopyFromScreen` sobre el rectángulo de cliente de la ventana (no
  es una captura del motor: es lo que la ventana muestra en pantalla), más clics
  y teclas reales. Los PNG están en
  `%LOCALAPPDATA%\Temp\opencode\c08\shots\` (fuera del árbol, no se
  commitean). Cada fila nombra su archivo.
- Se restauró `ajustes.json` (hash verificado idéntico al original) y se apartaron
  `partida.json`, `desafios.json` y `diseno.json` que creó la sesión.

Veredictos: **aprobado** sólo si se observó en esta corrida; **fallido** con el
literal observado; **parcial** cuando se observó una parte del criterio y la otra
no era alcanzable en esta sesión (no equivale a aprobado); **no ejecutado** cuando
no se sembró el dato o no se llegó al paso.

## Segunda pasada (ítem 550, 01/12/2026)

Cierra las filas parciales y V16 sobre `<repo>-worktrees\ors-ventana-c08-2`.
Mismo método que la primera pasada: `dotnet build Ors.slnx` (`0 Errores`),
`Ors.Game.dll` presente (587776 bytes), ventana real sin `--headless` y
`--quit-after 200000`, clics y teclas reales, capturas en
`%TEMP%\opencode\c08-2\shots\`.

- Los ajustes del jugador estaban en `Fullscreen true 1920x1080` (los dejó
  `--menu-test`). Se pasaron a ventana `1280x720` para medir y se restauró el
  original con hash idéntico (`1209D06B…4C91`).
- Se sembraron `partida.json`, `desafios.json`, `carrera.json` y `sistema.json`
  con datos preparados; al terminar se apartaron los cuatro y la carpeta de
  usuario volvió a `ajustes.json`, `logs\` y `shader_cache\`. A las 11:20:55, con
  los procesos de esta unidad ya cerrados, apareció otra vez un `carrera.json`
  (`Funds 1398`) escrito por la unidad `ors-datos-ingles`, que corre headless
  sobre la **misma** carpeta de usuario (el nombre de proyecto Godot es el
  mismo). No se tocó: no es de esta unidad.
- Las filas que no estaban en el encargo (V8) se midieron igual: es la parcial
  que faltaba para cerrar las cuatro que dejó la primera pasada.

## Tabla V1–V16

| Fila | Pantalla · resolución | Veredicto | Lo que se vio |
|---|---|---|---|
| **V1** | Menú principal · R-A y R-B | **aprobado** | Título `ORBITAL ROCKET SIMULATOR`, lema `Construye. Despega. Explora.`, tagline `Constructor de cohetes · Simulador espacial 2D · Mecánica orbital`, los seis botones (`Construir un cohete`, `Partida rápida`, `Continuar partida`, `Ajustes`, `Dificultad`, `Salir`), `Naves de ejemplo` con `Nave de servicio` y `Carga pesada`: todas las etiquetas completas, sin solapes, dentro del lienzo. El aviso de `Continuar partida` sin partida (`Todavia no hay ninguna partida guardada.`) cae en y=549, 28 px debajo de `Salir` (termina en 521): no tapa ningún botón. A R-B todo crece 1,5x con el mismo reparto. El tagline es lo más débil del menú: 12 px con alfa 0,55, legible pero al límite. Capturas: `v1-menu-es-ra.png`, `v1-menu-aviso.png`, `v14-menu-1920.png` |
| **V2** | Selector de dificultad · R-A y R-B | **aprobado** | `DIFICULTAD`, la ayuda en una sola línea, los cuatro niveles con su descripción (`Facil`, `Normal (elegida)`, `Dificil`, `Realista`), `Semilla del terreno` con el campo `0` y `Aleatoria`, `Volver`. La marca `(elegida)` va pegada a `Normal` y no se recorta. Nada fuera del lienzo (bloque x 360..967, y 108..680). A R-B el mismo orden. Capturas: `v2-dificultad-ra.png`, `v14-dificultad-1920.png` |
| **V3** | Ajustes · R-A y R-B | **fallido** | Lo que sí: tres deslizadores, `Silenciar todo`, `Pantalla completa`, la fila de idioma, la lista de teclas que **se mueve con la rueda** (se pasó de `Subir tiempo` a `Guardar partida`), `Volver` y `Los cambios se guardan solos.` visibles. **Lo que falla**: al elegir `1920x1080` en el desplegable la ventana pasa a 1920x1080 pero la línea sigue diciendo `Aplicado: Windowed 1280x720`; sólo al cerrar y reabrir el panel dice `Aplicado: Windowed 1920x1080`. La línea no coincide con el tamaño real en el momento del cambio. Además R8 confirmado: la lista muestra 4 de 30 filas y la cuarta queda cortada a media altura por el borde de la lista, sin señal. Capturas: `v3-ajustes-ra.png`, `v3-ajustes-rueda.png`, `v14-ajustes-1920.png`, `v14-ajustes-1920-b.png` |
| **V4** | Editor · R-A | **fallido** | Paleta de 210 px, rejilla, barra de estado con `Fondos: 1200 misiones 0`, `ESTRUCTURA VALIDA: No vuela: falta un motor. Se puede lanzar igual con Enter.` y la línea de controles. Las etiquetas de los botones de 190 px se leen enteras (`Cápsula pequeña`, `Núcleo de sonda`, `Booster sólido 1x2`, `Estructura 1x1`). **Lo que falla**: la paleta **sí necesita barra horizontal** —hay una barra en y=649 que además tapa la fila de abajo (`Estructura 1x4` se ve cortada detrás de la barra)— y hay barra vertical en x=220. Segundo defecto del mismo editor: el aviso se dibuja encima de la primera línea de estado (`Color de la pieza: #3A6EBE.` sobre `Pieza: Tanque 1x2 rotacion 0°…`, ilegible la mezcla) y empuja el bloque de estado a una línea más. Capturas: `v4-editor-ra.png`, `v4-paleta-pie.png`, `v15-paso8-color1.png` |
| **V5** | Vuelo: telemetría · R-A y R-B | **aprobado** | Columna a 17 px con 9 líneas (`Altura`, `Velocidad`, `sin orbita`, `Combustible`, `Etapa`, `Modo apoyada`, `Tripulacion`, `Desafio`, `Fondos`) y, en la partida de carrera, `Tutorial`. La línea más larga (`Desafio Alcanzar 10 km: Ascender a 5 km sobre el terreno.`) termina en x=493: nada se sale del lienzo. El aviso se dibuja **debajo** de la última línea (y=301), no encima: R1 no se reproduce. Contraste correcto sobre cielo y sobre terreno. A R-B escala y sigue dentro. Capturas: `v5-vuelo-ra.png`, `v14-hud-1920.png` |
| **V6** | Vuelo: franja, aviso y bitácora · R-A, R-B y R-C | **aprobado** | Franja inferior de 5 líneas de controles (6 con EVA) entre y=600 y y=660: no toca el borde inferior (60 px libres) ni la telemetría. Aviso amarillo en y=301, legible entero, y expira solo a los ~5 s. `F1` abre la bitácora arriba a la derecha (`Bitacora: 1 de 1 muestras`, `t 0 s altura 1,51 km vel 0 m/s comb 9,00 t`, `evento 0 s aterrizaje`) y `F1` la cierra: no se solapa con la telemetría (empieza en x=988). A R-C la franja baja a 9,75 px y sigue legible. A R-B (ver V14) las dos últimas líneas de la franja quedan detrás de la barra de tareas. Capturas: `v6-bitacora-abierta.png`, `v6-bitacora-cerrada.png`, `v14-sistema-960.png` |
| **V7** | Pausa · R-A y R-C, ES y EN | **aprobado** | `PAUSA` / `PAUSED` y sus cinco entradas (`Continuar`, `Guardar partida (F5)`, `Cargar partida (F9)`, `Volver al editor`, `Menu principal`; en inglés `Resume`, `Save game (F5)`, `Load game (F9)`, `Back to editor`, `Main menu`), más una línea de estado amarilla. La columna entra con margen y nada se corta; a R-C se achica sin perder elementos. Dos observaciones: el velo de la pausa es un panel redondeado alrededor de la columna, así que el HUD y el mapa siguen a plena luz por fuera; y la línea de estado dice `Altura 1505 m` mientras la telemetría de arriba, en la misma pantalla, dice `Altura -0,0 m`. Capturas: `v7-pausa-ra.png`, `v13-pausa-en.png`, `v14-pausa-960.png` |
| **V8** | Mapa orbital (`M`) · R-A | **fallido** | Con una flota sembrada de tres naves apoyadas en tres tramos secos (ángulos −3,05, 0,52 y 2,22) el mapa dibuja las tres marcas separadas y la activa se distingue: la de `Nave 1` es un disco blanco relleno (`#E6EBF2`) y las otras dos son anillos grises (`#81858D`). Las etiquetas del item 530 se ven: `Tierra` junto al disco y `Nave 1` sobre la marca activa. **Lo que falla**: el disco llega hasta x≈430 y pasa por debajo de la telemetría; `Desafio Alcanzar 10 km: Ascender a 5 km sobre el terreno.` (y=216) y `Tutorial 1/4: Despegue - Enciende el motor…` (y=270) se leen sólo por el contorno negro sobre el azul claro `#73ADFF`. Captura: `f-mapa-flota.png` |
| **V9** | Vista del sistema (`V`) · R-A y R-B | **aprobado** | Tierra en el centro con su anillo blanco de foco y la Luna abajo a la derecha, distinguible por tamaño y color; las dos dentro del lienzo en R-A y en R-B, con las órbitas cruzándolo. Capturas: `v9-vista-sistema-ra.png`, `v14-sistema-1920.png` |
| **V10** | Carrera en el HUD · R-A | **aprobado** | Con `desafios.json` sembrado con los tres desafíos cumplidos, el HUD marca el progreso guardado: `Desafio Volver a la superficie: completado`. `Fondos: 1200 creditos` antes del vuelo y `Fondos: 1398 creditos` después del amerizaje: la cifra sube 198 al acreditar el premio. La escena escribió `carrera.json` con `"Funds": 1398` y `"CompletedMissions": 1`. El editor, abierto con `E` en la misma sesión, muestra `Fondos: 1398 misiones 1`: la misma cifra que el HUD, leída del mismo archivo. Capturas: `s2400-paracaidas.png` (1200), `s2400-amerizaje.png` (1398), `s2400-editor-fondos.png` |
| **V11** | Alt+clic sobre una pieza · R-A | **aprobado** | Con una nave con paracaídas en el aire (2,27 km) y el ratón real: Alt+clic sobre el `Paracaídas 2×1` → `Paracaídas 2×1: Desplegar paracaídas.` y la telemetría pasa a `Paracaidas: 1 desplegado area efectiva 0,60 m2 apertura parcial`. La coordenada era la de la pieza: el Alt+clic anterior, unos píxeles más abajo, cayó en la cápsula y mostró `Cápsula pequeña: la pieza Cápsula pequeña#3 no tiene una acción disponible en vuelo`. Las otras dos mitades del criterio (`sin Alt` no pasa nada; a 200 px `No hay ninguna pieza de la nave en ese punto.`) se observaron en la primera pasada por el mismo `ActivatePartAtClick`. Capturas: `s2400-paracaidas.png`, `s-paracaidas.png` |
| **V12** | Teclas de vuelo · R-A | **aprobado** | Con el teclado real, una por una: `F2` → `Audio silenciado` / `Audio activado`; `V` → `Vista del sistema` y cambia la vista; `M` → mapa (cambia la vista, sin aviso); `P` → `[piloto automatico]` en la telemetría; `T` → `tiempo x2`; `coma` → `tiempo x1`; `R` → tiempo real; `Tab` → `Destino: Luna (sin orbita valida para planificar)` y abre el mapa; `N` → `Para planificar hace falta estar en una orbita.`; `Q` → `La nave no tiene motores con cardan.`; `F5` → `Partida guardada en %USERPROFILE%/…/partida.json`; `F9` → `Partida cargada.`; `F4` → `La nave no tiene tripulante adentro: la capsula vacia no responde a los controles.`; `E` → editor con la misma nave; `Esc` → pausa. Cada tecla produjo su aviso o su cambio de estado. Observación: `F4` se rechaza por falta de tripulante mientras la telemetría sigue diciendo `Tripulacion 1/1 a bordo`, en la misma pantalla. Capturas: `k-p.png`, `k-t.png`, `k-tab.png`, `k-n.png`, `k-q.png`, `k-f5-guardar.png`, `k-f9-cargar.png`, `k-f4-revertir.png`, `k-e-editor.png` |
| **V13** | Idioma ES/EN · R-A | **fallido** | En inglés quedan bien el menú (`Build a rocket`, `Quick start`, `Continue game`, `Settings`, `Difficulty`, `Quit`, `Example ships`, `Service ship`, `Heavy lift`), Ajustes (`SETTINGS`, `Applied: Windowed 1920x1080`, `Changes save themselves.`), Dificultad (`Easy`, `Medium (chosen)`, `Hard`, `Realistic`, `Terrain seed`, `Random`), la pausa (`PAUSED`, `Resume`, `Save game (F5)`, `Load game (F9)`, `Back to editor`, `Main menu`) y los encabezados del HUD (`Altitude`, `Speed`, `no orbit`, `Fuel`, `Stage`, `Mode landed`, `Fins`, `Funds: 1200 credits`). **Quedan en castellano**: `Tripulacion 1/1 a bordo`, `Desafio Alcanzar 10 km: Ascender a 5 km sobre el terreno.`, `Tutorial 2/4: Ascenso - Asciende por encima de los 1000 m de altura.`, el aviso de despegue `Despegue — listo.`, `Audio activado`/`Audio silenciado` (`F2`), `Vista del sistema` (`V`) y la línea de estado de la pausa `Altura 1505 m velocidad 0 m/s sin orbita`. Capturas: `v13-menu-en.png`, `v13-ajustes-en.png`, `v13-dificultad-en.png`, `v13-hud-en.png`, `v13-f2-en.png`, `v13-v-en.png`, `v13-pausa-en.png` |
| **V14** | Resolución y escala · R-A, R-B y R-C | **aprobado** | R-A 1280x720 con lienzo 1:1; R-B 1920x1080 con todo a 1,5x y el mismo reparto (menú, dificultad, HUD, vista del sistema: nada se reordena); R-C 960x540 con todo a 0,75x y **ningún elemento perdido** (el menú conserva sus seis botones, la franja baja a 9,75 px y sigue legible). Aspecto de estirado, medido con una ventana que no es 16:9 (1024x540): aparecen **barras negras** a los costados, la imagen no se estira. Defecto de la ventana: al aplicar 1920x1080 en un escritorio de 1920x1080 la ventana mide 1080 de cliente más barra de título y **no se recoloca ni se recorta al área de trabajo**, así que su franja inferior (últimas dos líneas de la franja de controles, `Back`/`Saved.` de Ajustes) queda detrás de la barra de tareas. Capturas: `v14-menu-1920.png`, `v14-ajustes-1920-visible.png`, `v14-hud-1920.png`, `v14-sistema-1920.png`, `v14-menu-960.png`, `v14-sistema-960.png`, `v14-aspecto-1024x540.png` |
| **V15** | Color por pieza y capas · R-A | **aprobado** | Dos tanques del mismo tipo con color propio, en vuelo: el de arriba `#C0504D` y el de abajo `#3A6EBE`, distinguibles a simple vista, con la cápsula en el color del catálogo. Agua: con la nave amerizada en un tramo de 325 m de hondura (ángulo 0) y el zoom al mínimo, la pantalla muestra, de arriba abajo, cielo → `#194D94` (agua) → `#211F1C` (terreno) al fondo: el mar cubre el terreno que queda bajo el nivel del mar hasta el fondo marino, y el terreno se ve por debajo. Capturas: `b-mar-color.png`, `b-mar-bajo.png` |
| **V16** | Nombres largos · R-A | **aprobado** | Sembrado `sistema.json` con `Luna` → `Base Lunar Internacional de Investigacion Cientifica, Abastecimiento y Operaciones de Largo Plazo` (97 caracteres) y `Tierra` → `Tierra Madre del Programa Orbital Internacional de Exploracion`, y una partida con la nave `Transbordador Orbital de Carga Pesada y Abastecimiento de la Estacion Internacional` (83). Con `Tab`, la línea de telemetría `Destino Base Lunar …: sin plan (h...` y el aviso `Destino: Base Lunar … (sin orbita valida para plani...` se recortan con `...` y terminan en x≈1008 y x≈1215 de 1280. En el mapa las tres etiquetas quedan dentro del lienzo: la del destino apoyada en el borde izquierdo en (0,4), la de la nave hasta x≈1278 y `Tierra Madre …` hasta x≈1253; ninguna se sale. Observación: la etiqueta del destino cae encima de la primera línea de telemetría y la de la nave toca el borde derecho sin margen. Capturas: `c-destino-largo.png`, `c-vuelo-largos.png` |

## Defectos observados que la ventana dejó a la vista

1. **`Aplicado:` miente al cambiar de resolución** (V3). Elige 1920x1080, la ventana
   ya mide 1920x1080 y la línea sigue diciendo 1280x720 hasta reabrir el panel.
2. **La paleta del editor necesita barra horizontal y la barra tapa una fila**
   (V4). R7 confirmado: barra en y=649 sobre `Estructura 1x4`.
3. **El aviso del editor se dibuja encima de la primera línea de estado** (V4):
   `Color de la pieza: #3A6EBE.` sobre `Pieza: Tanque 1x2 rotacion 0°…`.
4. **La lista de teclas de Ajustes corta una fila a media altura** (V3): R8
   confirmado en ventana, 4 de 30 filas y la cuarta cortada.
5. **El disco del mapa se mete bajo la telemetría** (V8): el texto se salva por el
   contorno negro, con contraste bajo.
6. **El corrimiento de etiquetas del mapa no evita el HUD** (V8/V16). El recorte
   al lienzo ya funciona —con el nombre largo de 97 caracteres la etiqueta del
   destino queda apoyada en (0,4) sin cortarse—, pero cae encima de la primera
   línea de telemetría; en la primera pasada `Luna` quedaba además cortada por el
   borde superior.
7. **Castellano con la interfaz en inglés, y más de lo que decía el documento**
   (V13): tripulación, desafío, tutorial, aviso de despegue, `F2`, `V` y la línea
   de estado de la pausa.
8. **`Altura` con dos valores en la misma pantalla** (V7): `-0,0 m` en la
   telemetría y `1505 m` en la pausa.
9. **`F4` se rechaza por falta de tripulante mientras la telemetría dice
   `Tripulacion 1/1 a bordo`** (V12).
10. **La ventana no se ajusta al área de trabajo** (V14): a 1920x1080 en un
    escritorio de 1920x1080 la franja inferior queda detrás de la barra de tareas.
11. **Acentos inconsistentes en la interfaz en castellano**: `Fácil`, `Difícil`,
    `Dificultad térmica` llevan acento; `Menu principal`, `Espanol`,
    `Dificultad de paracaidas`, `Fisica hasta` no.
12. **El aviso de Alt+clic muestra el identificador interno** (V11):
    `la pieza Tanque 1×2#2 no tiene una accion disponible en vuelo`.
13. **La velocidad de impacto cuenta la co-rotación del cuerpo** (V10/V15). La
    Tierra gira en 43200 s y la superficie se mueve a 46,03 m/s en ese radio,
    pero `FlightSimulator.cs:773` toma `impactSpeed = _rigidBody.Velocity.Magnitude`
    sin descontar la velocidad de la superficie. Un descenso vertical de 10 m/s
    se juzga a 47 m/s: sobre tierra se ve `IMPACTO A 47 m/s: la nave se destruyo`
    con la telemetría diciendo `Descenso: 10 m/s terminal 10 m/s casi terminal` y
    `Velocidad 47 m/s (vertical -10 horizontal 46)`. Sobre agua el multiplicador
    de 3 salvó el casco (amerizó), pero el golpe arrancó motor y tanque: la masa
    pasó de `9,90 t` a `4,40 t`. Con esto, ningún aterrizaje pagable sobre un
    cuerpo con atmósfera y rotación sobrevive al contacto.
14. **El botón `Carrera` del menú principal no está traducido** (V13/V1, fuera de
    las filas de esta pasada). Con la interfaz en inglés el menú muestra
    `Build a rocket`, `Quick start`, `Continue game`, **`Carrera`**, `Settings`,
    `Difficulty`, `Quit`: son siete botones, no los seis de la primera pasada, y
    el nuevo quedó en castellano. Captura: `a-menu.png`.

## Qué queda pendiente para cerrar C08

1. **Las dieciséis filas tienen veredicto** después de las dos pasadas: 12
   aprobadas (V1, V2, V5, V6, V7, V9, V10, V11, V12, V14, V15, V16) y 4 fallidas
   (V3, V4, V8, V13). Ninguna queda parcial ni sin ejecutar.
2. **V8 sigue fallido** por el disco del mapa sobre la telemetría (defecto 5);
   la parte de flota ya está medida.
3. **Los catorce defectos de arriba**: el 13 (impacto con la co-rotación) es el
   único que bloquea una mecánica completa —sin él no hay aterrizaje pagable en
   Tierra— y el resto son de texto, capas y ventana. Si el criterio de aceptación
   de C08 los incluye, C08 no cierra hasta corregirlos; si no, hay que decir cuál
   queda fuera y por qué.

## Key Learnings

- La ventana no desmiente la geometría medida en headless: desmiente los textos
  que headless no compone. Lo que se rompió acá (la línea `Aplicado:` vencida, el
  aviso del editor sobre el estado, la etiqueta `Luna` en la esquina) no lo ve
  ninguna escena, y las cuatro filas que el documento daba por aprobables sólo con
  forma impresa aparecieron con defectos reales.
- El informe de preparación estaba vencido en dos puntos que cambian el veredicto:
  las etiquetas del mapa ya existen (item 530) y los avisos del menú y del HUD ya
  no se solapan (items 527 y 526). Citar `C08-VERIFICACION-VISUAL.md` tal cual
  lleva a marcar como abierto lo que está cerrado y como inexistente lo que se ve.
- La verificación con ventana cuesta más por la entrada que por el motor: navegar
  menús, pintar dos tanques y recorrer quince teclas son ~60 acciones reales, y la
  mitad del tiempo se va en comprobar que el clic cayó donde debía.

### Segunda pasada

- Sembrar el estado es lo que faltaba, no la pericia: un `partida.json` en el aire,
  un `desafios.json` con pasos cumplidos y un `sistema.json` con nombres largos
  abrieron las cinco filas que la primera pasada no pudo montar. La fila dejó de
  ser parcial porque el dato existía, no porque el observador mirara mejor.
- El clic real necesita el zoom como parte de la maniobra: a 2 km de altura la
  nave mide menos de un píxel por metro, y con `+` hasta 64× se ve y se acierta.
  La coordenada se calcula con el centro de masa (`4,5 − 1,87 m` sobre el centro
  de pantalla), no se busca a ojo.
- El defecto más caro de esta pasada no era de interfaz: el impacto se mide con la
  velocidad inercial, que sobre la Tierra incluye los 46 m/s de la rotación. Cualquier
  aterrizaje largo se destruye, y el premio de carrera sólo se pudo cobrar
  amerizando. Un número de física que la pantalla muestra bien puede estar
  midiendo otra cosa.

## Tercera pasada (ítem 570, 01/12/2026)

Confirma en ventana los cuatro arreglos que la segunda pasada dejó medidos a
ciegas (ítems 543, 544, 555, 562 y 563) sobre
`<repo>-worktrees\ors-ventana-c08-3`. Esta unidad **no cambió código**: sólo
midió e informó.

Método, para que se pueda repetir:

- `dotnet build <repo>-worktrees\ors-ventana-c08-3\Ors.slnx` →
  `Compilación correcta`, `0 Errores`, `1 Advertencia(s)`; `Ors.Game.dll`
  presente (607232 bytes, SHA256 `83D34EE8…E647`).
- `ajustes.json` del jugador estaba en `Fullscreen true 1920x1080` y
  `UiLanguage 1` (inglés). Se pasó a `Fullscreen false 1280x720` conservando el
  idioma y la dificultad, y al cerrar se restauró byte a byte: SHA256
  `1209D06B3CD60F79D28E43F02CDE490CB1FB8513EBBF374454690F2104184C91`, idéntico
  al original y a la copia de respaldo.
- Se usaron **tres sesiones** de ventana, una escena por vez, sin `--headless` y
  con `--quit-after 200000`: la primera con la flota sembrada (V8, V3, V4, V13),
  la segunda con una nave descendiendo (aterrizaje) y la tercera para el aviso
  del editor. `Get-Process Godot*` dio **0** antes de cada lanzamiento y **0** al
  cerrar las tres. Cierres por `Quit` del menú, nunca `Stop-Process`.
- `partida.json`, `desafios.json`, `carrera.json` y `sistema.json` se apartaron a
  `%TEMP%\opencode\c08-3\respaldo\` y se devolvieron con hash idéntico
  (`CBA20AFB…C997`, `3735EEF0…F099`, `C9EEEFA5…8450`, `094A45BF…B72A`).
- Capturas con `CopyFromScreen` sobre el rectángulo de cliente, más clics, rueda
  y teclas reales. Los PNG están en `%TEMP%\opencode\c08-3\shots\` (fuera del
  árbol, no se commitean).
- `dotnet test` con el `.csproj` absoluto: `Superado: 1078, Total: 1078`.

| Comprobación | Pantalla · resolución | Veredicto | Literal observado | Captura |
|---|---|---|---|---|
| **V8** — el disco del mapa bajo la telemetría | Mapa `M` con tres naves apoyadas · 1280x720 | **aprobado** | Tres marcas separadas: la activa es un disco blanco relleno junto a `Nave 1` (641,406) y las otras dos son anillos grises (662,321 y 676,386). La banda de la telemetría es opaca: el rectángulo medido es x 0..732, y 0..288 y dentro de él el píxel es `#000000` —muestras (700,250), (600,200) y (400,150)— mientras que un píxel justo fuera, sobre el disco del cuerpo, es `#72ADFF` (736,180). El texto cae entero sobre negro: `Challenge Return to the surface: complete` (y=215, termina en x=723) y `Tutorial 1/4: Liftoff - Ignite the engine and lift off: the ship stops resting on the ground.` (y=269). En vuelo sin mapa la misma banda da `#000000` en (700,250) contra `#0E1E3D` en (760,20): es del HUD y no del mapa. | `r1-mapa.png`, `crop-mapa.png`, `r1-mapa-zoomout2.png`, `r1-vuelo.png` |
| **V3** — el rótulo `Aplicado:` sin reabrir | Ajustes · 1280x720 → 1920x1080 → 1280x720 | **aprobado** | De entrada dice `Applied: Windowed 1280x720`. Al elegir `1920x1080` en el desplegable la ventana pasa a `ventana cliente=1920x1080 origen=320,150` y la línea dice **en el acto** `Applied: Windowed 1920x1080`, sin cerrar ni reabrir el panel; al volver a `1280x720` la línea dice `Applied: Windowed 1280x720` con la ventana de nuevo en 1280x720. La lista de teclas se mueve con la rueda real: de `Time warp up`/`Time warp down`/`Real time` a `Real time`/`Revert`/`Save game`. `Back` y la línea `Saved.` se ven sin desplazar. | `r1-ajustes.png`, `r1-aplicado-1920.png`, `r1-ajustes-rueda.png`, `r1-aplicado-1280-b.png` |
| **V4** — la paleta sin barra sobre `Estructura 1x4` | Editor · 1280x720 | **aprobado** (con el defecto 3 abierto en la misma pantalla) | La paleta mide 240 px y **no tiene barra horizontal**: sólo la vertical en x=249. Los botones muestran la etiqueta entera (`Cápsula pequeña`, `Núcleo de sonda`, `Booster sólido 1×2`, `Tubería de combustible 1×1`, `Torre de escape 1×2`) y `Estructura 1×4` queda a media altura en la posición inicial y **entera tras una muesca de rueda** (y=174). El aviso ya no se superpone a la primera línea de estado, pero imprime un escape literal: ver defecto 1 de esta pasada. | `r1-editor.png`, `r1-paleta-abajo.png`, `r3-aviso-color.png`, `crop-aviso.png` |
| **V13** — la interfaz en inglés | Menú, ajustes, vuelo y pausa · 1280x720 | **fallido** | **Lo que 543 y 555 cerraron, y se vio en esta pasada**: `Crew 1/1 aboard`, `Challenge Return to the surface: complete`, `Tutorial 1/4: Liftoff - Ignite the engine and lift off: the ship stops resting on the ground.`, `Liftoff — ready.`, `Audio on` (`F2`), `System view` (`V`), `PAUSED` con `Resume`, `Save game (F5)`, `Load game (F9)`, `Cheats`, `Back to editor`, `Main menu`, y la línea de estado `Altitude 1502 m speed 0 m/s no orbit`. Las cinco cadenas del encargo (`Desafio`, `Tutorial`, `Despegue — listo`, `Audio activado`, `Vista del sistema`) ya no aparecen. **Lo que sigue en castellano**: el botón `Carrera` del menú; la bitácora `Bitacora: 8 de 30 muestras` con sus renglones `t 22 s altura 1,59 km vel 47 m/s comb 4,50 t`; y el motivo del editor `STRUCTURE INVALID: La nave no tiene piezas.` | `r1-menu.png`, `r1-vuelo.png`, `r1-f2.png`, `r1-vista.png`, `r1-despegue.png`, `r1-pausa.png`, `r2-bitacora.png`, `r1-editor.png` |
| **Aterrizaje** — el impacto contra la superficie | Vuelo, descenso con paracaídas sobre tierra seca · 1280x720 | **aprobado** | Con el paracaídas sembrado desplegado y la nave a 300 m del suelo: `Altitude 285,1 m`, `Descent: 9 m/s terminal 10 m/s braking`, `Speed 45 m/s (vertical -9 horizontal 44)` y `Parachutes: 1 deployed effective area 6,00 m2 full deployment`. Al tocar: `Mode landed`, `Speed 0 m/s`, `Fuel 4,50 t mass 9,40 t`, `[damage: Tanque 1×2 19%]`, sin línea `IMPACT`, y la bitácora cierra con `event 30 s landed`. La velocidad inercial sigue siendo 45-47 m/s y ya no destruye la nave; en la segunda pasada la misma condición daba `IMPACTO A 47 m/s: la nave se destruyo`. | `r2-descenso-inicio.png`, `r2-descenso-mitad.png`, `r2-bitacora.png` |

### Defectos que esta pasada deja con línea

1. **Escape literal en la barra de estado del editor** (V4, sustituye al defecto 3
   de la segunda pasada). Con un aviso activo la primera línea dice
   `Part color: #3A6EBE.`nPart: Cápsula pequeña  rotation 0°  symmetry on  unlocked…`:
   el `\n` está escrito como  `n  de PowerShell en código C#. Línea:
   `Editor.cs:2212` (`_notice + "`n"`). El aviso ya no tapa el estado —el defecto
   original no se reproduce— pero el separador se imprime.
2. **La bitácora no pasa por la tabla de textos** (V13). `Hud.Log.cs:51`
   (`LogHeader = "Bitacora: "`), `:61-62` (renglón `t … altura … vel … comb …`),
   `:103` (`sin muestras`) y `:107` (`de N muestras`) son literales castellanos
   escritos en la escena; con la interfaz en inglés sólo los eventos salen
   traducidos (`event 30 s landed`). Captura: `r2-bitacora.png`.
3. **El motivo de naves vacía sí viaja del núcleo en castellano** (V13):
   `STRUCTURE INVALID: La nave no tiene piezas.` con la interfaz en inglés. El
   texto nace en `src/Ors.Core/Parts/PartStructure.cs:90` y `Editor.cs:2193`
   concatena `report.Errors` sin traducirlo, mientras `editor.launch.missing` sí
   está en la tabla. Captura: `r1-editor.png`.
4. **El botón `Carrera` sigue en castellano** (V13, defecto 14 de la segunda
   pasada, sin cambios). El menú en inglés muestra `Build a rocket`, `Quick
   start`, `Continue game`, **`Carrera`**, `Settings`, `Difficulty`, `Quit`.
   Captura: `r1-menu.png`.
5. **Siguen abiertos, sin cambio, R8 y el doble valor de altura**: la lista de
   teclas muestra 3,5 filas de 30 y la cuarta (`Rewe…`) queda cortada por el
   borde inferior (`r1-ajustes.png`); y la pausa dice `Altitude 1502 m` mientras
   la telemetría de la misma pantalla dice `Altitude 0,0 m` (`r1-pausa.png`).

### Cierre de la pasada

`Get-Process Godot*` vacío al terminar (0). Los cinco archivos de usuario
restaurados con hash idéntico al del inicio. `dotnet test` del `.csproj`
absoluto: `Correctas! - Con error: 0, Superado: 1078, Omitido: 0, Total: 1078`.

### Key Learnings (tercera pasada)

- La banda opaca era la decisión correcta y la ventana la confirma en los dos
  sentidos: sin mapa el texto se lee sobre el cielo, y con mapa el disco se corta
  en seco en el borde de la banda (`#000000` dentro, `#72ADFF` afuera).
- El arreglo que se midió a ciegas puede traer su propio defecto de una línea:
  mover el aviso del editor a su propia línea usó  `n  en vez de `\n`, y eso
  sólo lo ve una captura con un aviso activo.
- Un aterrizaje a 9 m/s con 45 m/s de velocidad inercial ya no destruye la nave;
  el aterrizaje pagable sobre la Tierra existe. Lo que queda es texto: la
  bitácora, el botón `Carrera` y el motivo de naves vacía.

## Cuarta pasada (ítem 574, 01/12/2026)

Cierra las tres cadenas que la tercera pasada dejó en castellano, ya cableadas en
el ítem 572, sobre `<repo>-worktrees\ors-ventana-v13`. Esta unidad **no
cambió código**: sólo midió en ventana y escribió este informe y
`analisis/cambios/574-ventana-v13.md`.

Método, para que se pueda repetir:

- `dotnet build <repo>-worktrees\ors-ventana-v13\Ors.slnx` → `Compilación
  correcta`, `0 Errores`, `1 Advertencia(s)`; `Ors.Game.dll` presente (613888
  bytes, SHA256 `AA99ABD0C15B6F826BE3541C9DD3070660D80576AD9407558490BC396CDEDAFA`).
- `ajustes.json` del jugador estaba en `Fullscreen true 1920x1080`, `UiLanguage 1`
  (inglés). Se pasó a ventana `1280x720` conservando el resto y al cerrar se
  restauró byte a byte: SHA256
  `1209D06B3CD60F79D28E43F02CDE490CB1FB8513EBBF374454690F2104184C91`, idéntico al
  original y a la copia de respaldo. `partida.json`, `desafios.json`,
  `carrera.json` y `sistema.json` se apartaron y se devolvieron con hash idéntico
  (`CBA20AFB…C997`, `3735EEF0…F099`, `C9EEEFA5…8450`, `094A45BF…B72A`).
- Una sola sesión de ventana, sin `--headless` y con `--quit-after 200000`;
  `Get-Process Godot*` dio **0** antes de lanzar y **0** al cerrar. Cierre por
  `Salir` del menú, nunca `Stop-Process`.
- Capturas con `BitBlt` sobre el rectángulo de cliente (1280x720 en (320,150)),
  más clics y teclas reales. Los PNG están en `%TEMP%\opencode\v13\shots\` (fuera
  del árbol, no se commitean).
- `dotnet test` con el `.csproj` absoluto: `Correctas! - Con error: 0, Superado:
  1080, Omitido: 0, Total: 1080`.

| Punto | Pantalla · resolución | Veredicto | Literal observado | Captura |
|---|---|---|---|---|
| **1. Botón `Carrera` en inglés** | Menú principal · 1280x720 | **aprobado** | `Build a rocket`, `Quick start`, `Continue game`, **`Career`**, `Settings`, `Difficulty`, `Quit`; `Example ships`, `Service ship`, `Heavy lift`. Donde la tercera pasada leía `Carrera` ahora dice `Career` | `v13-menu-en.png` |
| **2. Bitácora en inglés** | Vuelo con `F6` a órbita y `F1` · 1280x720 | **aprobado** en el encabezado y el renglón; el vacío queda **no ejecutado** (abajo) | `Log: 7 of 7 samples`; renglón `t 6 s   altitude 100,00 km   speed 1531 m/s   fuel 18,00 t`; `events: 3`; `event 0 s landed`, `event 0 s orbit reached`. Ninguna palabra en castellano en el panel | `v13-bita-f3.png` |
| **3. Motivo de la nave vacía en inglés** | Editor abierto con `Build a rocket`, sin piezas · 1280x720 | **aprobado** | `STRUCTURE INVALID: The ship has no parts.` (en la tercera pasada: `STRUCTURE INVALID: La nave no tiene piezas.`) | `v13-editor-vacio-en.png` |
| **4. Español intacto** | Menú, bitácora y editor · 1280x720 | **aprobado** | `Carrera`; `Bitacora: 8 de 9 muestras` con `t 1 s   altura 100,00 km   vel 1531 m/s   comb 54,00 t` y `evento 0 s aterrizaje` / `evento 0 s orbita alcanzada`; `ESTRUCTURA INVALIDA: La nave no tiene piezas.`. Los cuatro literales son los de antes del 572, sin una coma cambiada | `v13-menu-es.png`, `v13-bitacora-es.png`, `v13-editor-vacio-es.png` |

### El único elemento que la ventana no pudo mostrar

El vacío de la bitácora (`Log: no samples`) **no es alcanzable en un vuelo real**
y por eso queda **no ejecutado**, no aprobado ni fallido. La primera muestra se
registra en el primer fotograma: `Main.cs:920` llama `_telemetry.TryRecord(_sim)`
en cada `_Process` y `TelemetryRecorder.TryRecord`
(`src/Ors.Core/Telemetry/TelemetryRecorder.cs:197-204`) agrega la muestra cuando
`Samples.Count == 0`. El camino en pantalla queda así: al abrir `F1` el vuelo ya
tiene una muestra (`Log: 1 of 1 samples`, literal observado en
`v13-bitacora-en.png`), y para llegar a cero habría que romper esa primera
muestra, cosa que el juego no ofrece. La cadena en inglés está en la tabla
(`src/Ors.Core/Text/Localization.cs:752`, `"no samples"`) y el `HUDTEST
ingles_vuelo` del 572 la mide en headless (`texto="... Log: no samples..."`);
lo que este informe **no** puede decir es que se haya leído en esta ventana.
En castellano pasa lo mismo (`Bitacora: sin muestras`).

### Cierre de la pasada

Con esta pasada, **V13 aprueba** y no queda ninguna fila de C08 fallida: V13 era
la única que la tercera pasada mantenía abierta. Los defectos 2, 3 y 4 de esa
pasada (bitácora fuera de la tabla, motivo del núcleo en castellano, botón
`Carrera`) quedan cerrados en ventana; siguen abiertos, sin cambios y fuera de
este encargo, R8 (la lista de teclas corta una fila), el doble valor de altura de
la pausa y los acentos inconsistentes del castellano.

`Get-Process Godot*` vacío al terminar (0). Los cinco archivos de usuario con
hash idéntico al del inicio. `dotnet test` del `.csproj` absoluto: `Correctas! -
Con error: 0, Superado: 1080, Omitido: 0, Total: 1080`.

### Key Learnings (cuarta pasada)

- Una cadena cableada en la tabla se confirma leyéndola, no deduciéndola: el
  `HUDTEST` ya daba `Log: 8 of 30 samples` en verde y aun así había que ver el
  panel sobre el cielo para cerrar la fila.
- El único texto que ninguna ventana puede mostrar es el de un estado que dura
  menos de un fotograma: el vacío de la bitácora nace muerto porque la primera
  muestra se registra antes de que el panel se dibuje.
- La bitácora no crece parada en el suelo: con la nave apoyada el tiempo de
  simulación no avanza y el panel se queda en `1 of 1 samples`; hizo falta `F6`
  (salto a órbita) para tener renglones con tiempos distintos.
