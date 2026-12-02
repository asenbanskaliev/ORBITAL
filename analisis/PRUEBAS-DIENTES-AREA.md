# Pruebas dientes de la suite del area frontal

Item 404. `FrontalAreaTests` era la unica suite sin fila de auditoria en
`tools/cobertura-mutacion.ps1` (106 de 107). Nacio en el item 401 (area por
pieza) y crecio en el 403 (union geometrica de siluetas). Pasa de **7 a 8
pruebas**: la octava (`LaSilueta_NoDependeDeLaPosicionEnLaRejilla`) ancla los dos
extremos del intervalo proyectado, que ninguna prueba tocaba porque todas las
piezas estaban en coordenadas no negativas.

Metodo por fila: (1) una edicion de una linea en `src/`; (2) `dotnet test
tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter
"FullyQualifiedName~FrontalAreaTests"`; (3) restauracion por copia byte a byte y
comparacion de SHA-256 contra el archivo leido antes de mutar; (4) las filas se
volvieron a correr contra el archivo de prueba final, asi que todas las lineas
citadas son las del arbol que queda. **24 mutaciones distintas, 57 aplicaciones y
57 restauraciones con SHA-256 identico.**

## Tabla

`rama` es la rama del nucleo que la prueba mira; `corrida` cita la linea de la
aserción que fallo, con el archivo de prueba final (`FrontalAreaTests.cs` salvo
la fila 22).

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | FrontalAreaTests | `DosPiezasEnFila_NoDuplicanElArea` | `ThermalModel.cs:455` el tramo final se suma al cerrar la union | `:455` `return total + (max - min);` → `return total;` | FALLO en `:42` | `Expected: 1 (rounded from 1)` / `Actual: 0 (rounded from 0)` | muerde |
| 2 | FrontalAreaTests | `DosPiezasEnFila_NoDuplicanElArea` | `ThermalModel.cs:427-430` la guarda del conjunto vacio | `:427` `if (spans.Count == 0)` → `if (spans.Count < 0)` | FALLO en `:47`, aserción nueva | `System.ArgumentOutOfRangeException: Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index')` | muerde |
| 3 | FrontalAreaTests | `DosPiezasLadoALado_SumanElArea` | `ThermalModel.cs:177` solo las piezas unidas aportan silueta | `:177` `if (part.Attached)` → `if (true)` | FALLO en `:67`, aserción nueva | `Expected: 1 (rounded from 1)` / `Actual: 2 (rounded from 2)` | muerde |
| 4 | FrontalAreaTests | `DosPiezasLadoALado_SumanElArea` | `ThermalModel.cs:450` los tramos separados se acumulan | `:450` `total += max - min;` → `total = max - min;` | FALLO en `:75`, aserción nueva | `Expected: 3 (rounded from 3)` / `Actual: 2 (rounded from 2)` | muerde |
| 5 | FrontalAreaTests | `ElAreaCreceLinealmenteConElAncho` | `Vessel.cs:242` el coeficiente de forma 0,5 | `:242` `FrontalShapeCoefficient = 0.5;` → `= 0.6;` | FALLO en `:85` | `Expected: 0,5 (rounded from 0,5)` / `Actual: 0,59999999999999998 (rounded from 0,59999999999999998)` | muerde |
| 6 | FrontalAreaTests | `ElAreaCreceLinealmenteConElAncho` | `Vessel.cs:269` el area es el coeficiente por la longitud expuesta | `:269` `FrontalShapeCoefficient * ThermalModel.ExposedLength(this, flowAxisLocal)` → `ThermalModel.ExposedLength(this, flowAxisLocal)` | FALLO en `:85` | `Expected: 0,5 (rounded from 0,5)` / `Actual: 1 (rounded from 1)` | muerde |
| 7 | FrontalAreaTests | `ElEjeDelFlujo_EligeLaSilueta` | `ThermalModel.cs:399` se proyecta sobre el lateral, no sobre el flujo | `:399` `Vec2d lateral = axis.Perpendicular;` → `Vec2d lateral = axis;` | FALLO en `:102` | `Expected: 1 (rounded from 1)` / `Actual: 4 (rounded from 4)` | muerde |
| 8 | FrontalAreaTests | `ElEjeDelFlujo_EligeLaSilueta` | `ThermalModel.cs:170` el eje se normaliza antes de proyectar | `:170` `SqrMagnitude > 1e-12` → `SqrMagnitude > 1e12` | FALLO en `:103` | `Expected: 4 (rounded from 4)` / `Actual: 1 (rounded from 1)` | muerde |
| 9 | FrontalAreaTests | `ElEjeDelFlujo_EligeLaSilueta` | `ThermalModel.cs:172` el eje nulo cae a la cola | `:172` `: Vec2d.Up;` → `: Vec2d.Right;` | FALLO en `:106`, aserción nueva | `Expected: 1 (rounded from 1)` / `Actual: 4 (rounded from 4)` | muerde |
| 10 | FrontalAreaTests | `ElEjeDelFlujo_EligeLaSilueta` | `ThermalModel.cs:404-410` los cuatro vertices del rectangulo | la lista de cuatro vertices → solo `(MinX, MinY)` y `(MaxX, MaxY)` | FALLO en `:111`, aserción nueva | `Expected: 2,8660000000000001 (rounded from 2,8660000000000001)` / `Actual: 1,1339999999999999 (rounded from 1,1339745962155612)` | muerde |
| 11 | FrontalAreaTests | `ElEjeDelFlujo_EligeLaSilueta` | `ThermalModel.cs:412` la proyeccion usa el eje lateral | `:412` `Vec2d.Dot(corner, lateral)` → `corner.X` | FALLO en `:103` | `Expected: 4 (rounded from 4)` / `Actual: 1 (rounded from 1)` | muerde |
| 12 | FrontalAreaTests | `ElEjeDelFlujo_EligeLaSilueta` | `ThermalModel.cs:437` la union arranca en el primer intervalo | `:437` `double min = spans[0].Min;` → `double min = 0.0;` | FALLO en `:102` | `Expected: 1 (rounded from 1)` / `Actual: 0 (rounded from 0)` | muerde |
| 13 | FrontalAreaTests | `LaRotacionDeLaPieza_CambiaLaSilueta` | `Vessel.cs:278` el area de reposo llega por la cola | `:278` `FrontalArea(Vec2d.Up)` → `FrontalArea(Vec2d.Right)` | FALLO en `:125` | `Expected: 1 (rounded from 1)` / `Actual: 4 (rounded from 4)` | muerde |
| 14 | FrontalAreaTests | `LaRotacionDeLaPieza_CambiaLaSilueta` | `PartStructure.cs:14` la rotacion impar intercambia ancho y alto | `:14` `if (part.Rotation % 2 == 1)` → `if (part.Rotation % 2 == 1 && false)` | FALLO en `:126` | `Expected: 4 (rounded from 4)` / `Actual: 1 (rounded from 1)` | muerde |
| 15 | FrontalAreaTests | `DosPiezasDesplazadas_SumanSoloLoQueNoSeSolapa` | `ThermalModel.cs:444` dos intervalos que se solapan se unen | `:444` `span.Min <= max + epsilon` → `span.Min < max - 1.0` | FALLO en `:142` | `Expected: 1,5 (rounded from 1,5)` / `Actual: 2 (rounded from 2)` | muerde |
| 16 | FrontalAreaTests | `DosPiezasDesplazadas_SumanSoloLoQueNoSeSolapa` | `ThermalModel.cs:446` el extremo conserva el maximo | `:446` `max = System.Math.Max(max, span.Max);` → `max = span.Max;` | FALLO en `:149`, aserción nueva | `Expected: 2 (rounded from 2)` / `Actual: 1,5 (rounded from 1,5)` | muerde |
| 17 | FrontalAreaTests | `LaPilaMinima_ExponeLaUnionDeSusSiluetas` | `ThermalModel.cs:432` los intervalos se ordenan por su inicio | `:432` comparador `left.Min.CompareTo(right.Min)` → `0` | FALLO en `:165` | `Expected: 1,5 (rounded from 1,5)` / `Actual: 0,5 (rounded from 0,5)` | muerde |
| 18 | FrontalAreaTests | `LaPilaMinima_ExponeLaUnionDeSusSiluetas` | `ThermalModel.cs:413` el extremo izquierdo es el minimo | `:413` `min = System.Math.Min(min, across);` → `min = System.Math.Max(min, across);` | FALLO en `:165` | `Expected: 1,5 (rounded from 1,5)` / `Actual: -∞ (rounded from -∞)` | muerde |
| 19 | FrontalAreaTests | `LaPilaMinima_ExponeLaUnionDeSusSiluetas` | `ThermalModel.cs:414` el extremo derecho es el maximo | `:414` `max = System.Math.Max(max, across);` → `max = System.Math.Min(max, across);` | FALLO en `:165` | `Expected: 1,5 (rounded from 1,5)` / `Actual: -∞ (rounded from -∞)` | muerde |
| 20 | FrontalAreaTests | `LaSilueta_NoDependeDeLaPosicionEnLaRejilla` | `ThermalModel.cs:401` el minimo arranca en mas infinito | `:401` `double min = double.PositiveInfinity;` → `double min = 0.0;` | FALLO en `:184` | `Expected: 1 (rounded from 1)` / `Actual: 2,5 (rounded from 2,5)` | muerde |
| 21 | FrontalAreaTests | `LaSilueta_NoDependeDeLaPosicionEnLaRejilla` | `ThermalModel.cs:402` el maximo arranca en menos infinito | `:402` `double max = double.NegativeInfinity;` → `double max = 0.0;` | FALLO en `:185` | `Expected: 2 (rounded from 2)` / `Actual: 2,5 (rounded from 2,5)` | muerde |
| 22 | BalanceMarginTests | `PilaMinima_CruzaElDesafioDeDiezKilometrosConMargenPositivo` | `FlightSimulator.cs:526` el eje del aire se lleva al marco local de la nave | `:526` `airVelocity.Normalized.Rotate(-_rigidBody.Angle)` → `airVelocity.Normalized` | FALLO en `BalanceMarginTests.cs:249` | `el margen sobre los 10 km se movió del valor vigilado: 834 m contra 9449 m de referencia, desvío -8615 m fuera de ±150 m (altura máxima 10834 m, masa cargada 9,97 t contra 9,97 t de referencia, delta-v 1530 m/s)` | muerde |

