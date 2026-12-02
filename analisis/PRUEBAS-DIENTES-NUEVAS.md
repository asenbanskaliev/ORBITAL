# Pruebas dientes de las dos suites nuevas

Ítem 399. Auditoría por mutación de `ControlTorqueTests` (10 pruebas) y
`WindowJumpTests` (5, más una prueba nueva): **27 filas, 27 muerden. Cero filas
flojas.** Cuatro ramas no caían con la suite tal como estaba (el recorte del eje
a −1..1, los dos bordes exactos de las guardas del salto y el plan sin ventana):
se cerraron con cuatro aserciones en los dos archivos de prueba, y la del plan
sin ventana agregó una prueba. La suite pasa de **808 a 809** casos.

Método por fila: (1) una edición de una línea en `src/`; (2) `dotnet test
tests/Ors.Core.Tests/Ors.Core.Tests.csproj --filter "FullyQualifiedName~<suite>"`;
(3) restauración del archivo y comparación de SHA-256 contra el contenido leído
antes de mutar; (4) las filas se volvieron a correr contra los archivos de prueba
ya corregidos, así que todas las líneas de la tabla son las del árbol final.
**34 mutaciones distintas, 59 aplicaciones (la tanda base y la de las cuatro
ramas nuevas se corrieron dos veces: antes y después de la aserción) y 59
restauraciones con SHA-256 idéntico.**

El ítem 383 y el 386 afirman haber medido «dos mutaciones cada uno» y no dejaron
fila ni guion. El registro escrito de *cuáles* eran no está en el árbol. Se
repiten las dos ramas que cada unidad nombra en su propio texto —el par que sale
de la pieza (fila 1) y la guarda del tope con la del instante de la ventana
(filas 22 y 24)— y las tres muerden hoy con el mismo código.

## Tabla

