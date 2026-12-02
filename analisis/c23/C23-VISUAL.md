# C23 — Lista visual XAG: legibilidad, resoluciones, idiomas y foco

Ítem 639 · adelanto de C23-A · 01/12/2026 · worktree `ors-c22-guion`.

Unidad **de preparación, no de aceptación**: no califica, no modificó código ni pruebas y
**no ejecutó Godot**. Cada fila dice qué se mide, con qué instrumento y qué veredicto se
espera; el veredicto real se escribe en ventana, no acá.

**Regla de instrumento.** Una fila no se aprueba por lo que se ve, sino por lo que se
**mide**: línea numérica de una bandera de escena, o captura del rectángulo de cliente
tomada con `CopyFromScreen` (`C08-VENTANA-RESULTADO.md:15-19`). «Se lee bien» no es
evidencia.

---

## 1. Legibilidad

### 1.1 Tamaño efectivo de fuente

Todos los tamaños son constantes en el código; **no hay control de tamaño de texto ni de
escala de interfaz** entre los ajustes que ofrece el panel (volumen, calor, warp,
paracaídas, silencio, pantalla completa, resolución, idioma y teclas:
`SettingsPanel.cs:40-53`, `:159-229`).

| Pantalla | Tamaños declarados (px lógicos) | Evidencia |
| --- | --- | --- |
| HUD: telemetría / aviso / franja / bitácora | 17 / 15 / 13 / 13 | `Hud.cs:152-164` |
| Menú: título / subtítulo / lema / botones | 42 / 19 / 12 / 18 | `Menu.cs:65`, `:77`, `:89`, `:268` |
| Menú: encabezado de ejemplos y aviso | 14 / 14 | `Menu.cs:126`, `:157` |
| Ajustes: título / filas / valor aplicado / estado | 30 / 15 / 12 / 13 | `SettingsPanel.cs:138`, `:159`, `:222`, `:264` |
| Hub: título / bloques / saldo / filas / aviso | 30 / 20 / 18 / 14·13·12 / 12 | `Hub.cs:68`, `:74`, `:80`, `:143-151`, `:164` |
| Pausa: título / botones / estado | 34 / 17 / 13 | `PauseMenu.cs:73`, `:181`, `:93` |
| Tienda `F7`: título / filas / estado | 26 / 15 / 13 | `UpgradeShop.cs:64`, `:235`, `:90` |
| Dificultad: título / botones / ayuda | 30 / 17 / 13 | `DifficultySelector.cs:70`, `:129`, `:80` |

**Lo ya medido.** El escalado del lienzo es 1:1 a 1280x720, 1,5× a 1920x1080 y 0,75× al
achicar a 960x540; la franja de 13 px queda en **9,75 px** y sigue legible según el
observador (`C08-VENTANA-RESULTADO.md:58`). El elemento más débil del menú es el lema:
12 px con alfa 0,55, «legible pero al límite» (`:53`).

**Lo que no se midió nunca.** Tamaño físico, DPI del sistema y rasterizado del glifo: el
headless mide el rectángulo con la fuente del tema, no el píxel
(`C08-VERIFICACION-VISUAL.md:178`). No hay cifra de contraste tipográfico ni de nitidez.

### 1.2 Contraste

| Elemento | Estado | Evidencia |
| --- | --- | --- |
| Telemetría sobre cielo y terreno | Observación de observador: contraste correcto | `C08-VENTANA-RESULTADO.md:57` |
| Banda opaca detrás de la telemetría | Corte real: `#000000` dentro de la banda, `#72ADFF` fuera; negro opaco, no tinte | `:193`; `Hud.cs:215` |
| Banda del mapa: **única luminancia medida del árbol** | Luminancia compuesta en el peor caso (banda sobre blanco puro) **≤ 0,20** | `SelfTest.Hud.cs:3297-3298`, `:3347-3355` |
| Franja de controles | Alfa 0,65 sobre el fondo | `Hud.cs:160` |
| Etiquetas del mapa sobre el disco | Antes se leían sólo por el contorno negro; después del ítem 563 hay banda | `C08-VENTANA-RESULTADO.md:60`; `Hud.cs:106-118` |