La fila 22 no la mira `FrontalAreaTests`: el cableado del eje vive en el paso del
simulador y la suite del area es unitaria. Se corre con la suite completa, que
baja a 814 de 816 (`Ascenso_CoheteDeDosEtapas_AlcanzaOrbita` es la otra roja), y
la corrida literal de arriba es la de `--filter "FullyQualifiedName~BalanceMarginTests"`.

Las mutaciones de las filas 15 y 17 tambien dejan roja otra prueba del mismo
grupo: la guarda de `:444` (fila 15) mueve `LaPilaMinima` de 1,5 a 2,5 en `:165`,
y el orden de `:432` (fila 17) deja `DosPiezasLadoALado` en 1,0 en `:61` y
`DosPiezasDesplazadas` en 1,0 en `:142`. Se atribuyeron a la prueba donde la rama
es la regla y no a un efecto lateral.

## Las ramas que no caían y su aserción

Ocho mutaciones dejaron la suite en verde **7 de 7** —el tamano de la suite
entonces— antes de escribir la aserción. Todas se volvieron a correr despues: las
ocho estan en la tabla, en rojo.

| # | rama | aserción agregada | por qué no caía |
|---|---|---|---|
| 2 | `ThermalModel.cs:427` guarda del conjunto vacio | `FrontalAreaTests.cs:47` `Assert.Equal(0.0, Ship.DragArea, 6)` | ninguna prueba construia una nave sin piezas |
| 3 | `ThermalModel.cs:177` filtro de piezas unidas | `FrontalAreaTests.cs:63-67` dos tanques lado a lado con `Parts[1].Attached = false` | ninguna prueba desprendia una pieza |
| 4 | `ThermalModel.cs:450` acumulacion de tramos | `FrontalAreaTests.cs:69-75` tres tanques con hueco: 2 + 2 + 2 m | con una sola separacion el tramo final se suma igual; hacen falta tres franjas |
| 9 | `ThermalModel.cs:172` eje nulo | `FrontalAreaTests.cs:106` `hull.FrontalArea(Vec2d.Zero)` = 1,0 | ninguna prueba pasaba el vector nulo |
| 10 | `ThermalModel.cs:404-410` los cuatro vertices | `FrontalAreaTests.cs:111` `hull.FrontalArea(AxisAt(-30))` = 2,866 | con los ejes a 0, 5, 30 y 90 grados el lateral tiene una componente nula o las dos del mismo signo, y la diagonal alcanza |
| 16 | `ThermalModel.cs:446` el extremo conserva el maximo | `FrontalAreaTests.cs:147-149` tanque 4x8 con un 1x2 encima desplazado 1 m | ninguna prueba tenia un intervalo contenido en otro |
| 20 | `ThermalModel.cs:401` minimo inicial | `FrontalAreaTests.cs:184` un 2x4 en (-5,-5) mide 1,0 m2 | todas las piezas estaban en coordenadas no negativas: la proyeccion nunca era positiva |
| 21 | `ThermalModel.cs:402` maximo inicial | `FrontalAreaTests.cs:185` el mismo 2x4 de costado mide 2,0 m2 | idem: la proyeccion nunca era negativa |