`rama` es la rama del núcleo que la prueba mira; `corrida` cita la línea de la
aserción que falló, con el archivo de prueba final.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | ControlTorqueTests | `SinRcsNiCardanNiAletas_ElPedidoDeGiroCambiaLaVelocidadAngular` | `FlightSimulator.cs:486-490` el par de la pieza se aplica al cuerpo | `:489` `_rigidBody.AddTorque(partTorque);` → comentado | FALLÓ en `:67` (también `:101`, `:231`) | `la nave sin propulsores tiene que girar con el motor apagado: 0` | muerde |
| 2 | ControlTorqueTests | `ConElEjeEnCero_ElParDeLaPiezaEsCero` | `ControlTorqueRules.cs:129` la guarda del eje cero y el eje que llega del paso | `FlightSimulator.cs:486` `TurnAxis` → `TurnAxis + 1.0` en la llamada al par de la pieza | FALLÓ en `:129` (también `:76`) | `Expected: 0 (rounded from 0)` / `Actual: 0,037499999999999999 (rounded from 0,037500000000000006)` | muerde |
| 3 | ControlTorqueTests | `ElParDeLaPieza_NoDependeDelMotorNiDelCombustible` | `ControlTorqueRules.cs:137` la autoridad no consulta combustible | `:137` `Authority(vessel)` → `vessel.FuelMass > 0.0 ? Authority(vessel): 0.0` | FALLÓ en `:101` | `sin combustible la pieza tiene que girar la nave` | muerde |
| 4 | ControlTorqueTests | `SinPiezaDeMando_ElEjeNoGiraLaNave` | `ControlTorqueRules.cs:91` la pieza sin par devuelve cero | `:91` `return 0.0;` → `return EngineAuthority;` | FALLÓ en `:118` (también `:188`, `:213`, `:231`) | `Expected: 0 (rounded from 0)` / `Actual: 0,0074999999999999997 (rounded from 0,0074999999999999997)` | muerde |
| 5 | ControlTorqueTests | `SinControl_LaPiezaNoGira` | `ControlTorqueRules.cs:128` `!vessel.HasControl` | `:128` `if (!vessel.HasControl` → `if (false && !vessel.HasControl` | FALLÓ en `:145` | `Expected: 0 (rounded from 0)` / `Actual: 0,037499999999999999 (rounded from 0,037500000000000006)` | muerde |
| 6 | ControlTorqueTests | `SoloLasPiezasEquivalentesDelCatalogoDeclaranPar` | `ControlTorqueRules.cs:81` la categoría Command | `:81` `== PartCategory.Command` → `!= PartCategory.Command` | FALLÓ en `:167` (también `:188`, `:202`, `:118`, `:231`) | `la pieza capsule_small tiene que declarar par de control` | muerde |
| 7 | ControlTorqueTests | `SoloLasPiezasEquivalentesDelCatalogoDeclaranPar` | `ControlTorqueRules.cs:86` la mitad de categoría del motor líquido | `:86` `if (definition.Category == PartCategory.Engine && !definition.SolidFuel)` → `if (!definition.SolidFuel)` | FALLÓ en `:188` (también `:118`, `:231`) | `la pieza rcs_thruster no puede declarar par de control` | muerde |
| 8 | ControlTorqueTests | `SoloLasPiezasEquivalentesDelCatalogoDeclaranPar` | `ControlTorqueRules.cs:86` la mitad de combustible sólido | `:86` → `if (definition.Category == PartCategory.Engine)` | FALLÓ en `:188` (también `:213`) | `la pieza booster_solid_1x2 no puede declarar par de control` | muerde |
| 9 | ControlTorqueTests | `SoloLasPiezasEquivalentesDelCatalogoDeclaranPar` | `ControlTorqueRules.cs:71` la comparación de `HasControlTorque` | `:71` `Authority(definition) > 0.0` → `>= 0.0` | FALLÓ en `:188` | `la pieza rcs_thruster no puede declarar par de control` | muerde |
| 10 | ControlTorqueTests | `LaAutoridad_SeSumaPorPiezaUnida` | `ControlTorqueRules.cs:56` la constante de mando | `CommandAuthority = 0.6` → `0.7` | FALLÓ en `:202` (también `:231`) | `Expected: 0,59999999999999998 (rounded from 0,59999999999999998)` / `Actual: 0,69999999999999996 (rounded from 0,69999999999999996)` | muerde |
| 11 | ControlTorqueTests | `LaAutoridad_SeSumaPorPiezaUnida` | `ControlTorqueRules.cs:64` la constante de motor | `EngineAuthority = 0.15` → `0.2` | FALLÓ en `:210` (también `:231`) | `Expected: 1,3500000000000001 (rounded from 1,3500000000000001)` / `Actual: 1,3999999999999999 (rounded from 1,3999999999999999)` | muerde |
| 12 | ControlTorqueTests | `LaAutoridad_SeSumaPorPiezaUnida` | `ControlTorqueRules.cs:105-108` la pieza desprendida no aporta | `:105` `if (part.Attached)` → `if (true)` | FALLÓ en `:217` | `Expected: 0,75 (rounded from 0,75)` / `Actual: 1,3500000000000001 (rounded from 1,3499999999999999)` | muerde |
| 13 | ControlTorqueTests | `LaAutoridad_SeSumaPorPiezaUnida` | `ControlTorqueRules.cs:107` la autoridad se suma por pieza | `:107` `total += Authority(part.Definition);` → `total =...` | FALLÓ en `:206` (también `:67`, `:101`, `:231`, `:304`) | `Expected: 1,2 (rounded from 1,2)` / `Actual: 0,59999999999999998 (rounded from 0,59999999999999998)` | muerde |
| 14 | ControlTorqueTests | `ElParDelPaso_EsLaAutoridadPorElTiempo` | `ControlTorqueRules.cs:144` el par es la autoridad por la inercia | `:144` `axis * authority * inertia` → `axis * authority` | FALLÓ en `:231` | `Expected: 0,037499999999999999 (rounded from 0,037499999999999999)` / `Actual: 0,002195453 (rounded from 0,0021954526371813781)` | muerde |
| 15 | ControlTorqueTests | `ElParDelPaso_EsLaAutoridadPorElTiempo` | `ControlTorqueRules.cs:143` el eje se recorta a −1..1 | `:143` `MathUtil.Clamp(turnAxis, -1.0, 1.0)` → `turnAxis` | FALLÓ en `:241`, la aserción nueva (sin ella verde 10 de 10) | `Expected: 0,037499999999999999 (rounded from 0,037499999999999999)` / `Actual: 0,375 (rounded from 0,375)` | muerde |
| 16 | ControlTorqueTests | `ElParDeLaPieza_SeSumaAlDelRcs` | `FlightSimulator.cs:481` el RCS sigue aportando su par | `:481` último argumento `dt` → `0.0` | FALLÓ en `:266` | `el RCS suma su par: 0,015 contra 0,015` | muerde |
| 17 | ControlTorqueTests | `ElParDeLaPieza_SeSumaAlDeLaAleta` | `FlightSimulator.cs:511-514` el par de la aleta se aplica | `:511` `&& MathUtil.IsFinite(controlTorque))` → `&& false)` | FALLÓ en `:304` | `la aleta suma su par: 0,037500000000000006 contra 0,037500000000000006` | muerde |
| 18 | WindowJumpTests | `SinPlan_NoHayInstanteAlQueSaltar` | `WindowJump.cs:67-70` sin plan no hay instante | `:67` `if (plan is null)` → `if (plan is null && false)` | FALLÓ en `:33` | `System.NullReferenceException: Object reference not set to an instance of an object.` desde `WindowJump.cs:74` | muerde |
| 19 | WindowJumpTests | `SinPlan_NoHayInstanteAlQueSaltar` | `WindowJump.cs:17` `CanJump => Rejection is null` | `:17` `Rejection is null` → `Rejection is not null` | FALLÓ en `:35` (también `:52`, `:75`, `:101`, `:135`) | `Assert.False Failure. Expected: False, Actual: True` | muerde |
| 20 | WindowJumpTests | `ConPlan_DevuelveElInstanteDeLaVentana` | `WindowJump.cs:94` el instante destino es el de la ventana | `:94` `new WindowJumpResult(plan.NextWindowTime, null)` → `(now, null)` | FALLÓ en `:54` (también `:111`) | `Expected: 912,02236610555155` / `Actual: 0` | muerde |
| 21 | WindowJumpTests | `VentanaPasada_SeRechaza` | `WindowJump.cs:86` quien no salta no mueve el tiempo | `:86` `new WindowJumpResult(now,...)` → `(now + 1.0,...)` | FALLÓ en `:77` | `Expected: 972,02236610555155` / `Actual: 973,02236610555155` | muerde |
| 22 | WindowJumpTests | `VentanaPasada_SeRechaza` | `WindowJump.cs:84` la guarda `wait <= 0` | `:84` `if (wait <= 0.0)` → `if (wait < -1e9)` | FALLÓ en `:75` | `Assert.False Failure. Expected: False, Actual: True` | muerde |
| 23 | WindowJumpTests | `VentanaPasada_SeRechaza` | `WindowJump.cs:84` el borde exacto `wait == 0` | `:84` `wait <= 0.0` → `wait < 0.0` | FALLÓ en `:84`, la aserción nueva (sin ella verde 5 de 5) | `Assert.False Failure. Expected: False, Actual: True` | muerde |
| 24 | WindowJumpTests | `VentanaFueraDelTope_SeRechaza` | `WindowJump.cs:89` la guarda del tope de warp | `:89` `if (wait > maxJumpSeconds)` → `... && false)` | FALLÓ en `:101` | `Assert.False Failure. Expected: False, Actual: True` | muerde |
| 25 | WindowJumpTests | `VentanaFueraDelTope_SeRechaza` | `WindowJump.cs:89` el borde exacto `wait == tope` | `:89` `wait > maxJumpSeconds` → `wait >= maxJumpSeconds` | FALLÓ en `:109`, la aserción nueva (sin ella verde 5 de 5) | `Assert.True Failure. Expected: True, Actual: False` | muerde |
| 26 | WindowJumpTests | `SinVentana_SeRechaza` | `WindowJump.cs:74-77` el plan sin ventana | `:74` `if (!plan.HasWindow)` → `... && false)` | FALLÓ en `:136`, prueba nueva | `Expected: "El plan no tiene ventana de salida."` / `Actual: "La ventana queda fuera del tope de warp."` | muerde |
| 27 | WindowJumpTests | `TopeDeWarp_EsUnPasoEnElEscalonMasAlto` | `WindowJump.cs:41` el escalón más alto de la escalera | `TopRailsIndex = 10` → `9` | FALLÓ en `:148` | `Expected: 250000` / `Actual: 50000` | muerde |