**Lo que no existe:** relación de contraste numérica, daltonismo, brillo de pantalla y modo
de alto contraste. `C08-VERIFICACION-VISUAL.md:177` lo declara fuera de alcance y esta
unidad no lo estima. La cifra de 0,20 es una **luminancia compuesta**, no una relación
WCAG: no convertirla en «cumple AA».

### 1.3 Oclusión del HUD sobre la nave

El renderizador dibuja la nave en el centro exacto del viewport y la banda de telemetría es
opaca (`Hud.cs:106-118`, `:215`). Eso ya se mide, y es la única oclusión con número:

| Qué | Instrumento | Evidencia |
| --- | --- | --- |
| La banda no toca el centro de cámara (halo de 4 px) y cubre su texto | `HUDTEST franja_centro … fuera= cubre=` | `SelfTest.Hud.cs:3407-3445` |
| La nave se ve en el centro, contando píxeles de una captura del viewport | `HUDTEST franja_pixeles … nave_px= tapada=` **sólo con ventana** | `SelfTest.Hud.cs:3459-3514` |
| Sin ventana no hay medición | La corrida imprime `HUDTEST NO_MEDIDO` y **no cierra como OK** | `SelfTest.Hud.cs:3465`, `:3676-3684` |
| El aviso no se cruza con la telemetría ni con la banda | `HUDTEST aviso caso=… cruce= separacion= banda=` | `SelfTest.Hud.cs:1307-1323` |
| La banda del mapa cubre el disco y queda oscura | `HUDTEST mapa_banda … tinta= aire= ok=` | `SelfTest.Hud.cs:3374-3382` |

**Lo que sigue sin medirse:** el orden de capas pausa → HUD → renderer (ninguna escena
imprime z-order: `C08-VERIFICACION-VISUAL.md:180`), y la oclusión de cualquier otra pareja
de capas.

---

## 2. Resoluciones e idiomas

### 2.1 Resoluciones

| Dato | Valor | Evidencia |
| --- | --- | --- |
| Resoluciones ofrecidas | **5**: 1280x720, 1600x900, 1920x1080, 2560x1440, 3840x2160 | `VideoModes.cs:26-34` |
| Lienzo base y escalado | 1280x720, `canvas_items` | `game/project.godot:22-24` |
| Aspecto de estirado | **No declarado** (`window/stretch/aspect` ausente) | `game/project.godot:22-24` |
| Medido en ventana | 1280x720, 1920x1080 y 960x540 por arrastre; 1024x540 para el aspecto | `C08-VENTANA-RESULTADO.md:66` |
| Nunca medido | 1600x900, 2560x1440, 3840x2160 | `C08-VENTANA-RESULTADO.md:66`; `PRE19-J.md:231` |

**Obligatorias** (criterio de esta lista, no del código): las **cinco** que el jugador
puede elegir en Ajustes, porque están ofrecidas y ninguna tiene medición de ventana salvo
1280x720 y 1920x1080; más **960x540** como piso del escalado 0,75× y **un tamaño no 16:9**
por arrastre. **Tres de las cinco nunca se vieron.**

Defecto medido que sigue en pie: a 1920x1080 en un escritorio de 1920x1080 la ventana no se
recoloca y su franja inferior queda detrás de la barra de tareas
(`C08-VENTANA-RESULTADO.md:66`, `:94-95`).

### 2.2 Idiomas

| Dato | Valor | Evidencia |
| --- | --- | --- |
| Idiomas ofrecidos | **2**: español e inglés | `SettingsPanel.cs:21-25` |
| Texto visible | Tabla `Localization`, dos columnas | `C08-VENTANA-RESULTADO.md:65` |
| Verificado en ventana | Menú, ajustes, dificultad, HUD, pausa y editor en ES; en EN los mismos con los huecos de abajo | `:65` |

Huecos verificables por código, no por impresión:

- **El hub no pasa por la tabla**: `CARRERA`, `DESAFIOS`, `MEJORAS`, `Saldo`, `Misiones
  completadas`, `Sin carrera iniciada`, `Desafio activo` son literales
  (`Hub.cs:68`, `:74`, `:80`, `:143-151`, `:176`).
- **La tienda tampoco**: `TIENDA DE MEJORAS`, `Cerrar (F7)` y la ayuda están escritos a
  mano (`UpgradeShop.cs:60`, `:97`, `:122`).
