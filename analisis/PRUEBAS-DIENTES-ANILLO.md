# Dientes de `GravityRingTests` y `ArtificialGravityTests`

Ítem 355. Las dos suites se reescribieron con el ítem 346 (la rampa avanza con el
tiempo y el interruptor la apaga) y nunca se habían mutado. Son once pruebas:
siete de la pieza y de la zona, cuatro de la física del giro.

Una mutación mínima por afirmación, aplicada en `src/` (nunca en la prueba),
compilada y corrida con `--filter`. **Las once pruebas muerden.** Tres
afirmaciones dentro de ellas no mordían (`SpinUpSeconds`, el cobro en el toque y
la guarda de nave destruida) y se cerraron con **una** aserción de un solo valor
cada una. Ninguna prueba se reescribió.

La guarda `if (!state.Stopping) return;` de `ArtificialGravity.Advance`
(`ArtificialGravity.cs:322`) se midió aquí como inalcanzable, y la medición
estaba incompleta: miró sólo el camino del interruptor. El ítem 360 la corrigió
(ver abajo): `Spin` es público y no escribe `Enabled`, así que `Spin` + `Advance`
alcanza ese estado por la API y la guarda muerde con una prueba de
comportamiento, sin leer estado interno.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `GravityRingTests` | `LaPiezaDeAnillo_ExisteEnElCatalogo` | `Parts/PartCatalog.cs:334` `DryMass = 1.2` → `1.5` | FALLÓ en `GravityRingTests.cs:92`: `Expected: 1,2` / `Actual: 1,5` | muerde |
| 2 | `GravityRingTests` | `LaPiezaDeAnillo_ExisteEnElCatalogo` | `Parts/PartCatalog.cs:303-339` bloque `gravity_ring_4x2` movido antes de la sección Estructura | FALLÓ en `GravityRingTests.cs:100`: `Expected: "strut_1x4"` / `Actual: "booster_solid_1x2"` | muerde |
| 3 | `GravityRingTests` | `UnAnilloUnido_OfreceSuZona` | `Parts/ActivationZone.cs:260` `bool turning = …` → `false && …` (la zona nunca ofrece frenar) | FALLÓ en `GravityRingTests.cs:127`: `Expected: "Detener el anillo"` / `Actual: "Hacer girar el anillo"` | muerde |
| 4 | `GravityRingTests` | `UnAnilloUnido_OfreceSuZona` | `Parts/ActivationZone.cs:234` `if (!part.Attached)` → `if (!part.Attached && false)` | FALLÓ en `GravityRingTests.cs:135`: `Assert.DoesNotContain` sobre el anillo desprendido | muerde |
| 5 | `GravityRingTests` | `LaRampa_AvanzaConElTiempoSimulado_NoConToques` | `Physics/FlightSimulator.cs:466` se quita `ArtificialGravity.Advance(this, dt)` | FALLÓ en `GravityRingTests.cs:158`: `la rampa tiene que avanzar con el tiempo de vuelo` | muerde |
| 6 | `GravityRingTests` | `LaRampa_AvanzaConElTiempoSimulado_NoConToques` | `Physics/ArtificialGravity.cs:212` no acumula: `Min(target, state.AngularVelocity + step * paid)` → `Min(target, step * paid)` | FALLÓ en `GravityRingTests.cs:164`: `Expected: 1,106797181` / `Actual: 0,055339859` | muerde |
| 7 | `GravityRingTests` | `LaRampa_AvanzaConElTiempoSimulado_NoConToques` | `Physics/ArtificialGravity.cs:355` `RampStep` → `reference * deltaTime` (ignora `SpinUpSeconds`) | FALLÓ en `GravityRingTests.cs:164`: `Expected: 1,106797181` / `Actual: 2,213594362` | muerde desde la aserción de `:164` (remutada el 30/11/2026) |
| 8 | `GravityRingTests` | `LaRampa_AvanzaConElTiempoSimulado_NoConToques` | `Physics/ArtificialGravity.cs:274-281` el toque cobra: `sim.Vessel.DrainPower(AccelerationPowerDraw)` en la rama de arranque de `Toggle` | FALLÓ en `GravityRingTests.cs:151`: `Expected: 120` / `Actual: 116` | muerde desde la aserción de `:151` (remutada el 30/11/2026) |
| 9 | `GravityRingTests` | `ActivarElAnillo_LoPoneAGirar` | `Physics/ArtificialGravity.cs:141` `if (!(sim.Vessel.PowerStored > 0.0))` → `… && false` | FALLÓ en `GravityRingTests.cs:256`: `Expected: False` / `Actual: True` (y en `ArtificialGravityTests.cs:126`) | muerde |
| 10 | `ArtificialGravityTests` | `SinEnergia_NoSePuedeGirar` | `Physics/ArtificialGravity.cs:135` `if (sim.Mode == FlightMode.Destroyed)` → `… && false` | FALLÓ en `ArtificialGravityTests.cs:150`: `Expected: "la nave esta destruida"` / `Actual: "las baterias de la nave estan vacias"` | muerde desde la aserción de `:150` (remutada el 30/11/2026) |
| 11 | `GravityRingTests` | `ElInterruptor_ApagaElAnillo_ConSuRampa` | `Physics/ArtificialGravity.cs:283` `if (state.Enabled)` → `if (true)` (el toque rearma el freno sin que se lo pidan) | FALLÓ en `GravityRingTests.cs:194`: `Expected: False` / `Actual: True` | muerde |
| 12 | `GravityRingTests` | `ElInterruptor_ApagaElAnillo_ConSuRampa` | `Physics/ArtificialGravity.cs:277-288` el freno es instantáneo: `state.AngularVelocity = 0.0;` en la rama de parada de `Toggle` | FALLÓ en `GravityRingTests.cs:190`: `Expected: 2,213594362` / `Actual: 0` | muerde |
| 13 | `GravityRingTests` | `ElInterruptor_ApagaElAnillo_ConSuRampa` | `Physics/ArtificialGravity.cs:258` `CanStart` → `!IsEnabled(sim)` (arranca aunque la rampa esté bajando) | FALLÓ en `GravityRingTests.cs:194`: `Expected: False` / `Actual: True` | muerde |
| 14 | `GravityRingTests` | `ElInterruptor_ApagaElAnillo_ConSuRampa` | `Physics/ArtificialGravity.cs:258` `CanStart` → `!IsEnabled(sim) && !IsStopping(sim)` (pierde "ya frenado a cero cuenta como detenido") | FALLÓ en `GravityRingTests.cs:220`: `Expected: True` / `Actual: False` | muerde |
| 15 | `GravityRingTests` | `ElInterruptor_ApagaElAnillo_ConSuRampa` | `Physics/ArtificialGravity.cs:345` no limpia el freno al llegar a cero (se quita `state.Stopping = false;`) | FALLÓ en `GravityRingTests.cs:210`: `Expected: False` / `Actual: True` | muerde |
| 16 | `ArtificialGravityTests` | `SinPedidoDeFreno_LaRampaDirectaConservaElGiro` | `Physics/ArtificialGravity.cs:322` `if (!state.Stopping)` → `if (!state.Stopping && false)` (frena sin pedido en el paso) | **verde, 11/11** con las pruebas del 355; con la del 360 FALLÓ en `ArtificialGravityTests.cs:215`: `Expected: 0,442718872` / `Actual: 0` | muerde desde el ítem 360; el estado sí es alcanzable por `Spin` + `Advance` |
| 17 | `GravityRingTests` | `ElGiroUsaElRadioDeLaPieza_NoUnRadioFijo` | `Parts/ActivationZone.cs:540` `GravityRingRadius(part.Definition)` → `2.0` fijo | FALLÓ en `GravityRingTests.cs:287`: `Expected: 1,807392228` / `Actual: 2,213594362` | muerde |
| 18 | `GravityRingTests` | `ElRadioDelAnillo_SaleDeLaPrimitivaDelNucleo` | `Parts/ActivationZone.cs:183` `definition.Width / 2.0` → `definition.Width` | FALLÓ en `GravityRingTests.cs:300`: `Expected: 2` / `Actual: 4` | muerde |
| 19 | `ArtificialGravityTests` | `LaVelocidadAngular_DaLaGravedadPedida` | `Physics/ArtificialGravity.cs:80` sin raíz: `Sqrt(targetGravity / radius)` → `targetGravity / radius` | FALLÓ en `ArtificialGravityTests.cs:70`: `Expected: 0,442718872` / `Actual: 0,196` | muerde |
| 20 | `ArtificialGravityTests` | `LaVelocidadAngular_DaLaGravedadPedida` | `Physics/ArtificialGravity.cs:117` `omega^2 * d` → `omega * d` | FALLÓ en `ArtificialGravityTests.cs:79`: `Expected: 9,8` / `Actual: 22,135943621` | muerde |
| 21 | `ArtificialGravityTests` | `FueraDelRadio_NoHayAceleracion` | `Physics/ArtificialGravity.cs:112` se quita `\|\| distance > radius` | FALLÓ en `ArtificialGravityTests.cs:96`: `Expected: (0, 0)` / `Actual: (12,625, 0)` | muerde |
| 22 | `GravityRingTests` | 4 pruebas de la rampa | `Physics/ArtificialGravity.cs:207` `energy = AccelerationPowerDraw * deltaTime` → `AccelerationPowerDraw` (cobra por paso, no por segundo) | FALLÓ en `GravityRingTests.cs:169`: `Expected: 2,213594362` / `Actual: 1,701008918`; y en `:182`, `:287`, `:312` | muerde |
| 23 | `ArtificialGravityTests` | `LaRampa_AlcanzaLaVelocidadObjetivo` | `Physics/ArtificialGravity.cs:355` `RampStep` → `reference * deltaTime` (ignora `SpinUpSeconds`) | FALLÓ en `ArtificialGravityTests.cs:176`: `Expected: 0,055339859` / `Actual: 0,110679718` | muerde desde la aserción de `:176` (remutada el 30/11/2026) |