Las filas 6 a 9 son la misma prueba con cuatro entradas distintas: la categoría
de mando, las dos mitades del `if` del motor líquido y la comparación de
`HasControlTorque`. Las filas 22 y 23 son las dos mitades del `<=`; las 24 y 25,
las dos mitades del `>`.

## Las cuatro ramas que no caían y su aserción

| # | prueba | aserción agregada (archivo:línea) | por qué no caía | rojo con la misma mutación | veredicto |
|---|---|---|---|---|---|
| 15 | `ElParDelPaso_EsLaAutoridadPorElTiempo` | un segundo simulador con `TurnAxis = 10.0` deja el mismo `0.0375`, `ControlTorqueTests.cs:241` | ninguna prueba pedía más que el fondo: el recorte era invisible porque todos los ejes de la suite estaban en −1, 0 o 1 | FALLÓ en `:241`: `Expected: 0,037499999999999999` / `Actual: 0,375` | muerde |
| 23 | `VentanaPasada_SeRechaza` | `now` igual al instante de la ventana se rechaza con el mismo motivo, `WindowJumpTests.cs:84` | la prueba miraba `ventana + 60`: `<=` y `<` dan lo mismo para toda espera negativa | FALLÓ en `:84`: `Assert.False Failure` | muerde |
| 25 | `VentanaFueraDelTope_SeRechaza` | una espera igual al tope sí se salta, `WindowJumpTests.cs:109` | la prueba pasaba un tope de 600 s contra una espera de 912 s: `>` y `>=` dan lo mismo lejos del borde | FALLÓ en `:109`: `Assert.True Failure` | muerde |
| 26 | `SinVentana_SeRechaza` | prueba nueva: dos órbitas de radios 414 970 y 414 975 m con fase π/2 dan un plan sin ventana, que `TryPlan` rechaza, `WindowJumpTests.cs:136` | la guarda del plan sin ventana no tenía prueba, y el constructor de `TransferPlan` es `internal`: el único camino es un plan del planificador con `NextWindowTime` infinito | FALLÓ en `:136`: `Actual: "La ventana queda fuera del tope de warp."` | muerde |

