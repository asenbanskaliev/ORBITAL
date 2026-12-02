# Pruebas con dientes: las siete filas de diente corto

Ítem 378. Las siete filas que quedaron clasificadas como **diente corto** en
`PRUEBAS-DIENTES-RESTO.md:48`, `PRUEBAS-DIENTES-RESTANTES-2.md:20`,
`PRUEBAS-DIENTES-AGUA.md:49`, `PRUEBAS-DIENTES-IMPACTO.md:14`,
`PRUEBAS-DIENTES-FISICA.md:37`, `PRUEBAS-DIENTES-AGUA.md:48` y
`PRUEBAS-DIENTES-FISICA-2.md:99` se volvieron a medir sobre el árbol de hoy.
Primero se mide y después se decide: el ítem 375 ya demostró que una fila vieja
puede disfrazar un hueco que otra unidad cerró después.

Método: se repitió **la mutación que describe cada fila** sobre `src/Ors.Core/`,
se compiló, se corrió sólo la suite afectada con `--filter` y se revirtió.
Ninguna aserción se cambió. Al final `src/` volvió a su hash agregado, la DLL se
recompiló con `--no-incremental` y la suite completa quedó en **751** pruebas
verdes, el mismo recuento de antes: esta unidad no agregó ni una prueba.

**Lectura de la columna «veredicto».** Dice si la mutación de la fila queda
detectada hoy en la suite. En las filas 1, 6 y 7 la prueba nombrada nunca falla
y el rojo lo produce una prueba hermana del mismo archivo que ya existía; en la
fila 3 la prueba nombrada falla con el corte en infinito pero no con el valor
(251 y 400), y ese valor lo fija la hermana. La prueba nombrada se dejó intacta
a propósito: la aserción que faltaría es exactamente la que ya tiene esa
hermana, y duplicarla no agrega una medición nueva.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | resultado de hoy | qué hice | veredicto |
|---|---|---|---|---|---|---|
| 1 | `ControlSurfaceTests` | `SinDensidad_LaAletaNoGeneraPar` | `World/CelestialBody.cs:74` `DensityAtHeight` → `return 0.0;` | La prueba nombrada no figura entre los 4 fallos de 9. Rojo en `ConAtmosfera_ElSimuladorTraeLaDensidadYLaAletaGeneraPar`, `ControlSurfaceTests.cs:127` («a 10 km sobre la Tierra el cuerpo tiene que aportar densidad»). | Nada: la hermana ya cierra el circuito atmósfera→aleta | muerde |
| 2 | `EvaAttitudeTests` | `ConPropelente_GiraEnElSentidoPedido` | `Crew/EvaRules.cs:420` `Clamp(angular, …)` → `angular` | Rojo en `EvaAttitudeTests.cs:134`: `Expected: 2` / `Actual: 5,7788007830000003`. | Nada: la aserción del literal ya está en `:134` | muerde |
| 2 | `EvaAttitudeTests` | `ConPropelente_GiraEnElSentidoPedido` | `Crew/EvaRules.cs:77` `MaxAngularVelocity = 2.0` → `4.0` | Rojo en `EvaAttitudeTests.cs:134`: `Expected: 2` / `Actual: 4`. | Nada: la mutación fina del informe ya muere | muerde |
| 3 | `ParachuteTests` | `AVelocidadExcesiva_NoDespliega` | `Physics/ParachuteRules.cs:64` `MaxDeploySpeed = 250.0` → `double.PositiveInfinity` | Rojo en la prueba nombrada, `ParachuteTests.cs:135`: `Expected: False` / `Actual: True`; y en `VelocidadMaximaDeDespliegue_EstaEnElBordeDeDoscientosCincuenta:172`. | Nada: muerde la existencia del corte | muerde |
| 3 | `ParachuteTests` | `AVelocidadExcesiva_NoDespliega` | `Physics/ParachuteRules.cs:64` → `251.0` | La prueba nombrada pasa; rojo en la hermana `:187` («a 250,1 m/s relativos al aire el borde ya rechaza»). | Nada: el borde fino ya está en la hermana | muerde |
| 3 | `ParachuteTests` | `AVelocidadExcesiva_NoDespliega` | `Physics/ParachuteRules.cs:64` → `400.0` | La prueba nombrada pasa; rojo en la hermana `:172` (`Assert.False(check.CanDeploy, "a 260 m/s…")`). | Nada: la calibración rechazada ya la detecta la hermana | muerde |
| 4 | `PartIntegrityTests` | `UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo` | `Physics/FlightSimulator.cs:94` `CatastrophicImpactFactor = 4.0` → `5.0` | Rojo en `PartIntegrityTests.cs:219`: `Expected: 22` / `Actual: 27,5`. | Nada: el literal `22.0` ya está en `:218` | muerde |
| 4 | `PartIntegrityTests` | `UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo` | `Physics/FlightSimulator.cs:94` → `3.0` | Rojo en `PartIntegrityTests.cs:219`: `Expected: 22` / `Actual: 16,5`. | Nada: la mutación a la baja ya muere | muerde |
| 5 | `TractionTests` | `LaTraccionCreceConLaCarga` | `Parts/TractionRules.cs:211` `FrictionCoefficient * Max(wheelLoad, 0.0)` → `FrictionCoefficient * WheelMass` | Rojo en `TractionTests.cs:750`: `Expected: 48,079999999999998` / `Actual: 0,5`. | Nada: muerde el empuje fijo | muerde |
| 5 | `TractionTests` | `LaTraccionCreceConLaCarga` | `Parts/TractionRules.cs:194` `WheelLoad` divide por `wheels * 2.0` | Rojo en `TractionTests.cs:757`: `Expected: 48,079999999999998` / `Actual: 24,039999999999999`; y en `WheelLoad_ConDosRuedas_FijaLaCargaAbsoluta:783` (`8` contra `4`). | Nada: la aserción de la masa escrita a mano ya está en `:757` | muerde |
| 6 | `VesselCollisionTests` | `DosNavesQueSeCruzan_ConservanElMomentoTotal` | `Physics/VesselCollision.cs:137-138` impulso sin `inverseMass` en las dos naves | Rojo en `VesselCollisionTests.cs:116`: `Expected: 380` / `Actual: -2515,2380950000002`. | Nada: muerde la conservación del momento | muerde |
| 6 | `VesselCollisionTests` | `DosNavesQueSeCruzan_ConservanElMomentoTotal` | `Physics/VesselCollision.cs:136` restitución `1`: `-2.0 * relativeNormalSpeed / inverseMassSum` | La prueba nombrada pasa; rojo en la hermana `:168` («el choque tiene que disipar: la velocidad relativa pasa de 10 m/s a 10 m/s»). | Nada: la mitad inelástica ya está en la hermana | muerde |
| 7 | `VesselTests` | `Inercia_EsPositivaYAumentaConLaDistancia` | `Parts/Vessel.cs:515` `own = m * (w*w + h*h) / 12` → `m * w*w / 12` | La prueba nombrada pasa; rojo en la hermana `Inercia_DePlacasConocidasDaElMomentoEscritoAMano`, `VesselTests.cs:83`: `Expected: 33,333333000000003` / `Actual: 6,6666670000000003`. | Nada: el momento propio escrito a mano ya está en la hermana | muerde |

