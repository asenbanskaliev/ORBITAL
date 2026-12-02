# 530 — el ancla del mapa y el solape de etiquetas

Item 530, hallazgo #2 de `analisis/REVISION-525.md` (`defecto`) y deuda #8 (el
mismo defecto por el otro lado).

## Que se midio primero

Dos mediciones nuevas en `--hud-test`, cada una con su familia:

- `mapa_ancla`: distancia entre el borde del disco del cuerpo central y el
  rectangulo de su nombre, medida contra el disco que el renderizador cuenta
  (`WorldRenderer.MapDiscFor`). Tope propio de la escena: 12 px, literal a
  proposito, para que subir `MapLabelBodyGap` no mueva la asercion.
- `mapa_solape`: parejas de etiquetas separadas por menos que el margen
  declarado (`MapLabelMargin`, 2 px), con la cuenta del propio renderizador
  (`WorldRenderer.MapLabelGap`), y el hueco minimo observado.

Tres casos, porque el ancla y el solape dependen de la escala y del angulo:

| caso | que pone | por que |
|---|---|---|
| `orbita` | nave a 200 km sobre la Tierra, en el +X del mundo | el caso que ya media la linea `mapa` |
| `borde` | destino en `Near_Earth_Asteroid` | el nombre se corre hacia adentro del viewport |
| `superficie` | nave apoyada en el `+Y` del mundo | el unico angulo en que las dos etiquetas caen a la misma altura |

### Lo que se observo, antes de tocar el dibujo

`text
HUDTEST mapa_ancla orbita=4,0 borde=4,0 superficie=4,0 tope=12 declarada=4,0 ok=True
HUDTEST mapa_solape orbita=0 borde=0 superficie=1 hueco=0,0 margen=2,0 ok=False
HUDTEST FALLIDO
exit=1
`

**El nombre no flotaba.** A 4,0 px del borde del disco en los tres casos: el
ancla que la revision midio como "dos calculos separados" da el mismo numero que
el disco porque las dos copias de la cuenta coinciden hoy. Lo que si fallaba es
el solape: con la nave apoyada sobre el punto del disco donde el mapa escribe el
nombre, las dos etiquetas arrancan a 2,5 px una de la otra, a la misma altura, y
el texto de la nave tapa el final del de la Tierra. En `orbita` el hueco es de
206,2 px porque la nave esta 84 px mas lejos del centro que el borde del disco.

## La correccion

1. **Un solo calculo de ancla.** `MapDiscFor(size)` devuelve centro, radio y
   escala del disco del cuerpo central. Lo llaman `DrawMap` (para pintar el
   disco) y `BuildMapLabels` (para anclar el nombre), y la escena lo lee para
   medir. Mover el disco mueve su nombre: no queda una copia de la escala.
   `MapScale` sigue existiendo como la cuenta de pixeles por metro, ahora con un
   solo consumidor por vista.
2. **Cero solape con margen declarado.** `AddMapLabel` ubica el rectangulo con
   `PlaceMapLabel`: primero el ancla recortada al viewport; si se pisa con una
   etiqueta ya puesta, el texto baja por debajo de su marca, despues sube y por
   ultimo se corre a los costados, con paso de alto del texto mas el margen. El
   criterio es el orden escrito: abajo es el lado por el que el mapa ya crece, y
   una nave apoyada deja libre lo de abajo. Si el viewport no tiene ningun hueco
   libre el texto queda en su ancla, y la escena lo delata como solape: solo
   alcanza a un viewport mas chico que sus propios textos.

Verde:

`text
HUDTEST mapa_ancla orbita=4,0 borde=4,0 superficie=4,0 tope=12 declarada=4,0 ok=True
HUDTEST mapa_solape orbita=0 borde=0 superficie=0 hueco=2,0 margen=2,0 ok=True
HUDTEST OK
exit=0
`

El hueco minimo queda en el margen declarado exacto: la etiqueta de la nave en
la superficie se apoya 2 px debajo del nombre de la Tierra y no lo toca.

### Mutacion

`text
WorldRenderer.cs  BuildMapLabels: disc.Radius + MapLabelBodyGap -> disc.Radius * 1.5f
  HUDTEST mapa_ancla orbita=66,1 borde=66,1 superficie=108,0 tope=12 declarada=4,0 ok=False
  HUDTEST mapa_solape orbita=0 borde=0 superficie=0 hueco=3,5 margen=2,0 ok=True
  HUDTEST FALLIDO
  exit=1
`

Sin el desplazamiento (el estado previo, pegado arriba) el rojo es `mapa_solape
superficie=1`: las dos mediciones muerden por su lado.