La fila 2 es la otra mitad de la 1: la 1 mata los datos de la pieza, la 2 el
lugar que ocupa en el catálogo. La 13, la 14 y la 15 son tres mitades distintas
del interruptor: arrancar mientras frena, el anillo que se apaga antes de girar,
y el freno que no termina. La 17 y la 18 son las dos caras del radio: la pieza
manda (17) y la primitiva del núcleo es la mitad del ancho (18).

## Pruebas que no mordían, y la aserción que las cerró

En la fecha de la auditoría eran tres afirmaciones:

1. **`SpinUpSeconds`** (filas 7 y 23). Con `RampStep` sin dividir por 2 s la
   rampa llega al objetivo en la mitad del tiempo y las once pruebas siguen
   verdes: sólo se afirmaba "arrancó" y "llegó", nunca la pendiente. Arreglo:
   una aserción exacta por suite, `Assert.Equal(target / 2.0, halfWay, 9)` en
   `GravityRingTests.cs:164` y `Assert.Equal(target * step / 2.0, afterFirst, 9)`
   en `ArtificialGravityTests.cs:176`. El oráculo usa el **literal 2,0** del
   `accelerationTime` de la referencia, no la constante que el paso divide.
2. **El cobro en el toque** (fila 8). Nadie miraba la batería alrededor del
   toque. Arreglo: `Assert.Equal(powerBefore, simulator.Vessel.PowerStored, 9)`
   en `GravityRingTests.cs:151` — una sola pieza de valor, 120 antes y después.