**Siete de siete filas quedan con veredicto `muerde`.** Ninguna necesitó una
aserción nueva: las cuatro que en la auditoría original no morían (1, 3, 6 y 7)
ya tienen su medición de magnitud en una prueba hermana del mismo archivo, y las
tres que sí morían (2, 4 y 5) la tienen dentro de la propia prueba desde las
correcciones del 29/11/2026.

## Corrección del 30/11/2026

Las siete filas de diente corto se remidieron hoy sobre el árbol actual. Cada
mutación descrita se reaplicó en `src/Ors.Core/`, se compiló y se corrió la
suite filtrada; todas ponen la suite en rojo y todas se revirtieron. Los rojos
literales, con su archivo y su línea, están en la tabla y en la evidencia.

El caso que la auditoría original no veía —la densidad atmosférica forzada a
cero (`CelestialBody.cs:74`)— hoy lo mata
`ConAtmosfera_ElSimuladorTraeLaDensidadYLaAletaGeneraPar` en
`ControlSurfaceTests.cs:127`. El umbral del paracaídas, que sólo se probaba a
900 m/s, hoy lo fija `VelocidadMaximaDeDespliegue_EstaEnElBordeDeDoscientosCincuenta`
con 249,9 y 250,1 m/s (`ParachuteTests.cs:187`). La restitución del choque, que
sólo miraba el momento, hoy la mide
`ChoqueDeFrente_DisipaLaVelocidadRelativaYConservaElMomento`
(`VesselCollisionTests.cs:168`). El momento propio de la placa, que el término
de ejes paralelos tapaba, hoy lo fija
`Inercia_DePlacasConocidasDaElMomentoEscritoAMano` (`VesselTests.cs:83`). Las
otras tres —el tope del giro del EVA, el factor catastrófico y la carga de la
rueda— se cerraron dentro de su propia prueba y vuelven a caer con la mutación
fina que antes pasaba.

