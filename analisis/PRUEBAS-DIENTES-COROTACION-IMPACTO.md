# Pruebas dientes de la co-rotación y del impacto relativo

Item 576. `CoRotationTests` (5 casos) nació en el 568 y `RelativeImpactTests` (5
casos) nació en el 562. Ninguna de las dos tenía fila de auditoría en
`tools/cobertura-mutacion.ps1`: la cifra estaba en **127 de 129**. Con este
informe las dos suites entran al índice y la cifra pasa a **129 de 129**.

La superficie de esta unidad fue **sólo de mutación y reversión** en
`src/Ors.Core/Physics/` y `src/Ors.Core/World/`. Las dos suites quedaron con las
mismas pruebas y los mismos nombres: **10 casos**, y la suite completa sigue en
**1080**. Se agregaron **tres aserciones** en dos casos (filas 4 y 14), porque las
mutaciones correspondientes quedaron verdes en la primera pasada.

Método por fila: (1) una edición en `src/Ors.Core/`; (2) `dotnet build
<repo>-worktrees\ors-dientes-corotacion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
-t:Rebuild` (ruta **absoluta**) y `dotnet test <csproj> --no-build --filter
"FullyQualifiedName~CoRotationTests|FullyQualifiedName~RelativeImpactTests"`;
(3) restauración escribiendo de vuelta el **texto original leído antes de mutar**
y comparación de SHA-256 del archivo; (4) `-t:Rebuild` después de cada
restauración. **16 mutaciones distintas, 16 corridas y 16 restauraciones con
SHA-256 idéntico al de línea base.**

Los números de línea del encargo venían corridos respecto de esta revisión:
el umbral del golpe está en `FlightSimulator.cs:784` (no `:783`), el daño por
pieza en `:1130` (no `:1129`) y el despegue en `:1513` (no `:1517`). Las filas
citan las líneas de hoy.

## Inventario de ramas

`lineas` es el rango del método en el archivo de prueba final y `rama` es el
código del núcleo que ese método mira.

| grupo | metodo | lineas (archivo:linea) | rama vigilada |
|---|---|---|---|
| CoRotationTests | `EnElEcuadorDeLaTierra_ValeElNumeroDeSiempre` | `CoRotationTests.cs:31-46` | `CoRotation.cs:35` la cuenta `Tau / periodo`; `:36` las dos componentes del vector tangencial; los literales `:44` y `:45` fijan eje, signo y magnitud |
| CoRotationTests | `SinRotacion_LaCoRotacionEsCeroExacto` | `CoRotationTests.cs:53-64` | `CoRotation.cs:30` la guarda del periodo cero: sin ella la división da `NaN`; `CelestialBody.cs:163` el periodo por defecto |
| CoRotationTests | `LaVelocidadRelativaAlAire_EsLaDelCuerpoMenosLaCoRotacion` | `CoRotationTests.cs:71-92` | `CoRotation.cs:46` la resta `velocidad - co-rotación`; `:30` el lado del periodo negativo (`:83-91`, aserción del 576) |
| CoRotationTests | `UnaNaveQueAcompanaElSuelo_NoSienteAireEnContra` | `CoRotationTests.cs:100-121` | `FlightSimulator.cs:644` el aire que come el arrastre: la co-rotación del punto |
| CoRotationTests | `ElParacaidas_MideContraElMismoAire` | `CoRotationTests.cs:129-159` | `ParachuteRules.cs:223` la velocidad que decide; `:254-256` la delegación a `CoRotation.AirRelativeVelocity`; `:224` el borde estricto de 250 m/s |
| RelativeImpactTests | `DescensoSuaveSobreLaTierra_AterrizaEntero` | `RelativeImpactTests.cs:79-112` | `FlightSimulator.cs:784` el umbral del golpe; `:1264` `SurfaceRelativeVelocity`; `:1130` el daño por pieza; `:1513` el despegue que devuelve la co-rotación (`:104-111`, aserción del 576) |
| RelativeImpactTests | `ImpactoFuerteSobreLaTierra_SigueDestruyendo` | `RelativeImpactTests.cs:114-130` | `FlightSimulator.cs:784` otra vez desde el golpe que sí destruye; `CoRotation.cs:36` |
| RelativeImpactTests | `AmerizajeSuaveSobreLaTierra_ConservaLaMasa` | `RelativeImpactTests.cs:132-148` | `FlightSimulator.cs:784` y `:1264` sobre el mar |
| RelativeImpactTests | `CuerpoSinRotacion_MideLaVelocidadDelCuerpoRigido` | `RelativeImpactTests.cs:150-169` | `CoRotation.cs:30` desde el otro lado: `LastImpactSpeed` igual a la velocidad del cuerpo rígido; `CelestialBody.cs:163` |
| RelativeImpactTests | `LaLuna_ConservaSuImpacto` | `RelativeImpactTests.cs:171-194` | `CoRotation.cs:35` que la cuenta use el periodo **del cuerpo** y no una constante |