## Equivalentes por dominio

Dos mutaciones dejan la suite en verde **8 de 8** y no se persiguen con
aserciones:

| mutación | rama | verde observado |
|---|---|---|
| `ThermalModel.cs:434` `const double epsilon = 1e-9;` → `0.0` | la union de dos intervalos que solo se tocan mide lo mismo sumados que unidos; el epsilon evita una ranura de redondeo, no cambia la longitud | 8 de 8 |
| `ThermalModel.cs:171` `airflowDirection.Normalized` → `airflowDirection` | el parametro documentado es una direccion y los dos llamadores entregan un vector unitario (`Vessel.DragArea` pasa `Vec2d.Up`; `FlightSimulator` pasa `airVelocity.Normalized`) | 8 de 8 |

Observarlas exigiria inventar estado que el dominio no produce: un intervalo que
solo comparte arista con error de redondeo, o un vector no unitario pasado a un
parametro que se documenta como direccion.

## Lo que estas pruebas no cubren

- `ThermalModel.cs:168` el `ArgumentNullException.ThrowIfNull(vessel)` no lo
  ejerce ninguna prueba: las ocho pasan una nave real.
- `Vessel.cs:242` y `Vessel.cs:269` se cubren por separado (filas 5 y 6), pero el
  valor 0,5 no tiene prueba contra el informe que lo justifica
  (`analisis/AERO-TERMICA.md`, fila 4): se fija como constante, no se
  recalcula.