- **Los avisos de `Main` siguen en castellano** con la interfaz en inglés
  (`C08-VENTANA-RESULTADO.md:65`), incluido el de la misión cobrada (`Main.cs:1988`).
- **Acentos inconsistentes** en castellano (`C08-VENTANA-RESULTADO.md:96-98`).

---

## 3. Foco y teclado

### 3.1 Lo que `PRE19-R` marcó como ausente y sin excluir

`C23.md:6-7` pone «foco/teclado, botones, input» en la capa automática y en la heurística
XAG. `PRE19-R` comprobó que el inventario no lo convirtió en criterio ni lo excluyó con
razón: es un hueco de la puerta, no una omisión menor (`PRE19-R.md:282-292`). Esta lista
lo levanta como criterio, que es lo que faltaba.

### 3.2 Estado del código, medido en este árbol

| Hecho | Medición | Evidencia |
| --- | --- | --- |
| Ningún archivo de `game/Scripts` maneja foco | **0 coincidencias** de `GrabFocus\|FocusMode\|FocusNeighbor\|_Input(` en los 37 archivos | comando en §5 |
| El menú no implementa entrada propia | Sólo `_Ready` | `Menu.cs:31` |
| El hub tampoco | Sólo `_Ready` | `Hub.cs:47` |
| No hay estilo de foco declarado | **0 coincidencias** de `StyleBox\|new Theme\|SetTheme` | comando en §5 |
| La entrada real sí se midió para teclas y ratón | 15 teclas una por una y Alt+clic con dispositivo real | `C08-VENTANA-RESULTADO.md:63-64` |
| Navegación por teclado: nunca medida | Ni `Tab` ni flechas en menú/hub; el camino documentado es el clic | `C08-VERIFICACION-VISUAL.md:179` |

Consecuencia, sin adorno: **la navegación sin ratón queda a cargo del foco por defecto de
Godot**, porque no hay una sola línea que lo configure o lo dibuje. Que funcione o no es
exactamente lo que hay que medir, y hoy no hay ni prueba ni corrida que lo diga. El único
defecto conocido de esta familia es de lectura, no de foco: el aviso de Alt+clic muestra
el identificador interno de la pieza (`C08-VENTANA-RESULTADO.md:99-100`).

---

## 4. La lista de comprobación

Una fila por criterio. `Veredicto esperado` es lo que el código y las mediciones previas
hacen prever; **no es un veredicto**.

### 4.1 Legibilidad y oclusión

