# 494 — la pieza escalada viaja al archivo

## Problema

El diseno y la partida guardaban solo el identificador
(`VesselDesignStore.cs:44`, `SaveGame.cs:602` en la base de esta unidad) y al
releer la definicion volvia del catalogo (`:96`, `:919`). En una partida Realista
el editor coloca el motor con `isp=360` y `motor_masa=1,75`, el catalogo dice
`240` y `3,5`, y al recargar la nave perdia el escalado. El comentario de
`Editor.Scaled` lo declaraba como limite conocido.

## Decision: viajan los numeros escalados

Cada pieza escribe su ISP y su masa seca cuando difieren del catalogo; sin
diferencia no escribe nada, y un plano o una partida de Normal o Dificil ocupan
los mismos bytes que antes. No viaja la dificultad de la partida.

Razon de una linea: la regla del juego es que la dificultad se aplica **al
colocar** la pieza y que cambiar de dificultad **no reescala una nave ya
construida** (`docs/MANUAL.md:77-79`), asi que el dato que hay que conservar es
el numero que esa nave tiene, no el nivel vigente cuando se la abre.

La alternativa —reescalar al releer con la dificultad del mundo— se descarto
porque no es idempotente para las naves que no se armaron en el editor: la
partida rapida y las naves de ejemplo salen del catalogo
(`SampleVessel.Demo`, `ExampleVessels.Build*`) y no pasan por el preset, asi
que un `F5` y un `F9` en Realista les habria regalado el escalado. Esa alternativa
contradice ademas la regla del manual citada arriba.

## Compatibilidad

Un archivo viejo (sin `Isp` ni `DryMass` por pieza) abre con las cifras del
catalogo, que es lo que hacia antes de esta unidad. El formato no sube de
version: los dos campos son aditivos y opcionales, igual que el color.

## Pruebas

Diez casos nuevos en `EscalaPersistidaTests` (la suite del nucleo pasa de 992 a
1002). El rojo de ida y vuelta, antes de la unidad:

`text
Assert.Equal Failure: Values are not within 9 decimal places
Expected: 360 (rounded from 360)
Actual:   240 (rounded from 240)
`

y despues:

`text
Correctas! - Con error:     0, Superado:  1002, Omitido:     0, Total:  1002
`

## Fragmentos de documentacion

`text
archivo: PRUEBAS.md
donde: linea del total, en la seccion "Como ejecutar"
antes: Total: 986 casos en 122 suites
despues: Total: 1002 casos en 123 suites
comando: dotnet test
`

Si la unidad 493 ya subio esa linea a `992 casos en 122 suites`, el valor final
es igual el de arriba: `1002 casos en 123 suites`.

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", en orden alfabetico entre las filas de DragModelTests y EvaAttitudeTests
antes: falta la fila
despues: | `EscalaPersistidaTests` | 10 | Pieza escalada por la dificultad en el archivo: un diseno y una partida Realista vuelven con el mismo ISP y la misma masa seca con la que se guardaron, una nave mixta conserva las cifras de cada pieza, una pieza sin escala no agrega campos al archivo (plano y partida de Normal o Dificil ocupan lo mismo que antes), una partida guardada sin esos campos abre con las cifras del catalogo, una nave del catalogo en un mundo Realista no cambia al recargar y una cifra propia negativa o no finita se rechaza con su mensaje. |
comando: dotnet test --list-tests
`

El comentario de `Editor.Scaled` afirma que la copia escalada no viaja al
archivo, y desde esta unidad eso es falso. `Editor.cs` no es superficie de esta
unidad, asi que el reemplazo queda como fragmento:

`text
archivo: game/Scripts/Editor.cs
donde: comentario de Editor.Scaled, lineas 2307-2310
antes: /// frente a <c>:368-371</c>). La copia escalada vive en la instancia y no
       /// viaja al archivo: el diseno y la partida guardan el identificador
       /// (<c>VesselDesignStore.cs:44</c>, <c>SaveGame.cs:602</c>), asi que al
       /// releer la definicion vuelve del catalogo.
despues: /// frente a <c>:368-371</c>). La copia escalada vive en la instancia y
         /// viaja al archivo con sus dos cifras propias, el ISP y la masa seca
         /// (item 494): sin ese dato, al releer la definicion volvia del catalogo
         /// y la nave perdia el escalado.
comando: ninguno
`