No se agregó ninguna prueba: el recuento sigue en **751** y no se tocó ninguna
de las siete suites.

## Evidencia

`ControlSurfaceTests` (fila 1, `DensityAtHeight` devuelve cero):

`text
  [xUnit.net 00:00:00.35]     Ors.Core.Tests.ControlSurfaceTests.ConAtmosfera_ElSimuladorTraeLaDensidadYLaAletaGeneraPar [FAIL]
   Mensaje de error:
    a 10 km sobre la Tierra el cuerpo tiene que aportar densidad
      at Ors.Core.Tests.ControlSurfaceTests.ConAtmosfera_ElSimuladorTraeLaDensidadYLaAletaGeneraPar in …\ControlSurfaceTests.cs:line 127
Con error! - Con error:     4, Superado:     5, Omitido:     0, Total:     9
`

`SinDensidad_LaAletaNoGeneraPar` no aparece entre los cuatro fallos; los otros
tres son `ElParDeAletasPublicado_TieneElSignoDelEje`, `EnRieles_ElParPublicadoEsCero`
y `ConDensidad_LaAletaGiraEnElSentidoPedido`.

`EvaAttitudeTests.ConPropelente_GiraEnElSentidoPedido` (fila 2):

`text
# EvaRules.cs:420  Clamp(angular, -Max, Max) -> angular
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 2 (rounded from 2)
Actual:   5,7788007830000003 (rounded from 5,7788007830714054)
     at Ors.Core.Tests.EvaAttitudeTests.ConPropelente_GiraEnElSentidoPedido in …\EvaAttitudeTests.cs:line 134
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# EvaRules.cs:77  MaxAngularVelocity 2.0 -> 4.0
Expected: 2 (rounded from 2)
Actual:   4 (rounded from 4)
     at …\EvaAttitudeTests.cs:line 134
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
`

`ParachuteTests` (fila 3):

`text
# ParachuteRules.cs:64  MaxDeploySpeed -> +infinito
Expected: False
Actual:   True
     at …\ParachuteTests.cs:line 135
   (y VelocidadMaximaDeDespliegue_EstaEnElBordeDeDoscientosCincuenta, línea 172)
Con error! - Con error:     2, Superado:    12, Omitido:     0, Total:    14

# MaxDeploySpeed -> 251.0
   a 250,1 m/s relativos al aire el borde ya rechaza
     at …\ParachuteTests.cs:line 187
Con error! - Con error:     1, Superado:    13, Omitido:     0, Total:    14

# MaxDeploySpeed -> 400.0
     at …\ParachuteTests.cs:line 172
Con error! - Con error:     1, Superado:    13, Omitido:     0, Total:    14
`

`PartIntegrityTests.UnGolpeSobreElUmbralCatastrofico_…` (fila 4):

`text
# FlightSimulator.cs:94  CatastrophicImpactFactor 4.0 -> 5.0
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 22 (rounded from 22)
Actual:   27,5 (rounded from 27,5)
     at …\PartIntegrityTests.cs:line 219
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# CatastrophicImpactFactor 4.0 -> 3.0
Expected: 22 (rounded from 22)
Actual:   16,5 (rounded from 16,5)
     at …\PartIntegrityTests.cs:line 219
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
`

`TractionTests.LaTraccionCreceConLaCarga` (fila 5):

`text
# TractionRules.cs:211  empuje fijo  FrictionCoefficient * WheelMass
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 48,079999999999998 (rounded from 48,079999999999998)
Actual:   0,5 (rounded from 0,5)
     at …\TractionTests.cs:line 750
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

# TractionRules.cs:194  WheelLoad divide por wheels * 2.0
Expected: 48,079999999999998 (rounded from 48,079999999999998)
Actual:   24,039999999999999 (rounded from 24,039999999999999)
     at …\TractionTests.cs:line 757
Expected: 8 (rounded from 8)
Actual:   4 (rounded from 4)
     at …\TractionTests.cs:line 783
Con error! - Con error:     3, Superado:    17, Omitido:     0, Total:    20
`

