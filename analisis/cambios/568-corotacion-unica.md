# 568 — la co-rotación tiene una sola cuenta

Las tres copias eran la misma fórmula, sin diferencia de punto, signo ni cuerpo:
`omega = Tau / RotationPeriod` en el punto, vector tangencial
`(-omega*y, omega*x)`, cero exacto con periodo cero. Sólo cambiaba el nombre y el
valor de retorno (el paracaídas devolvía la velocidad relativa ya restada).

Ahora hay una sola cuenta en `src/Ors.Core/Physics/CoRotation.cs`:
`VelocityAt(body, position)` (`:28`) y su derivada `AirRelativeVelocity(body,
position, velocity)` (`:45`). La usan el arrastre
(`FlightSimulator.cs:644`), el impacto (`FlightSimulator.cs:1255`), el
paracaídas (`ParachuteRules.cs:255`), el sembrado del despegue
(`FlightSimulator.cs:1517`), el estado inicial del juego (`Main.cs:776`) y los
dos helpers de escena (`SelfTest.Flight.cs:2268`, `SelfTest.Click.cs:257`).

La unidad agrega `tests/Ors.Core.Tests/CoRotationTests.cs` con 5 casos, así que
el runner pasa de **1073 a 1078** casos y de **128 a 129** suites. Ojo: los
documentos dicen **1063**, diez casos menos que los 1073 que ya corrían antes de
esta unidad; la diferencia es previa (el fragmento del 562 ya lo advertía) y hay
que regenerar la tabla entera, no ajustar la cifra a mano.

`text
archivo: PRUEBAS.md
donde: bloque "Total contado con el runner el 1/12/2026" (línea 23)
antes: Total: 1063 casos en 127 suites
despues: Total: 1078 casos en 129 suites
comando: $t = dotnet test tests/Ors.Core.Tests --list-tests | Select-String '^\s{4}Ors\.Core\.Tests\.'; "Total: $($t.Count) casos en $((($t | ForEach-Object { ($_.Line.Trim -split '\.')[3] }) | Sort-Object -Unique).Count) suites"
estado: consumido (ítem 571, 1/12/2026); aplicado tal cual en `PRUEBAS.md:23`; el comando con ruta absoluta al `.csproj` devolvió `CASOS=1078 SUITES=129`
`

`text
archivo: PRUEBAS.md
donde: párrafo siguiente al bloque anterior (línea 29)
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 1063. La
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 1078. La
comando: dotnet test --list-tests
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:29`
`

`text
archivo: PRUEBAS.md
donde: párrafo de la tabla de suites (línea 76)
antes: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1063 (el
despues: comando) y la columna `Casos` de la tabla se regenera para cerrar en 1078 (el
comando: dotnet test --list-tests
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:76`
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", entre `ControlTorqueTests` (línea 108) y `CoverageTests` (línea 109)
antes: falta la fila
despues: | `CoRotationTests` | 5 | Co-rotación con una sola cuenta: la velocidad del suelo en el ecuador de la Tierra vale 45,8105295417 m/s (el literal de siempre), un cuerpo sin rotación da cero exacto, la velocidad relativa al aire es la del cuerpo rígido menos la co-rotación, una nave que acompaña el suelo no siente aire lateral, y el paracaídas mide el borde de 250 m/s contra ese mismo aire. |
comando: dotnet test --list-tests --filter "FullyQualifiedName~CoRotationTests"
estado: consumido (ítem 571, 1/12/2026); la fila quedó en `PRUEBAS.md:109`, entre `ControlTorqueTests` y `CoverageTests`
`

`text
archivo: PRUEBAS.md
donde: tabla "Fuentes de verdad" (línea 591), fila "Casos y suites"
antes: | Casos y suites | 1063 casos en 127 suites |
despues: | Casos y suites | 1078 casos en 129 suites |
comando: dotnet test --list-tests
estado: consumido (ítem 571, 1/12/2026); aplicado en `PRUEBAS.md:599`
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al día" (líneas 37-39)
antes: | Casos de prueba | 1063 | `dotnet test --list-tests` |
       | Suites | 127 | ídem, agrupando por el cuarto segmento del nombre completo |
       | Suite en verde | 1063/1063, 0 omitidas | `dotnet test` |
despues: | Casos de prueba | 1078 | `dotnet test --list-tests` |
         | Suites | 129 | ídem, agrupando por el cuarto segmento del nombre completo |
         | Suite en verde | 1078/1078, 0 omitidas | `dotnet test` |
comando: dotnet test
estado: consumido (ítem 571, 1/12/2026); aplicado en `ESTADO.md:37-39`
`

`text
archivo: ESTADO.md
donde: bloque "inicio cifras de auditoria" (líneas 81-87)
antes: **387 de 1063 pruebas** (36,4 %) tienen un mutante que las pone en rojo.
despues: pendiente de regenerar con tools/cobertura-mutacion.ps1: el total pasa a 1078 y las
         5 pruebas de CoRotationTests no están en el índice de mutantes. Esta unidad observó
         un mutante sobre ellas (el signo de la co-rotación, que pone en rojo las tres sondas),
         pero el índice y el recuento se regeneran aparte y no se escriben acá.
comando: pwsh -File tools/cobertura-mutacion.ps1
estado: consumido (ítem 571, 1/12/2026); el bloque de `ESTADO.md` se regeneró con el script y dice `387 de 1078 (35,9 %)`, con `CoRotationTests` entre las dos suites sin auditar
`

`text
archivo: README.md
donde: sección "Qué está verificado y qué no" (línea 115)
antes: **Con prueba ejecutable** (`dotnet test`, 1063 casos -`dotnet test --list-tests`
despues: **Con prueba ejecutable** (`dotnet test`, 1078 casos -`dotnet test --list-tests`
comando: dotnet test --list-tests
estado: consumido (ítem 571, 1/12/2026); aplicado en `README.md:115`
`

## Mutación observada

Cambiar el signo de `CoRotation.VelocityAt` (`CoRotation.cs:36`, de
`(-w*y, w*x)` a `(w*y, -w*x)`) pone en rojo las tres sondas:

`text
aire:     CoRotationTests.EnElEcuadorDeLaTierra_ValeElNumeroDeSiempre  Expected 45,810529542 Actual -45,810529542
aire:     CoRotationTests.LaVelocidadRelativaAlAire                    Expected -106,537750063 Actual -13,462249937
aire:     CoRotationTests.UnaNaveQueAcompanaElSuelo                    Assert.InRange  Actual 100,259695218
paracaídas: CoRotationTests.ElParacaidas_MideContraElMismoAire        FAIL
paracaídas: ParachuteTests.VelocidadMaximaDeDespliegue...             FAIL
paracaídas: ParachuteTests.PorDebajoDeLaVelocidadMinima_NoSeDespliega  Assert.False  Expected False Actual True
impacto:  RelativeImpactTests.DescensoSuaveSobreLaTierra_AterrizaEntero  FAIL
impacto:  RelativeImpactTests.ImpactoFuerteSobreLaTierra_SigueDestruyendo FAIL
impacto:  RelativeImpactTests.AmerizajeSuaveSobreLaTierra_ConservaLaMasa FAIL
`

`RelativeImpactTests.CuerpoSinRotacion_MideLaVelocidadDelCuerpoRigido` y
`LaLuna_ConservaSuImpacto` no caen, y está bien: multiplican la cuenta por cero
o por centímetros por segundo.