Las cuatro mutaciones se corrieron **antes** de escribir la aserción y dieron
verde (10 de 10 y 5 de 5); con la aserción, rojo. Los dos bordes del salto se
anclan con la misma `WaitTime` que usa la regla (`plan.WaitTime(0.0)` y
`plan.NextWindowTime`), así que el valor es exacto y no una tolerancia elegida.

## Equivalentes por dominio

Seis guardas de `ControlTorqueRules.Torque` no tienen estado observable detrás,
y la mutación que las borra deja la suite **verde 10 de 10**:

| mutación | rama | verde observado |
|---|---|---|
| `ControlTorqueRules.cs:111` `return MathUtil.IsFinite(total) ? total: 0.0;` → `return total;` | la suma de dos constantes finitas es finita | 10 de 10 |
| `:129` `\|\| !(System.Math.Abs(turnAxis) > 0.0)` → `\|\| false` | con eje cero el producto ya es cero | 10 de 10 |
| `:130` `\|\| !(inertia > 0.0)` → `\|\| false` | la inercia del cuerpo la calcula `RigidBody2D` y nunca es ≤ 0 | 10 de 10 |
| `:131` `\|\| !MathUtil.IsFinite(turnAxis)` → `\|\| false` | un eje no finito cae en el filtro de `:145` y devuelve cero | 10 de 10 |
| `:138` `if (!(authority > 0.0))` → `if (false)` | con autoridad cero el producto ya es cero | 10 de 10 |
| `:145` `return MathUtil.IsFinite(torque) ? torque: 0.0;` → `return torque;` | el producto de constantes finitas y un eje recortado es finito | 10 de 10 |