`VesselCollisionTests` (fila 6):

`text
# VesselCollision.cs:137-138  impulso sin inverseMass
Expected: 380 (rounded from 380)
Actual:   -2515,2380950000002 (rounded from -2515,2380952380954)
     at …\VesselCollisionTests.cs:line 116
Con error! - Con error:     2, Superado:     4, Omitido:     0, Total:     6

# VesselCollision.cs:136  restitución 1
   el choque tiene que disipar: la velocidad relativa pasa de 10 m/s a 10 m/s; si no baja, el impulso rebota en vez de frenar
     at …\VesselCollisionTests.cs:line 168
Con error! - Con error:     1, Superado:     5, Omitido:     0, Total:     6
`

`VesselTests.Inercia_EsPositivaYAumentaConLaDistancia` (fila 7):

`text
# Vessel.cs:515  own = m * w*w / 12  (sin h*h)
Expected: 33,333333000000003 (rounded from 33,333333333299997)
Actual:   6,6666670000000003 (rounded from 6,666666666666667)
     at …\VesselTests.cs:line 83
Con error! - Con error:     1, Superado:     1, Omitido:     0, Total:     2
`

Revertidas todas y recompiladas:

`text
dotnet test tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:   751, Omitido:     0, Total:   751, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
`

## `src/` idéntico

`text
src, 91 archivos fuente, SHA-256 agregado antes:   2A1A07C809C2A84A868C6C414F93099140A3ED1D57EEBF94EF344705A10EEBAD
src, 91 archivos fuente, SHA-256 agregado final:   2A1A07C809C2A84A868C6C414F93099140A3ED1D57EEBF94EF344705A10EEBAD
Ors.Core.dll, SHA-256, recompilada tras revertir:  6EB7AE3B12986EF2C51B0A00BEC14BEDBFABA2623C9A8C2A9A0D060FED4AFC8C
Ors.Core.dll, SHA-256, recompilación forzada 2:    6EB7AE3B12986EF2C51B0A00BEC14BEDBFABA2623C9A8C2A9A0D060FED4AFC8C
`

Los siete archivos mutados volvieron a su SHA-256 individual de partida:

`text
5ABCCA3F45302DB097D83DD0AFC72AE04D4E4CACB029C5888CB4E76B8C4E5285  src/Ors.Core/World/CelestialBody.cs
D5BFFB973749FC1F3B866288E443A7373FC1B30C28B2EBF54162D2F365BA5DB5  src/Ors.Core/Crew/EvaRules.cs
CD488FBBA9BABAAED52FA1A03DBAFE5B6B070F75DAA28E9039318B3922357C5D  src/Ors.Core/Physics/ParachuteRules.cs
7E0E4A73E3113F723E55C83F4FD505986C45CCA5160882AFCF3B27E9733BD318  src/Ors.Core/Physics/FlightSimulator.cs
7A71E0D6F6CB543591FF39E6BC6A738DC8E9D5431A4F1725AC0465723E1222AC  src/Ors.Core/Parts/TractionRules.cs
4FCE80E8768E64B7B5C6D29F0CD2BD5084C2D15590AA0FD21D5E00C54066FF30  src/Ors.Core/Physics/VesselCollision.cs
08310C3617C828147F33C7E2B97D3EDF2AE1DBD4A817AB64F9FFBBA81B317A46  src/Ors.Core/Parts/Vessel.cs
`

## Key Learnings

- Una fila vieja no es un hueco por sí misma: cuatro de las siete ya tenían la
  medición de magnitud en una prueba hermana, y llamarlas diente corto era tan
  inexacto como lo habría sido cerrarlas con una aserción duplicada.
- El patrón del cierre está en el nombre: `ConAtmosfera_…`, `…EstaEnElBorde…`,
  `ChoqueDeFrente_Disipa…`, `Inercia_DePlacasConocidas…` miden la mitad que la
  prueba original no medía, sin reescribir la original.
- Medir una fila vieja cuesta una mutación, no la lectura del informe: la fila
  dice lo que pasaba el día que se escribió, y el árbol de hoy puede haber
  cerrado el hueco sin tocar esa prueba.