| # | Criterio | Instrumento (`captura + medición`) | Veredicto esperado | Fuente |
| --- | --- | --- | --- | --- |
| X1 | Telemetría de 17 px legible a R-A y R-B, sin salirse del lienzo | `HUDTEST ancho=…/1280 … entra=True` + captura | **aprobado** | `C08-VENTANA-RESULTADO.md:57` |
| X2 | Franja de 13 px legible a R-A y a R-C (9,75 px) | captura a las dos escalas + `HUDTEST ancho=… alto=…` | **aprobado** | `C08-VENTANA-RESULTADO.md:58` |
| X3 | El aviso se lee entero durante sus 5 s | captura con el aviso vivo + `Hud.cs:617-622` | **aprobado**, con la reserva de lectura apurada | `C08-VENTANA-RESULTADO.md:58` |
| X4 | El lema de 12 px con alfa 0,55 se lee sin acercarse | captura a R-A | **al límite**: si el criterio es «sin acercarse», **fallido** | `C08-VENTANA-RESULTADO.md:53`; `Menu.cs:89` |
| X5 | Telemetría legible sobre cielo, terreno y agua | tres capturas en los tres fondos | **aprobado** cualitativo, sin cifra | `C08-VENTANA-RESULTADO.md:57` |
| X6 | Banda del mapa con luminancia ≤ 0,20 en el peor caso | `HUDTEST mapa_banda … tinta=…/0.20 ok=` | **aprobado** si `ok=True` | `SelfTest.Hud.cs:3298`, `:3374-3382` |
| X7 | Etiquetas del mapa legibles sobre el disco del cuerpo | captura con mapa abierto y flota de tres | **aprobado** después del ítem 563; el fallo de C08 es anterior a la banda | `C08-VENTANA-RESULTADO.md:60`; `Hud.cs:106-118` |
| X8 | La banda no tapa la nave en el centro de cámara | `HUDTEST franja_centro … fuera=True cubre=True` | **aprobado** si `fuera=True` | `SelfTest.Hud.cs:3437-3445` |
| X9 | La nave se ve en el centro, contando píxeles | `HUDTEST franja_pixeles … nave_px>0 tapada=False`, **sin `--headless`** | **aprobado**; con `--headless` es **NO_MEDIDO**, no aprobado | `SelfTest.Hud.cs:3510-3514`, `:3683` |
| X10 | El aviso no se cruza con la telemetría ni con la banda | `HUDTEST aviso … cruce=False separacion>=8 banda=False` | **aprobado** | `SelfTest.Hud.cs:1315-1323` |
| X11 | El aviso del menú no toca los botones | `MENUTEST aviso … toca=False sin_tocar=True` | **aprobado** | `Menu.cs:236-238`, `:244` |
| X12 | La paleta del editor no necesita barra horizontal y las etiquetas entran | `EDITORTEST medidas_pantalla … entra=True` + captura | **aprobado**: el scroll horizontal está deshabilitado y el ancho reserva el de la etiqueta más larga (240 px para una de 222) | `Editor.cs:1868-1884`, `:947` |
| X13 | El aviso del editor no se dibuja encima de la línea de estado | captura con un aviso y `Estado` visible | **aprobado**: el aviso es una línea propia del mismo rótulo | `Editor.cs:2346-2349` |
| X14 | Pausa: la columna entra y el velo no deja restos ilegibles | `PAUSATEST medida … entra=True` + captura | **aprobado**, con la reserva de que el velo sólo cubre la columna | `SelfTest.Pause.cs:222`; `C08-VENTANA-RESULTADO.md:59` |
| X15 | Hub: los tres bloques y las cuatro acciones entran sin solaparse | `HUBTEST medida …` + captura | **a decidir**: verificado sólo en headless; no hay fila de ventana que lo cubra | `SelfTest.Hub.cs:282`; `PRE19-J.md:226` |

### 4.2 Resoluciones e idiomas

| # | Criterio | Instrumento | Veredicto esperado | Fuente |
| --- | --- | --- | --- | --- |
| X16 | 1280x720 (R-A) sin recortes | captura + `Aplicado: Windowed 1280x720` | **aprobado** | `C08-VENTANA-RESULTADO.md:66` |
| X17 | 1920x1080 (R-B) sin reordenar y sin perder elementos | captura + `Aplicado:` | **aprobado** en el lienzo; **fallido** en la ventana: la franja queda detrás de la barra de tareas | `C08-VENTANA-RESULTADO.md:66`, `:94-95` |
| X18 | 1600x900 | captura + `Aplicado: Windowed 1600x900` | **no ejecutado**: nunca se midió | `VideoModes.cs:30`; `C08-VENTANA-RESULTADO.md:66` |
| X19 | 2560x1440 | ídem | **no ejecutado** | `VideoModes.cs:32` |
| X20 | 3840x2160 | ídem | **no ejecutado** | `VideoModes.cs:33` |
| X21 | 960x540 por arrastre: no desaparece ningún elemento | captura del menú, HUD y pausa | **aprobado** | `C08-VENTANA-RESULTADO.md:66` |
| X22 | Ventana no 16:9 (1024x540): barras negras, sin estirado | captura | **aprobado** | `C08-VENTANA-RESULTADO.md:66` |
| X23 | La línea `Aplicado:` coincide con la ventana al cambiarla | captura inmediata tras elegir 1920x1080 + `MENUTEST ajustes_video` (en headless informa el tamaño del entorno, no el de una ventana real) | **aprobado**: se reescribe al confirmar el tamaño | `SettingsPanel.cs:522-537`, `:283` |
| X24 | Interfaz en inglés en menú, ajustes, dificultad, HUD y pausa | captura de cada pantalla en EN | **fallido** por los literales que quedan en castellano | `C08-VENTANA-RESULTADO.md:65` |
| X25 | Interfaz en inglés en el hub | captura del hub en EN | **fallido por construcción**: no pasa por la tabla | `Hub.cs:68-83` |
| X26 | Interfaz en inglés en la tienda `F7` | captura de la tienda en EN | **fallido por construcción** | `UpgradeShop.cs:60`, `:97` |
| X27 | Avisos de vuelo en inglés | `F2`, `V` y un aterrizaje con la interfaz en EN | **fallido** | `C08-VENTANA-RESULTADO.md:65` |