No son dientes cortos: son total-negaciones sobre un producto que ya da el mismo
valor con las mismas entradas. No se les agregó aserción porque la única forma
de observarlas sería inventar un estado que el dominio no produce (inercia nula,
eje no finito).

## Lo que estas suites no cubren

- `ControlTorqueRules.cs:79` y `:100`, los dos `ArgumentNullException.ThrowIfNull`
  de `Authority`, y el de `Torque` en `:126`, no los ejerce ninguna prueba: las
  diez pasan siempre una pieza, una nave y un eje reales.
- `WindowJumpTests.cs:148` y `:150`: la segunda aserción de
  `TopeDeWarp_EsUnPasoEnElEscalonMasAlto` compara el mismo valor contra la
  fórmula que lo produce. Toda mutación de la fórmula mueve las dos y la primera
  corta la prueba (se midió: `TopRailsIndex = 9` y `RailsSpeed(TopRailsIndex - 1)`
  dan las dos rojo en `:148`, nunca en `:150`). Es documentación, no un diente
  independiente, y por eso no tiene fila propia.

## Evidencia literal

Línea base de las dos suites, antes de tocar nada:

`text
ControlTorqueTests   Correctas! - Con error:     0, Superado:    10, Omitido:     0, Total:    10, Duración: 122 ms
WindowJumpTests      Correctas! - Con error:     0, Superado:     5, Omitido:     0, Total:     5, Duración:  14 ms
suite completa       Correctas! - Con error:     0, Superado:   808, Omitido:     0, Total:   808, Duración: 1 s
`

Resumen por mutación, con el total de su suite (10 y 6 pruebas):

`text
# ControlTorqueTests (10)
M01  Con error! - Con error:     3, Superado:     7, Omitido:     0, Total:    10
M02  Con error! - Con error:     2, Superado:     8, Omitido:     0, Total:    10
M03  Con error! - Con error:     1, Superado:     9, Omitido:     0, Total:    10
M04  Con error! - Con error:     4, Superado:     6, Omitido:     0, Total:    10
M05  Con error! - Con error:     1, Superado:     9, Omitido:     0, Total:    10
M06  Con error! - Con error:     4, Superado:     6, Omitido:     0, Total:    10
M07  Con error! - Con error:     3, Superado:     7, Omitido:     0, Total:    10
M08  Con error! - Con error:     2, Superado:     8, Omitido:     0, Total:    10
M09  Con error! - Con error:     2, Superado:     8, Omitido:     0, Total:    10
M10  Con error! - Con error:     2, Superado:     8, Omitido:     0, Total:    10
M11  Con error! - Con error:     1, Superado:     9, Omitido:     0, Total:    10
M12  Con error! - Con error:     5, Superado:     5, Omitido:     0, Total:    10
M13  Con error! - Con error:     1, Superado:     9, Omitido:     0, Total:    10
M14  Con error! - Con error:     1, Superado:     9, Omitido:     0, Total:    10
M15  Con error! - Con error:     1, Superado:     9, Omitido:     0, Total:    10
M16  Con error! - Con error:     1, Superado:     9, Omitido:     0, Total:    10
M28  Con error! - Con error:     1, Superado:     9, Omitido:     0, Total:    10

# WindowJumpTests (6, con la prueba nueva)
M17  Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6
M18  Con error! - Con error:     2, Superado:     4, Omitido:     0, Total:     6
M19  Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6
M20  Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6
M21  Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6
M23  Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6
M24  Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6
M25  Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6
M26  Con error! - Con error:     5, Superado:     1, Omitido:     0, Total:     6
M27  Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6

# equivalencias (verde)
E1..E6  Correctas! - Con error:     0, Superado:    10, Omitido:     0, Total:    10
`