- La union es de rectangulos de rejilla: la silueta real de una pieza no
  rectangular (una aleta de canto) no esta representada y ninguna prueba puede
  distinguirla, porque el nucleo no tiene poligonos por pieza.

## Evidencia literal

Línea base antes de tocar nada:

`text
dotnet test --filter "FullyQualifiedName~FrontalAreaTests"
  Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7, Duración: 88 ms
dotnet test (suite completa)
  Correctas! - Con error:     0, Superado:   816, Omitido:     0, Total:   816, Duración: 1 s
`

Las ocho ramas que no caían, con la mutación puesta y la aserción todavía sin
escribir:

`text:427 guarda vacia        Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7:177 Attached            Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7:172 eje nulo            Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7:404-410 cuatro vertices Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7:446 maximo del tramo    Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7:450 acumulacion         Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7:401 minimo inicial      Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7:402 maximo inicial      Correctas! - Con error:     0, Superado:     7, Omitido:     0, Total:     7
`

Resumen por mutación, en el orden de la tabla, con el total de la suite (8
pruebas):

`text
# FrontalAreaTests (8)
 1  sin tramo final       Con error! - Con error:     8, Superado:     0, Omitido:     0, Total:     8
 2  guarda del vacio      Con error! - Con error:     1, Superado:     7, Omitido:     0, Total:     8
 3  pieza desprendida     Con error! - Con error:     1, Superado:     7, Omitido:     0, Total:     8
 4  acumulacion total =   Con error! - Con error:     1, Superado:     7, Omitido:     0, Total:     8
 5  coeficiente 0,6       Con error! - Con error:     8, Superado:     0, Omitido:     0, Total:     8
 6  sin coeficiente       Con error! - Con error:     8, Superado:     0, Omitido:     0, Total:     8
 7  lateral = eje         Con error! - Con error:     8, Superado:     0, Omitido:     0, Total:     8
 8  guarda del eje        Con error! - Con error:     3, Superado:     5, Omitido:     0, Total:     8
 9  eje nulo a derecha    Con error! - Con error:     1, Superado:     7, Omitido:     0, Total:     8
10  dos vertices          Con error! - Con error:     1, Superado:     7, Omitido:     0, Total:     8
11  Dot(corner, lateral)  Con error! - Con error:     3, Superado:     5, Omitido:     0, Total:     8
12  semilla del minimo    Con error! - Con error:     8, Superado:     0, Omitido:     0, Total:     8
13  DragArea derecha      Con error! - Con error:     6, Superado:     2, Omitido:     0, Total:     8
14  rotacion impar        Con error! - Con error:     1, Superado:     7, Omitido:     0, Total:     8
15  sin union             Con error! - Con error:     2, Superado:     6, Omitido:     0, Total:     8
16  sin maximo            Con error! - Con error:     1, Superado:     7, Omitido:     0, Total:     8
17  sin orden             Con error! - Con error:     3, Superado:     5, Omitido:     0, Total:     8
18  min = max             Con error! - Con error:     8, Superado:     0, Omitido:     0, Total:     8
19  max = min             Con error! - Con error:     8, Superado:     0, Omitido:     0, Total:     8
20  min inicial 0         Con error! - Con error:     1, Superado:     7, Omitido:     0, Total:     8
21  max inicial 0         Con error! - Con error:     2, Superado:     6, Omitido:     0, Total:     8
22  cableado del eje      Con error! - Con error:     2, Superado:   814, Omitido:     0, Total:   816
`