## Tabla

`rama` es la rama del núcleo mutada; `corrida` cita la línea de la aserción que
falló, con el archivo de prueba final. Las citas de `rojo observado` van
separadas por `/` y recortadas con `···` donde la salida repite la misma entrada.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | CoRotationTests | CoRotationTests.EnElEcuadorDeLaTierra_ValeElNumeroDeSiempre | `CoRotation.cs:36` las dos componentes del vector | `return new Vec2d(-angularSpeed * position.Y, angularSpeed * position.X);` → `new Vec2d(angularSpeed * position.X, -angularSpeed * position.Y)` | FALLO en `CoRotationTests.cs:44` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 0 (rounded from 0)` / `Actual: 45,810529541999998 (rounded from 45,810529541721166)` / `Con error: 6, Superado: 4` | muerde |
| 2 | CoRotationTests | CoRotationTests.EnElEcuadorDeLaTierra_ValeElNumeroDeSiempre | `CoRotation.cs:35` el sentido del giro | `System.Math.Tau / body.RotationPeriod` → `-(System.Math.Tau / body.RotationPeriod)` | FALLO en `CoRotationTests.cs:45` y `RelativeImpactTests.cs:129` | `Expected: 45,810529541999998 ···` / `Actual: -45,810529541999998 (rounded from -45,810529541721166)` / `Assert.InRange Failure: Value not in range` / `Actual: 100,25969521760393` / `Con error: 6, Superado: 4` | muerde |
| 3 | CoRotationTests | CoRotationTests.SinRotacion_LaCoRotacionEsCeroExacto | `CoRotation.cs:30` la guarda del periodo cero | `if (body.RotationPeriod == 0)` → `if (false)` | FALLO en `CoRotationTests.cs:61` y `RelativeImpactTests.cs:168` | `Expected: 0 (rounded from 0)` / `Actual: NaN (rounded from NaN)` / `Expected: 40,002985422999998 (rounded from 40,002985422802368)` / `Actual: ∞ (rounded from ∞)` / `Con error: 2, Superado: 8` | muerde |
| 4 | CoRotationTests | CoRotationTests.LaVelocidadRelativaAlAire_EsLaDelCuerpoMenosLaCoRotacion | `CoRotation.cs:30` sólo el cero exacto deja la superficie quieta | `if (body.RotationPeriod == 0)` → `if (body.RotationPeriod <= 0)` | FALLO en `CoRotationTests.cs:91` (aserción agregada en el 576) | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 45,810529541999998 (rounded from 45,810529541699999)` / `Actual: 0 (rounded from 0)` / `Con error: 1, Superado: 9` | muerde (nació verde: cerró con aserción) |
| 5 | CoRotationTests | CoRotationTests.LaVelocidadRelativaAlAire_EsLaDelCuerpoMenosLaCoRotacion | `CoRotation.cs:46` el signo de la resta | `=> velocity - VelocityAt(body, position);` → `=> velocity + VelocityAt(body, position);` | FALLO en `CoRotationTests.cs:81`, `:120` y `:156` | `Expected: -106,537750063 (rounded from -106,5377500634)` / `Actual: -13,462249936999999 (rounded from -13,462249936614533)` / `Assert.InRange Failure` / `Actual: 45,997174115438895` / `aire=156,489` / `Con error: 3, Superado: 7` | muerde |
| 6 | CoRotationTests | CoRotationTests.UnaNaveQueAcompanaElSuelo_NoSienteAireEnContra | `FlightSimulator.cs:644` el aire que come el arrastre | `CoRotation.AirRelativeVelocity(CurrentBody, _rigidBody.Position, _rigidBody.Velocity)` → `_rigidBody.Velocity` | FALLO en `CoRotationTests.cs:120` | `Assert.InRange Failure: Value not in range` / `Actual: 46,510513809843758` / `Con error: 1, Superado: 9` | muerde |
| 7 | CoRotationTests | CoRotationTests.ElParacaidas_MideContraElMismoAire | `ParachuteRules.cs:223` la velocidad que decide | `double speed = AirRelativeVelocity(simulator).Magnitude;` → `simulator.RigidBody.Velocity.Magnitude` | FALLO en `CoRotationTests.cs:156` | `a 250,001 m/s relativos al aire el borde ya rechaza; aire=250,001` / `Con error: 1, Superado: 9` | muerde |
| 8 | CoRotationTests | CoRotationTests.ElParacaidas_MideContraElMismoAire | `ParachuteRules.cs:254-256` la delegación a la cuenta única | `=> CoRotation.AirRelativeVelocity(simulator.CurrentBody, simulator.RigidBody.Position, simulator.RigidBody.Velocity);` → `=> simulator.RigidBody.Velocity;` | FALLO en `CoRotationTests.cs:156` | `a 250,001 m/s relativos al aire el borde ya rechaza; aire=250,001` / `Con error: 1, Superado: 9` | muerde |
| 9 | CoRotationTests | CoRotationTests.ElParacaidas_MideContraElMismoAire | `ParachuteRules.cs:224` el borde de 250 m/s | `if (speed > MaxDeploySpeed)` → `if (speed >= MaxDeploySpeed)` | FALLO en `CoRotationTests.cs:145` | `a 250 m/s relativos al aire el borde todavía despliega; aire=250,000` / `Con error: 1, Superado: 9` | muerde |
| 10 | RelativeImpactTests | RelativeImpactTests.LaLuna_ConservaSuImpacto | `CoRotation.cs:35` que use el periodo del cuerpo | `System.Math.Tau / body.RotationPeriod` → `System.Math.Tau / 43_200.0` | FALLO en `RelativeImpactTests.cs:191` y `CoRotationTests.cs:91` | `la rotacion de la Luna no puede mover el impacto mas de 5 cm/s; medido=1,951` / `Actual: -45,810529541999998 (rounded from -45,810529541721166)` / `Con error: 2, Superado: 8` | muerde |
| 11 | RelativeImpactTests | RelativeImpactTests.DescensoSuaveSobreLaTierra_AterrizaEntero | `FlightSimulator.cs:784` el umbral del golpe | `SurfaceRelativeVelocity(_rigidBody.WorldCenterOfMass).Magnitude` → `_rigidBody.VelocityAtPoint(_rigidBody.WorldCenterOfMass).Magnitude` | FALLO en `RelativeImpactTests.cs:91`, `:144` y `:129` | `un descenso de 3 m/s sobre la Tierra tiene que aterrizar; modo=Destroyed impacto=46,24` / `Assert.InRange Failure: Value not in range` / `Actual: 61,265643628790073` / `Con error: 3, Superado: 7` | muerde |
| 12 | RelativeImpactTests | RelativeImpactTests.AmerizajeSuaveSobreLaTierra_ConservaLaMasa | `FlightSimulator.cs:1264` `SurfaceRelativeVelocity` | `=> _rigidBody.VelocityAtPoint(worldPoint) - CoRotationVelocityAt(worldPoint);` → `=> _rigidBody.VelocityAtPoint(worldPoint);` | FALLO en `RelativeImpactTests.cs:144` (y `:91`) | `un descenso de 3 m/s sobre el mar tiene que amerizar; modo=Destroyed impacto=46,24` / `un descenso de 3 m/s sobre la Tierra tiene que aterrizar; modo=Destroyed impacto=46,24` / `Actual: 61,265643628790073` / `Con error: 3, Superado: 7` | muerde |
| 13 | RelativeImpactTests | RelativeImpactTests.DescensoSuaveSobreLaTierra_AterrizaEntero | `FlightSimulator.cs:1130` el daño por pieza | `double speed = SurfaceRelativeVelocity(worldPoint).Magnitude;` → `_rigidBody.VelocityAtPoint(worldPoint).Magnitude` | FALLO en `RelativeImpactTests.cs:101` y `:144` | `Assert.Equal Failure: Values are not within 6 decimal places` / `Expected: 27,5 (rounded from 27,5)` / `Actual: 4 (rounded from 4)` / `modo=Destroyed impacto=4,45` / `Con error: 2, Superado: 8` | muerde |
| 14 | RelativeImpactTests | RelativeImpactTests.DescensoSuaveSobreLaTierra_AterrizaEntero | `FlightSimulator.cs:1513` el despegue devuelve la co-rotación | `_rigidBody.Velocity += CoRotationVelocityAt(_rigidBody.Position);` → comentario | FALLO en `RelativeImpactTests.cs:111` (aserción agregada en el 576) | `Assert.InRange Failure: Value not in range` / `Actual: 46,029472825272656` / `Con error: 1, Superado: 9` | muerde (nació verde: cerró con aserción) |
| 15 | RelativeImpactTests | RelativeImpactTests.ImpactoFuerteSobreLaTierra_SigueDestruyendo | `CoRotation.cs:36` el signo del término que mira Y | `new Vec2d(-angularSpeed * position.Y, angularSpeed * position.X)` → `new Vec2d(angularSpeed * position.Y, angularSpeed * position.X)` | FALLO en `RelativeImpactTests.cs:129` y `:91` | `Assert.InRange Failure: Value not in range` / `Actual: 79,17891566195371` / `modo=Destroyed impacto=44,91` / `Con error: 2, Superado: 8` | muerde |
| 16 | RelativeImpactTests | RelativeImpactTests.CuerpoSinRotacion_MideLaVelocidadDelCuerpoRigido | `CelestialBody.cs:163` el periodo por defecto | `public double RotationPeriod { get; set; }` → `{ get; set; } = 1_000.0;` | FALLO en `RelativeImpactTests.cs:167` y `CoRotationTests.cs:62` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 0 (rounded from 0)` / `Actual: 1000 (rounded from 1000)` / `Expected: 0 (rounded from 0)` / `Actual: 628,31853071795899` / `Con error: 2, Superado: 8` | muerde |

## Las aserciones que cerraron huecos

Dos ramas dejaron la suite en verde en la primera pasada. Las dos se cerraron con
aserción y se volvieron a mutar hasta el rojo. No se agregó ningún caso.

| # | rama | aserción agregada | por qué no caía |
|---|---|---|---|
| 4 | `CoRotation.cs:30` el lado del periodo negativo | `CoRotationTests.cs:83-91`: con `earth.RotationPeriod = -PeriodoTierra` afirma que `AirRelativeVelocity` devuelve `(0, +45.8105295417)` | ninguna de las diez pruebas construía un cuerpo con periodo negativo: con `<= 0` el vector seguía siendo cero en todos los fixtures. Verde observado antes de la aserción: `Correctas! - Con error: 0, Superado: 10` |
| 14 | `FlightSimulator.cs:1513` el despegue | `RelativeImpactTests.cs:104-111`: tras el aterrizaje guarda la posición, llama a `Launch` y afirma que la velocidad queda a menos de 1 m/s de la del suelo en ese punto | ninguna prueba despegaba: el aterrizaje deja la velocidad en cero y la co-rotación sólo se leía del lado del impacto. Verde observado antes de la aserción: `Correctas! - Con error: 0, Superado: 10` |

## Ramas y archivos que esta unidad no mutó

| # | rama o archivo | mutación que la voltearía | qué se observó | por qué no se aplicó |
|---|---|---|---|---|
| N1 | `CelestialBody.cs:273-281` la guarda de `RotationAt` | `if (RotationPeriod == 0)` → `if (RotationPeriod <= 0)` | **verde** en las dos suites (`Correctas! - Con error: 0, Superado: 10`); rojo en `WorldTests.Rotacion_RetrogradaGiraEnSentidoContrario` (`WorldTests.cs:211`, `Expected: 4,7123889999999999 ··· Actual: 0`) | `RotationAt` no es un lector de la co-rotación: es el ángulo de la superficie, y ninguna de las diez pruebas lo llama. Lo vigila la suite del mundo |
| N2 | `FlightSimulator.cs:799` el factor catastrofico | `tolerance * CatastrophicImpactFactor` → `tolerance * CatastrophicImpactFactor * 10` | no se ejecutó | la nave de prueba se destruye igual porque el daño por pieza deja la integridad en cero: el borde lo fija `PartIntegrityTests` (item 562/76) y no estas dos suites |
| N3 | `FlightSimulator.cs:795` y `:1140` la tolerancia del agua | `isWater ? CrashSpeed * WaterImpactMultiplier: CrashSpeed` → `CrashSpeed` | no se ejecutó | el amerizaje suave de la fila 11 cae a 3 m/s y no toca el borde: lo vigila `WaterTests` (item 76) |

## Lo que estas pruebas no cubren

- **`RotationAt`** (N1): ninguna de las dos suites lee el ángulo de la superficie.
  Su guarda se probó y el rojo lo da otra suite.
- **El borde exacto del factor catastrofico** (N2): `impactSpeed == tolerance *
  CatastrophicImpactFactor` no se construye en ningún fixture.
- **El borde `speed == MaxDeploySpeed`** sí está cubierto (fila 9): la prueba usa
  exactamente 250,000 m/s relativos al aire y 250,001.

## Evidencia literal

Línea base antes de tocar nada:

`text
dotnet test <repo>-worktrees\ors-dientes-corotacion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj   (antes)
  Correctas! - Con error:     0, Superado:  1080, Omitido:     0, Total:  1080, Duración: 3 s - Ors.Core.Tests.dll (net8.0)
