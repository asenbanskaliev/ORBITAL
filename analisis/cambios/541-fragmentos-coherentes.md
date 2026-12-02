# Item 541 — los fragmentos de la tanda, aplicados en una sola pasada

Cierra los hallazgos #5 y #12 de `analisis/REVISION-535.md`. `PRUEBAS.md` se
edito una sola vez con el estado final del arbol; los fragmentos de 526, 528, 530
y 537 para ese archivo quedan **consumidos** y no se aplican otra vez.

## La cifra medida

Comando documentado, corrido en este arbol el 01/12/2026:

`text
Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'   -> 51 lineas
Select-String... -Pattern 'GD.Print\(\$"HUDTEST (\w+)' agrupado por primer token   -> 30 familias
acople=6, ancho=3, anclaje=1, aviso=2, bitacora=1, bitacora_ancho=1, booster=1,
carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1,
ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1,
mapa_ancla=1, mapa_solape=1, nombres=1, paracaidas=1, piezas=1, piloto=1,
redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1
`

La lista suma 51 y la tabla de `PRUEBAS.md` suma 51 en 30 filas. La corrida
observada en este arbol (`--hud-test`, 01/12/2026) emitio 50 lineas de familia,
30 familias y `HUDTEST OK` con codigo 0: las 50 son las 51 del archivo menos
`acople FALLA`, que es condicional (`game/Scripts/SelfTest.Hud.cs:1807`). El
conjunto de familias de la corrida es igual al del archivo, sin diferencias.

## Que quedo en `PRUEBAS.md`

- Fila de `--hud-test` de la tabla de banderas: 30 familias, con `bitacora_ancho`,
  `mapa_ancla`, `mapa_solape`, `aviso` y `nombres`.
- Parrafo del conteo: 51 lineas / treinta familias, y la aclaracion de las 50 de
  una corrida normal.
- Tabla de familias: 30 filas, 51 en la columna de lineas. `aviso` despues de
  `piezas`; `bitacora_ancho`, `nombres`, `mapa_ancla` y `mapa_solape` despues de
  `mapa`, en el orden en que las imprime la escena.
- Vinetas: `Aviso y telemetria` despues de la de telemetria; `Nombres largos`,
  `Etiquetas del mapa` y `Bitacora recortada` despues de la de bitacora.

## Fragmentos consumidos

| fragmento | partes de `PRUEBAS.md` ya aplicadas |
|---|---|
| `526-aviso-telemetria.md` | fila de banderas, fila `aviso`, vineta |
| `nombres-largos-hud.md` (528) | fila de banderas, parrafo del conteo, filas `aviso` y `nombres`, vineta |
| `530-etiquetas-mapa.md` | fila de banderas, parrafo del conteo, filas de mapa, vineta |
| `537-bitacora-tope.md` | fila de banderas, parrafo del conteo, fila `bitacora_ancho`, vineta |

`527-aviso-menu.md` no toca `--hud-test`: sus fragmentos de `PRUEBAS.md` (fila de
`--menu-test`, bloque de muestra y parrafo) **siguen pendientes**, con el
conflicto que el propio fragmento declara contra `492-teclas-aviso.md`.

## Por que la fila es una sola

526, 528, 530 y 537 escribian la misma fila y el mismo parrafo con el mismo
`antes`, y 537 ademas decia que su texto "reemplaza" al de los otros. Aplicados
en una pasada, el primero que entra deja a los demas sin `antes` y el conteo se
puede duplicar. Ahora la fila y el parrafo son uno y salen de la medicion.

## Key Learnings

- Cuatro unidades que escriben el mismo parrafo con el mismo `antes` no son cuatro
  fragmentos: son un conflicto que nadie declaro.
- Un `despues` que suma una familia puede seguir mal si la base que uso ya estaba
  atrasada; la unica cifra que manda es la que se mide.