Cierre, sin mutaciones:

`text
dotnet test --filter (las dos clases)
  Correctas! - Con error:     0, Superado:    16, Omitido:     0, Total:    16, Duración: 39 ms
dotnet test (suite completa)
  Correctas! - Con error:     0, Superado:   809, Omitido:     0, Total:   809, Duración: 1 s
dotnet test --no-build, tras recompilar todo desde cero
  Correctas! - Con error:     0, Superado:   809, Omitido:     0, Total:   809, Duración: 1 s
`

## `src/` idéntico

`text
src, 93 archivos.cs, SHA-256 agregado antes de la primera mutación: 046212FF13990B9601F871F9D88675E7B3B0CD035F4FEB4E7596054FA1336B3F
src, 93 archivos.cs, SHA-256 agregado al cerrar:                    046212FF13990B9601F871F9D88675E7B3B0CD035F4FEB4E7596054FA1336B3F
Ors.Core.dll en el árbol de mutaciones:                            EF9842F521D8C737BD0E0C6EE864ADF1C589A8BEF39C009563342437F8766B5D
Ors.Core.dll tras -t:Rebuild (dos veces, el mismo binario):        4A785B5EF65713ECF60F7ACE1CED35C5EE67D13DCAE7F1F39568116F7D3B58F2
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`). Las dos cifras de
`src` son la misma, medida antes de la primera mutación y al cerrar.

La DLL que quedó al terminar la última corrida de mutaciones no coincidió con la
recompilación desde cero. Desde esa recompilación, toda compilación posterior
—incremental del núcleo, incremental de las pruebas o completa— da `4A78…`, el
mismo binario, y con él la suite da 809 en verde. El respaldo de que el binario
no viene de una fuente mutada no es la DLL: es que el agregado de `src/` es el
mismo de antes de la primera mutación y que las 59 aplicaciones compararon el
SHA-256 del archivo restaurado contra el contenido leído antes de mutar.

## Cierre del índice

`pwsh tools/cobertura-mutacion.ps1`, sin `-Actualizar`, al cerrar:

`text
   suites con auditoria: 106 / 106
   suites sin auditoria: 0
   pruebas auditadas: 244 de 809 (30,2 %)
   veredictos (filas): muerde 330 | diente corto 8 | no muerde 23 | sin clasificar 10
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
`

El bloque de huecos abiertos, tal como lo imprime el script:

`text
== Huecos abiertos (0)

`

Y el bloque del índice que queda vigente, literal:

`text
<!-- inicio huecos abiertos -->
> Generado por `tools/cobertura-mutacion.ps1 -Actualizar`. No editar a mano:
> sale de las filas de `analisis/PRUEBAS-DIENTES*.md` cuyo veredicto no es
> `muerde` y que no tienen cierre posterior. El criterio lo imprime el script.

Ninguna de las 41 filas flojas quedó abierta: todas tienen
corrección posterior o ítem cerrado. Ver el bloque siguiente.
<!-- fin huecos abiertos -->
`

Las diez «filas no resueltas» y las 36 «sin prueba concreta» que el script
informa son de otros informes: ninguna es de `PRUEBAS-DIENTES-NUEVAS.md`.

## Key Learnings

- Una guarda de total-negación sobre un producto no es un diente que falte: las
  seis de `ControlTorqueRules.Torque` quedan verdes al borrarlas porque el
  producto ya da cero o finito con las mismas entradas. Perseguirlas con
  aserciones habría exigido inventar una inercia nula.
- Los bordes se miden con el mismo valor que usa la regla, no con uno cercano:
  `>=` y `>` son indistinguibles a 312 s del tope y sólo el `WaitTime(0.0)`
  exacto los separa.
- Una rama puede estar cubierta por una prueba que no la alcanza por comodidad
  del fixture: el plan sin ventana necesitó dos órbitas casi iguales (5 m de
  diferencia) para que el planificador devolviera `+∞`, y con la órbita de la
  Luna la guarda nunca se ejecutaba.
