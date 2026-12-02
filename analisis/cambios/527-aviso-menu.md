# 527 — el aviso del menu medido contra la columna de botones (C08 R3)

Item 527, hallazgo R3 de `analisis/UI-433.md`. El aviso `menu.noSave` estaba en
un `y` fijo (`0,42 * 720 + 190 = 492,4`) y la columna de botones arrancaba en
`302,4`: el aviso caia dentro de la banda de la columna y tapaba los dos ultimos
botones. `--menu-test` no imprimia el rectangulo del aviso, asi que nada lo
detectaba. Esta unidad lo mide en la escena y lo apoya debajo de la columna.

## Veredicto: se cruzaban

Los botones todavia no estan distribuidos dentro de `_Ready` (el contenedor
ordena en el frame siguiente), asi que la escena mide la banda de cada columna:
el rectangulo del contenedor cubre sus botones y sus separaciones, y cruzarlo de
mas es la forma conservadora de cruzar un boton. Las dos bandas y el aviso son
rectangulos reales, no derivados de constantes.

`text
antes   MENUTEST aviso x=440..840 y=492..552 columna x=510..770 y=302..586 ejemplos x=790..1050 y=302..418 separacion=-94 toca=True sin_tocar=False
antes   MENUTEST FALLIDO                                        (codigo de salida 1)
despues MENUTEST aviso x=440..840 y=537..597 columna x=510..770 y=237..521 ejemplos x=790..1050 y=237..353 separacion=16 toca=False sin_tocar=True
despues MENUTEST OK                                             (codigo de salida 0)
`

Las dos coordenadas del cruce: el aviso `y=492..552` contra la columna
`y=302..586`, con `x=440..840` sobre `x=510..770`. Los **94 px** son la distancia
del borde superior del aviso (492) al borde inferior de la columna (586): el
aviso entra 94 px dentro de la banda. Su borde inferior (552) queda **34 px** por
encima de ese borde inferior. Las casillas de la columna -44 px
de boton y 4 px de separacion, derivadas y no medidas, boton de 44 px en
`Menu.cs:264`- son `494,4..538,4` (quinto: «Dificultad») y `542,4..586,4`
(sexto: «Salir»). El aviso tapa la quinta completa y los primeros 10 px de la
sexta.