Cierre, sin mutaciones:

`text
dotnet test --filter "FullyQualifiedName~FrontalAreaTests"
  Correctas! - Con error:     0, Superado:     8, Omitido:     0, Total:     8, Duración: 11 ms
dotnet test (suite completa)
  Correctas! - Con error:     0, Superado:   817, Omitido:     0, Total:   817, Duración: 1 s
`

## `src/` idéntico

`text
src, 93 archivos.cs, SHA-256 agregado antes de la primera mutación: 92027A2AD483CAFC61EDBB9284D630D6EB4A39550C6D56D002EAB5F6D6AF251B
src, 93 archivos.cs, SHA-256 agregado al cerrar:                    92027A2AD483CAFC61EDBB9284D630D6EB4A39550C6D56D002EAB5F6D6AF251B
ThermalModel.cs  E33F65C68DA472490228AAC4B47D23EA6E4DD0C7ECF82FA63A2CFB2EEF4A19AB
Vessel.cs        00BA069F97364947B21F073D110174F95F70BDF0205653D57B81706D114F594F
FlightSimulator.cs FCE3BFD3C51CDEC57B358CB4953DE096A23BE9FC2719893A7F5045ACC31807B7
PartStructure.cs 9DF0E66271ABDEB5BAC0BECBCC9069772B2F902A8679CEA58E4C7A7FBED8E3B4
Ors.Core.dll antes de la primera mutación:                          D5CB83CD8D24076B445542F845C0D7E74992A76E10BB5989E3A212F18BE248F0
Ors.Core.dll tras -t:Rebuild (y con ella la suite en 817):         D5CB83CD8D24076B445542F845C0D7E74992A76E10BB5989E3A212F18BE248F0
`

El agregado es el SHA-256 de la concatenacion, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). El de cierre se
midio despues de la ultima restauracion y es el mismo de antes de la primera
mutacion. Cada fila comparo ademas el SHA-256 del archivo restaurado contra el
contenido leido antes de mutar: 57 restauraciones identicas. La DLL recompilada
desde cero coincide con la de antes de la primera mutacion, asi que el binario
del cierre no viene de una fuente mutada.

## Cierre del indice

`pwsh tools/cobertura-mutacion.ps1`, sin `-Actualizar`, al cerrar:

`text
   suites con auditoria: 107 / 107
   suites sin auditoria: 0
   pruebas auditadas: 252 de 817 (30,8 %)
   veredictos (filas): muerde 352 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
`

El bloque de huecos abiertos, tal como lo imprime el script:

`text
== Huecos abiertos (0)

`

Las 22 filas de este informe entran como `muerde`: `muerde` pasa de 330 a 352 y
los huecos abiertos siguen en 0. `pruebas auditadas` pasa de 244 a 252 porque la
suite suma la octava prueba; el informe no agrega ninguna fila floja.

## Key Learnings

- Un fixture con todas las piezas en coordenadas no negativas deja invisible la
  inicializacion de los extremos: el minimo y el maximo en cero dan lo mismo
  hasta que la proyeccion cruza el origen (`-5, -5` fue suficiente).
- La acumulacion de tramos necesita tres franjas, no dos: con una sola
  separacion el tramo final se suma igual y `total =` y `total +=` coinciden.
- La mutacion de un `if` con dos salidas (el `: Vec2d.Up` del eje nulo) solo se
  ve si alguna prueba pasa la entrada que dispara la rama: la documentacion del
  parametro no es una prueba.