pwsh tools/cobertura-mutacion.ps1   (antes)
   suites con auditoria: 127 / 129
   suites sin auditoria: 2
   pruebas auditadas: 387 de 1080 (35,8 %)
== Huecos abiertos (0)
== Suites sin auditoria (2), orden alfabetico
     1. CoRotationTests (5)
     2. RelativeImpactTests (5)
`

Mutaciones y restauraciones: cada fila de la tabla se aplicó, se compiló con
`-t:Rebuild`, se corrió con el filtro de las dos suites y se restauró escribiendo
de vuelta el texto original. **16 restauraciones, 16 SHA-256 idénticos al de la
línea base**, con `-t:Rebuild` después de cada una.

`text
CoRotation.cs    antes y al cerrar:  AA55BE273FE78640FB441F82752F9A47759FE71F2D57759F71AE0E06986D7292
FlightSimulator.cs antes y al cerrar: 23A88829684250EE2F8FB7140C4808CD6BEE5DF5440556FF6CDFB91C571138B5
ParachuteRules.cs antes y al cerrar: 5B32ADF3AEE9478AACC32FA1F4435C77DF6F02AFAE5207B1951759558B361CC1
CelestialBody.cs antes y al cerrar:  AA1BDDABFEAA6F1FDE017AABAD37F876326E5A7BA4026966206B6D673A0F476C
CoRotationTests.cs al cerrar:        455855789D6BA34DAC7588F10ECB4E382A22F3741A02F2252D8DF636959B3C26
RelativeImpactTests.cs al cerrar:    729D10091349D9A64C389A5C187707956ACA2EA25F36C7A01077659142F54B79
`

## `src/` idéntico

`text
src, 106 archivos.cs, SHA-256 agregado antes de la primera mutación: A334DEBF06B57C0F7EB218AA322D97D3A4532AADBA1F2F981BA95B0A53D85C49
src, 106 archivos.cs, SHA-256 agregado al cerrar:                    A334DEBF06B57C0F7EB218AA322D97D3A4532AADBA1F2F981BA95B0A53D85C49
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`).

## Cierre

`text
dotnet test <repo>-worktrees\ors-dientes-corotacion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj   (al cerrar)
  Correctas! - Con error:     0, Superado:  1080, Omitido:     0, Total:  1080, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