### 4.3 Foco y teclado

| # | Criterio | Instrumento | Veredicto esperado | Fuente |
| --- | --- | --- | --- | --- |
| X28 | Llegar a **Construir un cohete** sin ratón | teclado real + captura con el foco visible | **no ejecutado** hoy: no hay código de foco ni medición previa | `Menu.cs:31`; §3.2 |
| X29 | El foco se **ve** en el botón activo | captura con foco en un botón y en otro | **no ejecutado**: no hay estilo de foco declarado | §3.2 |
| X30 | Recorrer el hub sin ratón | teclado real + captura | **no ejecutado** | `Hub.cs:47` |
| X31 | Volver a la ventana desde otra aplicación conserva la entrada | `Alt+Tab` y una tecla de vuelo | **no ejecutado** | `C08-VERIFICACION-VISUAL.md:179` |
| X32 | Las 15 teclas de vuelo responden con teclado real | pulsación real + captura del aviso | **aprobado** | `C08-VENTANA-RESULTADO.md:64` |
| X33 | `Alt`+clic sobre una pieza responde con ratón real | clic real + captura del aviso | **aprobado** | `C08-VENTANA-RESULTADO.md:63` |
| X34 | Repetición de tecla, gamepad e IME | no hay instrumento en el árbol | **fuera de alcance declarado** | `C08-VERIFICACION-VISUAL.md:179` |

---

## 5. Comandos de los conteos propios

`powershell
# Foco: 0 coincidencias en los 37 archivos de game/Scripts
Select-String -Path <repo>-worktrees\ors-c22-guion\game\Scripts\*.cs `
  -Pattern 'GrabFocus|FocusMode|FocusNeighbor|_Input\('

# Estilo de foco declarado: 0 coincidencias
Select-String -Path <repo>-worktrees\ors-c22-guion\game\Scripts\*.cs `
  -Pattern 'StyleBox|new Theme|SetTheme'

# Tamaños de fuente por pantalla
Select-String -Path <repo>-worktrees\ors-c22-guion\game\Scripts\*.cs -Pattern 'font_size'
`

---

## 6. Lo que esta lista no puede decidir

1. **Relación de contraste, daltonismo y brillo**: no hay cifra y no se inventa
   (`C08-VERIFICACION-VISUAL.md:177`).
2. **Tamaño físico del texto y DPI**: el headless mide rectángulos con la fuente del tema
   (`C08-VERIFICACION-VISUAL.md:178`).
3. **Funcionamiento del foco por defecto de Godot**: se mide en ventana; ninguna bandera
   lo imprime.
4. **Un veredicto de aceptación**: esta lista fija criterio e instrumento; aprobar C23 es
   otra unidad.

---

## Key Learnings

1. **La oclusión ya tiene número y el número tiene un «no medido» honesto.**
   `--hud-test` cuenta píxeles de la nave en el centro con ventana
   (`SelfTest.Hud.cs:3510-3514`) y en headless imprime `NO_MEDIDO` en vez de verde
   (`:3683`); una corrida headless no puede aprobar X9.
2. **Cuatro defectos de C08 ya están corregidos en este árbol:** aviso del HUD sobre la
   telemetría, aviso del menú sobre los botones, barra horizontal de la paleta y aviso del
   editor sobre la línea de estado (`Hud.cs:190-205`; `Menu.cs:236-238`;
   `Editor.cs:1868-1884`; `:2346-2349`). Los tres primeros tienen línea de medición; el
   cuarto está corregido por construcción. Citar C08 sin releer el código reporta defectos
   que no existen.
3. **Foco y teclado no tienen una sola línea de código en el juego**: 0 coincidencias de
   `GrabFocus|FocusMode|_Input(` en 37 archivos. No es un defecto demostrado, es una
   cobertura ausente que `PRE19-R` ya había marcado y que esta lista convierte en criterio
   con instrumento.