## PRESERVE

- `HUDTEST mapa` no cambia: la linea mide recuento, nombres y encaje, y sigue
  imprimiendo lo mismo (`etiquetas=3/3 fuera=0... ok=True`).
- `BuildMapLabels` conserva el recorte al viewport y el orden de las etiquetas
  (cuerpo, destino, nave): el nombre del cuerpo se ubica primero, asi que es el
  que nunca se desplaza.
- `MapLabels` y `MapLabel` no cambian de forma. `MapScale` no cambia de formula.

## Fragmentos para `PRUEBAS.md`

> **Ya aplicado en `PRUEBAS.md`** el 01/12/2026 (item 541): las partes de este
> archivo que van a ese documento ya estan ahi, una sola vez y con la cifra
> medida. No se aplican otra vez.

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--hud-test`
antes:..., `redaccion`, `mapa`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`
despues:..., `redaccion`, `mapa`, `mapa_ancla`, `mapa_solape`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`
comando: godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: seccion "Que emite `--hud-test`", primer parrafo (cifras de lineas y familias)
antes: Las 45 lineas con prefijo `HUDTEST ` se reparten en veinticinco familias, mas la linea final
  `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
  `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
  que devuelve 45 lineas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
  agrupando la captura por primer token, devuelve veinticinco familias:
  `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: Las 51 lineas con prefijo `HUDTEST ` se reparten en treinta familias, mas la linea final
  `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
  `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
  que devuelve 51 lineas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
  agrupando la captura por primer token, devuelve treinta familias:
  `acople=6, ancho=3, anclaje=1, aviso=2, bitacora=1, bitacora_ancho=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1, mapa_ancla=1, mapa_solape=1, nombres=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

**Correccion del 01/12/2026 (item 541).** Este `despues` decia **49 lineas y 28
familias** y su lista omitia `nombres`, la familia que agrego el 528. Medido con
el comando de arriba, el arbol tiene **51 lineas en 30 familias**: las 49 que
proponia esta unidad, mas `nombres` (528) y `bitacora_ancho` (537). Con el 528 ya
aplicado, el estado que deja esta unidad sola es **50/29**. La nota de abajo
tambien estaba corrida por el mismo motivo: antes de este cambio el arbol tenia
**48 lineas en 27 familias**, no 47/26.

Nota: el arbol ya traia **48** lineas y **27** familias antes de este cambio (la
familia `aviso=2` y `nombres=1` no figuraban en la cifra vencida de 45/25). Esta
unidad solo suma `mapa_ancla=1` y `mapa_solape=1`.

`text
archivo: PRUEBAS.md
donde: tabla de familias de `--hud-test`, fila nueva despues de `mapa`
antes: falta la fila
despues: | `mapa_ancla` | 1 | `orbita=<n> borde=<n> superficie=<n> tope=<n> declarada=<n> ok=<bool>`, con la distancia en px entre el borde del disco del cuerpo central y el rectangulo de su nombre en los tres casos, el tope de la escena, el margen que declara el renderizador y el veredicto |
comando: godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: tabla de familias de `--hud-test`, fila nueva despues de `mapa_ancla`
antes: falta la fila
despues: | `mapa_solape` | 1 | `orbita=<n> borde=<n> superficie=<n> hueco=<n> margen=<n> ok=<bool>`, con las parejas de etiquetas que quedan a menos del margen en cada caso, el hueco minimo observado en px y el margen declarado |
comando: godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: seccion "Que vigila `--hud-test`", despues de la vineta de bitacora
antes: falta la vineta
despues: - Etiquetas del mapa: sobre un renderizador real en modo mapa se piden las etiquetas con el viewport del jugador y se miden dos cosas ademas del recuento. El ancla: el rectangulo del nombre del cuerpo central tiene que quedar a `WorldRenderer.MapLabelBodyGap` del borde del disco que el propio renderizador cuenta (`MapDiscFor`), con un tope de 12 px que es literal de la escena para que subir ese margen no mueva la asercion; se mide en tres casos, orbita, destino fuera del encuadre y nave apoyada, para que el ancla siga al disco cuando cambia la escala. El solape: con la misma cuenta que el renderizador usa para desplazar (`MapLabelGap`), ninguna pareja de etiquetas puede quedar a menos de `MapLabelMargin`; el caso de la nave apoyada sobre el punto del disco donde el mapa escribe el nombre es el que separaba los dos textos por 2,5 px y dejaba uno encima del otro.
comando: godot --headless --path game -- --hud-test
`