`

`text
pwsh tools/cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 63
   tablas de auditoria: 67
   tablas ignoradas (no son de auditoria): 48
   suites con auditoria: 129 / 129
   suites sin auditoria: 0
   pruebas auditadas: 397 de 1080 (36,8 %)
   veredictos (filas): muerde 631 | diente corto 8 | no muerde 23 | sin clasificar 10
   coincide con las filas de veredicto flojo de la tabla: SI (41 esperadas)
   cubre las claves que la tabla marca flojas: SI (34 claves)
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   397 auditadas + 683 en suites auditadas sin auditar + 0 en suites sin auditar = 1080   [OK]
== Suites sin auditoria (0), orden alfabetico
`

La suma de control cierra: **397 auditadas + 683 en suites auditadas sin auditar
+ 0 en suites sin auditar = 1080**, que es la fila de `--list-tests`. Las **13
filas no resueltas** y las **36 filas sin prueba concreta** son las mismas de
antes (`PRUEBAS-DIENTES-ANILLO.md:44`, `PRUEBAS-DIENTES-SANDBOX.md:172`); ninguna
es de este archivo. Las tres tablas de este informe que no son de auditoría
(inventario, aserciones y ramas no mutadas) quedan en `tablas ignoradas`: 48 en
total, tres más que las 45 de antes.

`text
git status --short
 M tests/Ors.Core.Tests/CoRotationTests.cs
 M tests/Ors.Core.Tests/RelativeImpactTests.cs
?? analisis/PRUEBAS-DIENTES-COROTACION-IMPACTO.md
`


## Key Learnings

- Un fixture en el ecuador no distingue la componente tangencial que mira Y: el
  término `-ω·y` vale cero en todos los puntos de ángulo 0. La rama cayó recién
  cuando el impacto la midió en un ángulo seco que no era el cero.
- Dos ramas no caían por falta de escenario, no por falta de regla: nadie
  despegaba y nadie usaba un periodo negativo. Las dos se cerraron con una
  aserción cada una, sin tocar el número de casos.
- `RotationAt` se parece a la co-rotación y no lo es: mutada su guarda, las dos
  suites quedan verdes y el rojo lo da `WorldTests`. La rama se declara, no se
  cuenta como diente.