3. **La guarda de nave destruida** (fila 10). La nave estrellada de `Crashed`
   también queda **sin batería**, así que al quitar la guarda de `Destroyed` el
   rechazo seguía llegando por el otro motivo y las aserciones pasaban. Arreglo:
   `Assert.Equal("la nave esta destruida", deadReason)` en
   `ArtificialGravityTests.cs:150` — el motivo es lo único que distingue las dos
   condiciones, y coincide con lo que el XML del método promete ("se comprueba
   primero la nave").

Las cuatro aserciones nuevas son una línea cada una y no agregan pruebas: el
recuento quedó en **718**, el mismo de antes de la unidad. El ítem 360 agregó una
prueba más (la guarda de `Advance`): el recuento final es **719**.

## Evidencia

El filtro de cada corrida fue
`--filter "FullyQualifiedName~GravityRingTests|FullyQualifiedName~ArtificialGravityTests"`,
abreviado abajo como `…~`.

`text
línea base, antes de mutar:
dotnet test … --filter "…~GravityRingTests|…~ArtificialGravityTests"
  Correctas! - Con error:     0, Superado:    11, Omitido:     0, Total:    11, Duración: 790 ms

# 5  FlightSimulator.cs:466  sin ArtificialGravity.Advance(this, dt)   (5 de 11 en rojo)
  Con error Ors.Core.Tests.GravityRingTests.ElInterruptor_ApagaElAnillo_ConSuRampa
Expected: 2,2135943619999998 (rounded from 2,2135943621178655)
Actual:   0 (rounded from 0)
     at …GravityRingTests.ElInterruptor_ApagaElAnillo_ConSuRampa in …\GravityRingTests.cs:line 182
  Con error Ors.Core.Tests.GravityRingTests.ElGiroUsaElRadioDeLaPieza_NoUnRadioFijo
Expected: 1,8073922280000001 (rounded from 1,807392228230128)
Actual:   0 (rounded from 0)
     at …\GravityRingTests.cs:line 287
  Con error Ors.Core.Tests.GravityRingTests.ActivarElAnillo_LoPoneAGirar
     at …\GravityRingTests.cs:line 243
  Con error Ors.Core.Tests.GravityRingTests.LaRampa_AvanzaConElTiempoSimulado_NoConToques
     at …\GravityRingTests.cs:line 158
  Con error Ors.Core.Tests.GravityRingTests.ElRadioDelAnillo_SaleDeLaPrimitivaDelNucleo
Expected: 9,8000000000000007 (rounded from 9,8000000000000007)
Actual:   0 (rounded from 0)
     at …\GravityRingTests.cs:line 312
Con error! - Con error:     5, Superado:     6, Omitido:     0, Total:    11

# 6  ArtificialGravity.cs:212  sin acumular
Expected: 1,1067971809999999 (rounded from 1,1067971810589328)
Actual:   0,055339858999999998 (rounded from 0,055339859052946291)
     at …GravityRingTests.LaRampa_AvanzaConElTiempoSimulado_NoConToques in …\GravityRingTests.cs:line 164
  (también:182,:287,:312, y ArtificialGravityTests.cs:185)
Con error! - Con error:     5, Superado:     6, Omitido:     0, Total:    11

# 7  ArtificialGravity.cs:355  reference * deltaTime  — NO MUERDE
  Correctas! - Con error:     0, Superado:    11, Omitido:     0, Total:    11, Duración: 168 ms
# 7  con la aserción nueva en GravityRingTests.cs:164
Expected: 1,1067971809999999 (rounded from 1,1067971810589328)
Actual:   2,2135943619999998 (rounded from 2,2135943621178642)
     at …\GravityRingTests.cs:line 160   (línea de la aserción en ese momento)
Con error! - Con error:     2, Superado:     9

# 8  ArtificialGravity.cs:277  DrainPower en el toque  — NO MUERDE
  Correctas! - Con error:     0, Superado:    11, Omitido:     0, Total:    11, Duración: 167 ms
# 8  con la aserción nueva en GravityRingTests.cs:151
Expected: 120 (rounded from 120)
Actual:   116 (rounded from 116)
     at …GravityRingTests.LaRampa_AvanzaConElTiempoSimulado_NoConToques in …\GravityRingTests.cs:line 151
Con error! - Con error:     1, Superado:    10

# 9  ArtificialGravity.cs:141  guarda de batería desactivada
  Con error Ors.Core.Tests.GravityRingTests.ActivarElAnillo_LoPoneAGirar
Expected: False
Actual:   True
     at …\GravityRingTests.cs:line 256
  Con error Ors.Core.Tests.ArtificialGravityTests.SinEnergia_NoSePuedeGirar
Expected: False
Actual:   True
     at …\ArtificialGravityTests.cs:line 126
Con error! - Con error:     2, Superado:     9

# 10  ArtificialGravity.cs:135  guarda de destruida desactivada  — NO MUERDE
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 1 s
# 10 con la aserción nueva en ArtificialGravityTests.cs:150
Expected: "la nave esta destruida"
Actual:   "las baterias de la nave estan vacias"
     at …ArtificialGravityTests.SinEnergia_NoSePuedeGirar in …\ArtificialGravityTests.cs:line 150
Con error! - Con error:     1, Superado:     0

# 11  ArtificialGravity.cs:283  if (state.Enabled) → if (true)
Expected: False
Actual:   True
     at …GravityRingTests.ElInterruptor_ApagaElAnillo_ConSuRampa in …\GravityRingTests.cs:line 194

# 12  ArtificialGravity.cs:277-288  freno instantáneo
Expected: 2,2135943619999998 (rounded from 2,2135943621178655)
Actual:   0 (rounded from 0)
     at …\GravityRingTests.cs:line 190

# 13  ArtificialGravity.cs:258  CanStart → !IsEnabled(sim)
Expected: False
Actual:   True
     at …\GravityRingTests.cs:line 194

# 14  ArtificialGravity.cs:258  CanStart → !IsEnabled(sim) && !IsStopping(sim)
     at …GravityRingTests.ElInterruptor_ApagaElAnillo_ConSuRampa in …\GravityRingTests.cs:line 220

# 15  ArtificialGravity.cs:345  sin limpiar Stopping al llegar a cero
Expected: False
Actual:   True
     at …\GravityRingTests.cs:line 210

# 16  ArtificialGravity.cs:322  if (!state.Stopping && false)  — con 11, NO MORDÍA
  Correctas! - Con error:     0, Superado:    11, Omitido:     0, Total:    11, Duración: 514 ms
# 16  repetida en el ítem 360, con la prueba nueva
  [xUnit.net 00:00:04.67]     Ors.Core.Tests.ArtificialGravityTests.SinPedidoDeFreno_LaRampaDirectaConservaElGiro [FAIL]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 0,44271887199999999 (rounded from 0,44271887242357311)
Actual:   0 (rounded from 0)
      at Ors.Core.Tests.ArtificialGravityTests.SinPedidoDeFreno_LaRampaDirectaConservaElGiro in …\ArtificialGravityTests.cs:line 215
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 625 ms

# 17  ActivationZone.cs:540  radio fijo 2.0
Expected: 1,8073922280000001 (rounded from 1,807392228230128)
Actual:   2,2135943619999998 (rounded from 2,2135943621178629)
     at …GravityRingTests.cs:line 287

# 18  ActivationZone.cs:183  definition.Width sin /2
Expected: 2 (rounded from 2)
Actual:   4 (rounded from 4)
     at …GravityRingTests.ElRadioDelAnillo_SaleDeLaPrimitivaDelNucleo in …\GravityRingTests.cs:line 300

# 19  ArtificialGravity.cs:80  sin Sqrt
Expected: 0,44271887199999999 (rounded from 0,44271887242357311)
Actual:   0,19600000000000001 (rounded from 0,19600000000000001)
     at …ArtificialGravityTests.cs:line 70

# 20  ArtificialGravity.cs:117  omega^2 * d → omega * d
Expected: 9,8000000000000007 (rounded from 9,8000000000000007)
Actual:   22,135943999999999 (rounded from 22,135943621178654)
     at …ArtificialGravityTests.cs:line 79

# 21  ArtificialGravity.cs:112  sin la guarda distance > radius
Expected: (0, 0)
Actual:   (12,625, 0)
     at …ArtificialGravityTests.FueraDelRadio_NoHayAceleracion in …\ArtificialGravityTests.cs:line 96

# 22  ArtificialGravity.cs:207  energy sin * deltaTime
Expected: 2,2135943619999998 (rounded from 2,2135943621178655)
Actual:   1,7010089180000001 (rounded from 1,7010089176399463)
     at …GravityRingTests.cs:line 169
  (y:182,:287,:312; ArtificialGravityTests.LaRampa_AlcanzaLaVelocidadObjetivo sigue verde:
   la batería de 120 alcanza para 17 pasos de 4 unidades)
Con error! - Con error:     4, Superado:     7

# todas restauradas y recompiladas
dotnet test … --filter "…~GravityRingTests|…~ArtificialGravityTests"
  Correctas! - Con error:     0, Superado:    11, Omitido:     0, Total:    11, Duración: 187 ms
dotnet test … (suite completa)
  Correctas! - Con error:     0, Superado:   718, Omitido:     0, Total:   718, Duración: 12 ms
dotnet test … --list-tests  ->  718
`

## Ítem 360: la guarda de `Advance` sí es alcanzable

Escrituras de `Stopping` en `src/Ors.Core/Physics/ArtificialGravity.cs`:

`text:277  state.Stopping = false;   rama de arranque de Toggle:286  state.Stopping = true;    rama de parada de Toggle:334  state.Stopping = false;   Advance, referencia sin objetivo:345  state.Stopping = false;   Advance, giro ya en cero
`

Lecturas: `:246` (`IsStopping`), `:258` (`CanStart`) y `:322` (`Advance`). Las
escrituras de `Enabled` son sólo dos, ambas dentro de `Toggle`: `:276` en `true` y
`:285` en `false`. La rama que lo apaga pide el freno en el mismo toque (`:286`),
y las dos ramas de `Advance` que limpian `Stopping` dejan `AngularVelocity` en
cero (`:333-334` y `:344-345`). Por eso, con el anillo gobernado sólo por
`Toggle`, el estado que la guarda separa —`Enabled` falso, `Stopping` falso y
`omega > 0`— no existe: ahí la medición del 355 era correcta.

Lo que faltaba es `Spin`: es público y no escribe ni `Enabled` ni `Stopping`
(`:168-213`), así que sube `AngularVelocity` y deja el interruptor apagado.
`Advance` llega entonces a `:322` con `omega > 0` y sin pedido de freno, que es
justamente el estado a decidir. Decisión del 360: **conservar la guarda**.
Protege una regla observable ("el paso no frena sin pedido") y quitarla haría
que `Advance` detuviera un anillo que nadie apagó, sin ganar nada a cambio;
`Spin` no es un detalle interno, es la primitiva que la propia suite usa para
avanzar la rampa (`ArtificialGravityTests.cs:166`, `:182`, `:190`).

Prueba nueva: `ArtificialGravityTests.SinPedidoDeFreno_LaRampaDirectaConservaElGiro`
(`ArtificialGravityTests.cs:196-218`). Sube el giro con `Spin`, comprueba que el
interruptor quedó apagado y sin freno, y que un `Advance` de `SpinUpSeconds`
entero no le baja ni un tramo de rampa. El rojo no viene de la implementación
(la conducta ya era la correcta): viene de la mutación de la fila 16, pegada
arriba, que ahora falla en `ArtificialGravityTests.cs:215`.

`src/` no se tocó: `ArtificialGravity.cs` quedó byte a byte como estaba, y las
citas `:322` y `:345` de la tabla siguen apuntando a la misma línea.

`text
dotnet test --filter "FullyQualifiedName~GravityRingTests|FullyQualifiedName~ArtificialGravityTests"
  Correctas! - Con error:     0, Superado:    12, Omitido:     0, Total:    12, Duración: 200 ms - Ors.Core.Tests.dll (net8.0)
dotnet test
  Correctas! - Con error:     0, Superado:   719, Omitido:     0, Total:   719, Duración: 18 s - Ors.Core.Tests.dll (net8.0)
`

## `src/` idéntico

`text
src, 91 archivos fuente, SHA-256 agregado antes:   D9FFAE8F3DA7C5429434509DCF00F4CA8C3D19E318C84249763523A1BE43DF82
src, 91 archivos fuente, SHA-256 agregado final:   D9FFAE8F3DA7C5429434509DCF00F4CA8C3D19E318C84249763523A1BE43DF82
Ors.Core.dll, SHA-256, recompilada tras revertir:  D9C3B716417B7493496AC4F1480386B963FF5DA7AC43448D12C7AD72B924D58C
Ors.Core.dll, SHA-256, recompilación forzada 2:    D9C3B716417B7493496AC4F1480386B963FF5DA7AC43448D12C7AD72B924D58C
`

El agregado es SHA-256 de la lista ordenada `ruta + hash` de los 91 `.cs` fuente
bajo `src/`, sin `obj/` ni `bin/`; `Compare-Object` entre la lista de antes y la
final no devuelve diferencias. La DLL se reconstruyó con `--no-incremental`
(no por fecha): dos compilaciones forzadas desde el mismo `src/` dan el mismo
hash, y ese hash es el de la DLL con la que corrieron las **718** pruebas.

## Corrección del 30/11/2026

El ítem 375 remidió las cuatro filas que la auditoría había dejado flojas (7, 8,
10 y 23). Las cuatro mutaciones, aplicadas hoy sobre
`src/Ors.Core/Physics/ArtificialGravity.cs` y compiladas, ponen la prueba en
rojo: las aserciones que el ítem 355 agregó a `GravityRingTests` y a
`ArtificialGravityTests` son las que las matan. Las filas quedaron con el
veredicto `muerde` y la línea donde cae el rojo; `src/` volvió a su hash.

`text
# filas 7 y 23  ArtificialGravity.cs:355  RampStep -> reference * deltaTime
dotnet test --filter "FullyQualifiedName~GravityRingTests|FullyQualifiedName~ArtificialGravityTests"
  Con error Ors.Core.Tests.ArtificialGravityTests.LaRampa_AlcanzaLaVelocidadObjetivo
Expected: 0,055339858999999998 (rounded from 0,055339859052946638)
Actual:   0,110679718 (rounded from 0,11067971810589328)
     at …ArtificialGravityTests.cs:line 176
  Con error Ors.Core.Tests.GravityRingTests.LaRampa_AvanzaConElTiempoSimulado_NoConToques
Expected: 1,1067971809999999 (rounded from 1,1067971810589328)
Actual:   2,2135943619999998 (rounded from 2,2135943621178642)
     at …GravityRingTests.cs:line 164
Con error! - Con error:     2, Superado:    10, Omitido:     0, Total:    12

# fila 8  ArtificialGravity.cs:274-281  DrainPower en la rama de arranque de Toggle
dotnet test --filter "FullyQualifiedName~GravityRingTests"
  Con error Ors.Core.Tests.GravityRingTests.LaRampa_AvanzaConElTiempoSimulado_NoConToques
Expected: 120 (rounded from 120)
Actual:   116 (rounded from 116)
     at …GravityRingTests.cs:line 151
Con error! - Con error:     1, Superado:     6, Omitido:     0, Total:     7

# fila 10  ArtificialGravity.cs:135  guarda de destruida desactivada
dotnet test --filter "FullyQualifiedName~ArtificialGravityTests"
  Con error Ors.Core.Tests.ArtificialGravityTests.SinEnergia_NoSePuedeGirar
Expected: "la nave esta destruida"
Actual:   "las baterias de la nave estan vacias"
     at …ArtificialGravityTests.cs:line 150
Con error! - Con error:     1, Superado:     4, Omitido:     0, Total:     5

# revertidas y recompiladas
dotnet test --filter "FullyQualifiedName~GravityRingTests|FullyQualifiedName~ArtificialGravityTests"
  Correctas! - Con error:     0, Superado:    12, Omitido:     0, Total:    12, Duración: 55 ms
dotnet test   (suite completa)
  Correctas! - Con error:     0, Superado:   751, Omitido:     0, Total:   751, Duración: 962 ms
`

`src/` no se tocó: `ArtificialGravity.cs` volvió a su SHA-256
`FF6D058EFD6126B1C7F36975A335B3C598625973DF3D775D4DBA168017C21B65`, el
agregado de `src/` quedó en
`E91A0F2DDA3FFCE0E81835B8F2C1DB5FDCB4E69E55A57BF2001A77FE714F9EB2` y la DLL
recompilada con `--no-incremental` en
`DD48DB6F729C24FBB029E8357FEB2A842D6FA71A328AB0D2C6590C487CE0B48D`.

## Key Learnings

- La suite se escribió junto con la mecánica y por eso se le escapó el
  **coeficiente**: afirmaba "arrancó", "no saltó", "llegó y se detuvo", todo en
  rangos. Cambiar `SpinUpSeconds` por 1 s no movía una sola aserción.
- Los tres huecos comparten una forma: la prueba tenía **una sola pieza** de
  evidencia donde la regla tiene dos. La nave destruida también estaba sin
  batería, el toque también tenía un paso después, y la rampa también tenía un
  destino. La aserción mínima es siempre la segunda pieza, no una prueba nueva.
- "Inalcanzable" se mide sobre una **superficie**, no sobre la intuición: los
  invariantes de `Toggle` cierran el estado que la guarda separa, pero `Spin`
  (público, `:168-213`) lo abre. La guarda `!state.Stopping` de `Advance` no
  sobraba: le faltaba la prueba que la recorriera por el camino de `Spin`.