**Corrección del 01/12/2026 (ítem 541, `REVISION-535.md` #12).** La frase decía
que «el aviso termina **94 px** antes que la columna». No: los 94 px son la
separación del borde **superior** del aviso (492) contra el inferior de la columna
(586), y el aviso termina **34 px** antes (586 - 552). La cifra era correcta; la
palabra, no.

## La correccion y el margen elegido

`_status` se apoya sobre el alto que la columna pide
(`rowsTop + column.GetCombinedMinimumSize.Y + 16`), que es la cifra que no
envejece si el menu suma un boton. La separacion es de **16 px**: 4 px de
contorno por cada caja (2 x 4) mas 8 px de aire real; con 8 los contornos se
tocan aunque las cajas no se crucen (la misma regla del 526).

Las columnas pasan de `0,42` a `0,33` del alto. No es estetica: con las columnas
donde estaban, apoyar el aviso debajo deja el borde inferior en 662,4 y el
margen del menu baja de 108 a 57 px (medido, no derivado):

`text
0,42    MENUTEST geometria ancho=740/1280 alto=555/720 margen=57 entra=True
0,33    MENUTEST geometria ancho=740/1280 alto=490/720 margen=108 entra=True
`

Con `0,33` el bloque conserva el margen minimo de 108 px (el de arriba), el
ancho no se mueve y sobran 122 px abajo; el unico campo que crece es `alto`,
479 -> 490, porque el aviso ocupa una banda propia en vez de estar encima de la
columna.

## Fragmentos

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--menu-test`, despues de `MENUTEST geometria`
antes: `MENUTEST geometria ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST dificultad medida
despues: `MENUTEST geometria ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST aviso x=<n>..<n> y=<n>..<n> columna x=<n>..<n> y=<n>..<n> ejemplos x=<n>..<n> y=<n>..<n> separacion=<px> toca=<bool> sin_tocar=<bool>`, `MENUTEST dificultad medida
comando: Godot... --headless --path game -- --menu-test
conflicto: `analisis/cambios/492-teclas-aviso.md` cita la misma fila; los dos fragmentos se aplican en la misma pasada
`

`text
archivo: PRUEBAS.md
donde: bloque de muestra `MENUTEST` de «Que vigilan `--menu-test` y `--design-test`»
antes: MENUTEST naves_ejemplo=<id>=<piezas>/True esperadas=<n> piezas_ok=<bool>,<id>=<piezas>/True esperadas=<n> piezas_ok=<bool>
MENUTEST OK
despues: MENUTEST naves_ejemplo=<id>=<piezas>/True esperadas=<n> piezas_ok=<bool>,<id>=<piezas>/True esperadas=<n> piezas_ok=<bool>
MENUTEST aviso x=<n>..<n> y=<n>..<n> columna x=<n>..<n> y=<n>..<n> ejemplos x=<n>..<n> y=<n>..<n> separacion=<px> toca=<bool> sin_tocar=<bool>
MENUTEST OK
comando: Godot... --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: seccion «Que vigilan `--menu-test` y `--design-test`», antes del bloque de muestra
antes: falta el parrafo
despues: El aviso de la linea de estado no puede tapar un boton. Como los botones no estan distribuidos dentro de `_Ready` (el contenedor ordena en el frame siguiente), la escena mide la banda de cada columna -el rectangulo del contenedor cubre sus botones y sus separaciones-, imprime las dos bandas y el aviso con sus coordenadas, y exige dos cosas: que el aviso no se cruce con la banda de la columna principal ni con la de ejemplos, y que quede al menos 16 px debajo del borde inferior de la columna (4 px de contorno por cada caja mas 8 px de aire). Antes el aviso estaba en un `y` fijo (492,4) dentro de la banda de botones (302,4..586,4) y se dibujaba encima de «Dificultad» y «Salir»: `separacion=-94 toca=True`.
comando: Godot... --headless --path game -- --menu-test
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: seccion 0, fila de R3 del cuadro de vigencia
antes: | R3, el aviso del menú se dibuja encima de dos botones | **Abierto** | `Menu.cs:135` (0,42·720+190 = 492) contra la columna `Menu.cs:96-105` y el botón de 44 px (`Menu.cs:223`) |
despues: | R3, el aviso del menú se dibuja encima de dos botones | **Cerrado**: el aviso se apoya debajo del alto que pide la columna y `--menu-test` mide los dos rectángulos | `Menu.cs:149-151` (`rowsTop + column.GetCombinedMinimumSize.Y + 16`); `MENUTEST aviso x=440..840 y=537..597 columna x=510..770 y=237..521 ejemplos x=790..1050 y=237..353 separacion=16 toca=False sin_tocar=True`; el cruce anterior era `y=492..552` contra `y=302..586`, `separacion=-94 toca=True` |
comando: Godot... --headless --path game -- --menu-test
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: seccion 0, fila de R5 del cuadro de vigencia
antes: `SelfTest.Pause.cs:197-199`; `Menu.cs:194-196`; `SelfTest.Screens.cs:968-971`; `Editor.cs:846-853`
despues: `SelfTest.Pause.cs:197-199`; `Menu.cs:210-212`; `SelfTest.Screens.cs:968-971`; `Editor.cs:846-853`
comando: Godot... --headless --path game -- --menu-test
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: seccion 0, parrafo «Citas de `UI-433.md` que se movieron en este árbol»
antes: `Editor.cs:1494`→`Editor.cs:1598`, `SettingsPanel.cs:78-84`→`SettingsPanel.cs:124-125` y `:260-277`.
despues: `Editor.cs:1494`→`Editor.cs:1598`, `SettingsPanel.cs:78-84`→`SettingsPanel.cs:124-125` y `:260-277`, y del menú `Menu.cs:94-105`→`Menu.cs:101-112`, `Menu.cs:133-142`→`Menu.cs:147-158` y `Menu.cs:223`→`Menu.cs:264`.
comando: Godot... --headless --path game -- --menu-test
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: tabla §1, fila V1 «Menú principal · R-A, R-B», columnas «Dato medido» y «Qué no se mide»
antes: La geometría la imprime `MENUTEST geometria ancho=.../1280 alto=.../720 margen=... entra=...` (`Menu.cs:194-196`), sin cifra registrada en el árbol
despues: La geometría la imprime `MENUTEST geometria ancho=740/1280 alto=490/720 margen=108 entra=True` (`Menu.cs:210-212`) y el no-solape del aviso `MENUTEST aviso x=440..840 y=537..597 columna x=510..770 y=237..521 separacion=16 toca=False sin_tocar=True` (`Menu.cs:235-237`), las dos medidas en `--menu-test`
comando: Godot... --headless --path game -- --menu-test
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: tabla §1, fila V1, columna «Qué no se mide»
antes: El aviso `menu.noSave` (`Localization.cs:63`) se dibuja en `Menu.cs:135` encima de la columna de botones (`Menu.cs:96-105`, botón de 44 px en `:223`): ninguna escena mide ese solape (R3).
despues: El aviso `menu.noSave` (`Localization.cs:63`) ya no se dibuja encima de la columna de botones (R3, cerrado): se apoya debajo y `--menu-test` mide el cruce. El contraste del título y del tagline con alfa 0,55 (`Menu.cs:78`, `:90`) no lo rasteriza nadie.
comando: Godot... --headless --path game -- --menu-test
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: seccion 6, punto 3, primera linea y lista de hallazgos abiertos
antes: 3. **Seis hallazgos de `UI-433.md` siguen abiertos** y la ventana los va a mostrar: R1, el
   aviso del HUD sobre la telemetría (`Hud.cs:124` contra 321 px medidos); R3, el aviso del
   menú sobre dos botones (`Menu.cs:135` contra `:96-105`); R6, castellano con la interfaz en
despues: 3. **Cinco hallazgos de `UI-433.md` siguen abiertos** y la ventana los va a mostrar: R1, el
   aviso del HUD sobre la telemetría (`Hud.cs:124` contra 321 px medidos); R6, castellano con
   la interfaz en
comando: Godot... --headless --path game -- --menu-test
conflicto: `analisis/cambios/526-aviso-telemetria.md` cierra R1 en el mismo punto; si se aplica primero, el conteo pasa a cuatro y R1 sale de la lista
`

## Citas corridas (para el padre)

La unidad agrega lineas dentro de `Menu._Ready`, entre el aviso y el bloque
`--menu-test`, y un ayudante de formato al final de la clase. Las citas de
`Menu.cs` posteriores a `:94` se corrieron:

- `Menu.cs:96-105` (columna y seis botones) → `Menu.cs:101-112`.
- `Menu.cs:133-142` (`_status` en `0,42 * alto + 190`) → `Menu.cs:147-158`.
- `Menu.cs:135` (el `y` fijo que citaba `UI-433.md:210`) → `Menu.cs:149-151`.
- `Menu.cs:175-176` (linea `MENUTEST botones`) → `Menu.cs:191-192`.
- `Menu.cs:194-196` (linea `MENUTEST geometria`) → `Menu.cs:210-212`.
- `Menu.cs:223` (boton de 44 px) → `Menu.cs:264`.
- `Menu.cs:201` (`RunScreensTest` sin `try`) → `Menu.cs:242`.

No se edito `analisis/UI-433.md`: es la auditoria del 30/11 sobre otro checkout.

## Lo que no se toco

- El ancho del aviso (400 px) y su envoltura: un aviso mas ancho que la pantalla
  es R4, otra unidad.
- `Hud*.cs` y `SelfTest.Hud.cs` (R1, item 526).
- `PRUEBAS.md` y `analisis/C08-VERIFICACION-VISUAL.md`: los aplica el padre desde
  estos fragmentos.
