# Pruebas con dientes: completo 2 (ítem 223)

Octava tanda. Cinco pruebas sin fila en `AUDITORIAS-POR-MUTACION.md`, elegidas
por fijar un número de balance: empuje e ISP del RCS, masas de la nave,
capacidad de batería, tolerancias térmicas de la referencia y masa recalculada tras
la transferencia acoplada.

Método: mutación mínima en `src/Ors.Core/` → `dotnet build` del proyecto de
pruebas → `dotnet test --filter` de la prueba elegida → restaurar → recompilar y
confirmar verde. **Muerden 5 de 5**, más dos sondas finas que también muerden.
Un candidato se descartó antes de contar: `Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino`
ya tiene fila en `PRUEBAS-DIENTES-TRANSFERENCIA.md:39` (muerde con
`DockedTransfer.cs:118`), así que se pasó a `Move_RecalculaLaMasaDeLasDosNaves`
de la misma suite. No se tocó ninguna prueba ni el índice. `src/` quedó idéntico,
mismo agregado SHA-256.

`text
status: completed
summary: Cinco pruebas sin fila de índice; las cinco fallan con la mutación directa y vuelven a verde al restaurar. src/ quedó idéntico (mismo agregado SHA-256).
files_changed:
  - analisis/PRUEBAS-DIENTES-COMPLETO-2.md: informe de las cinco mutaciones y de las dos sondas finas
evidencia:
  - dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj: "0 Advertencia(s)" y "0 Errores" en las nueve compilaciones
  - SHA-256 agregado de src/**/*.cs (89 archivos): F1F94CAC7EF0D0055826C45BE50D4E69A0BF30028738CA39C1735367DFAB414C, antes y después
  - src/Ors.Core/Parts/PartCatalog.cs:260: Assert.Equal(1.5, rcs.Thrust, 9) en PartCatalogDataTests.cs:27
  - src/Ors.Core/Parts/Vessel.cs:73: Assert.Equal(18.00, vessel.FuelMass, 6) en VesselTests.cs:21
  - src/Ors.Core/Parts/PartCatalog.cs:578: Assert.Equal(120.0, vessel.PowerCapacity, 6) en PowerTests.cs:36
  - src/Ors.Core/Parts/PartInstance.cs:30: Assert.Equal(120.0, vessel.PowerStored, 6) en PowerTests.cs:37
  - src/Ors.Core/Parts/PartDefinition.cs:105: Assert.Equal(400.0, PartCatalog.Require("strut_1x1").HeatTolerance, 9) en ThermalTests.cs:446
  - src/Ors.Core/Parts/PartCatalog.cs:77: Assert.Equal(1000.0, PartCatalog.Require("capsule_small").HeatTolerance, 9) en ThermalTests.cs:459
  - src/Ors.Core/Physics/DockedTransfer.cs:129: Assert.Equal(freshTarget.CenterOfMass.X, target.CenterOfMass.X, 12) en DockedTransferTests.cs:199
  - Get-ChildItem -Recurse -Filter *.orig src: sin salida (ninguna copia de respaldo quedó en el árbol)
mutation:
  - PartCatalog.cs:260, Thrust 1.5 -> 2.0: FALLÓ en PartCatalogDataTests.cs:27 (Expected 1,5, Actual 2)
  - Vessel.cs:73, `Sum(p => p.Fuel)` -> `* 0.9`: FALLÓ en VesselTests.cs:21 (Expected 18, Actual 16,199999999999999)
  - PartCatalog.cs:578, PowerStorage 120.0 -> 100.0: FALLÓ en PowerTests.cs:36 (Expected 120, Actual 100)
  - PartInstance.cs:30, `Power = definition.PowerStorage` -> `Power = 0.0`: FALLÓ en PowerTests.cs:37 (Expected 120, Actual 0)
  - PartDefinition.cs:105, default HeatTolerance 400.0 -> 300.0: FALLÓ en ThermalTests.cs:446 (Expected 400, Actual 300)
  - PartCatalog.cs:77, HeatTolerance de capsule_small 1000 -> 1100: FALLÓ en ThermalTests.cs:459 (Expected 1000, Actual 1100)
  - DockedTransfer.cs:129, `target.RecalculateMassProperties` -> repetición sobre `source`: FALLÓ en DockedTransferTests.cs:199 (Expected 0,58695652173900004, Actual 0,63636363636399995)
  - PartCatalog.cs:122 (descartada), FuelCapacity 4.50 -> 5.00: FALLÓ en DockedTransferTests.cs:162 (Expected 4, Actual 4,5), pero la prueba ya tenía fila
risks:
  - El diente de ThermalTests.cs:446 y el de PartCatalogDataTests.cs:27 son literales contra otro literal del catálogo: fijan el dato, no el comportamiento que lo consume
  - La mutación de Vessel.cs:73 (`* 0.9`) prueba la suma de masas, no el número 18 del catálogo: eso lo ancla PartCatalogDataTests, no VesselTests
  - PowerTests.cs:37 no se alcanza cuando falla:36, así que el "arranca cargada" sólo se verificó con la sonda 3b, aplicada por separado
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `PartCatalogDataTests` | `ElRcs_UsaElEmpujeYElIspDeLaFila783` | `src/Ors.Core/Parts/PartCatalog.cs:260`: `Thrust = 1.5` → `= 2.0` (el RCS deja de entregar el empuje de la fila 783) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `PartCatalogDataTests.cs:27`, `Expected: 1,5`, `Actual: 2` | **muerde** |
| 2 | `VesselTests` | `MasaTotal_SumaSecasYCombustible` | `src/Ors.Core/Parts/Vessel.cs:73`: `Sum(p => p.Fuel)` → `Sum(p => p.Fuel) * 0.9` (la masa de combustible deja de ser la suma de las piezas) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `VesselTests.cs:21`, `Expected: 18`, `Actual: 16,199999999999999` | **muerde** |
| 3 | `PowerTests` | `UnaBateria_ArrancaCargadaYConCapacidad` | `src/Ors.Core/Parts/PartCatalog.cs:578`: `PowerStorage = 120.0` → `= 100.0` (la capacidad de la batería deja de ser la del catálogo) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `PowerTests.cs:36`, `Expected: 120`, `Actual: 100` | **muerde** |
| 3b | `PowerTests` | `UnaBateria_ArrancaCargadaYConCapacidad` | `src/Ors.Core/Parts/PartInstance.cs:30`: `Power = definition.PowerStorage` → `Power = 0.0` (la batería nace descargada) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `PowerTests.cs:37`, `Expected: 120`, `Actual: 0` | **muerde** |
| 4 | `ThermalTests` | `ToleranciasTermicas_AnclanLosNivelesDelVolcado` | `src/Ors.Core/Parts/PartDefinition.cs:105`: `HeatTolerance = 400.0` → `= 300.0` (el nivel bajo por defecto deja de ser 400 °C) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `ThermalTests.cs:446`, `Expected: 400`, `Actual: 300` | **muerde** |
| 4b | `ThermalTests` | `ToleranciasTermicas_AnclanLosNivelesDelVolcado` | `src/Ors.Core/Parts/PartCatalog.cs:77`: `HeatTolerance = 1000` → `= 1100` (el nivel medio de la cápsula deja de ser el de la referencia) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `ThermalTests.cs:459`, `Expected: 1000`, `Actual: 1100` | **muerde** |
| 5 | `DockedTransferTests` | `Move_RecalculaLaMasaDeLasDosNaves` | `src/Ors.Core/Physics/DockedTransfer.cs:129`: `target.RecalculateMassProperties` → segunda llamada sobre `source` (el destino conserva su centro de masa e inercia viejos) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `DockedTransferTests.cs:199`, `Expected: 0,58695652173900004`, `Actual: 0,63636363636399995` | **muerde** |
| — | `DockedTransferTests` | `Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino` | `src/Ors.Core/Parts/PartCatalog.cs:122`: `FuelCapacity = 4.50` → `= 5.00` | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `DockedTransferTests.cs:162`, `Expected: 4`, `Actual: 4,5` | **muerde** (fila descartada del recuento: la prueba ya tiene fila de auditoría en `PRUEBAS-DIENTES-TRANSFERENCIA.md:39`) |

### Las que no muerden

Ninguna. Las cinco elegidas (más las dos sondas) fallaron con la mutación
directa, así que no hay aserción que proponer: el hueco de esta tanda no está en
lo que las pruebas miran, sino en lo que todavía no tienen fila.

### La fila descartada

La corrida marcada `(descartada)` en el bloque de abajo no es un hueco: mató la
prueba, y por eso la celda de veredicto dice `muerde`. Se descarta del recuento
porque `DockedTransferTests.Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino` ya
tiene su fila de auditoría en `PRUEBAS-DIENTES-TRANSFERENCIA.md:39`, con otra
mutación sobre la misma prueba. La palabra `descartada` a secas no es una forma
que `Get-VerdictKind` reconozca: la fila quedaba `sin clasificar` y
`tools/cobertura-mutacion.ps1` la contaba como hueco abierto sin serlo.

## Corridas literales

Las mutadas:

`text
PartCatalogDataTests.ElRcs_UsaElEmpujeYElIspDeLaFila783
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
  Expected: 1,5 (rounded from 1,5)
  Actual:   2 (rounded from 2)
     at Ors.Core.Tests.PartCatalogDataTests.ElRcs_UsaElEmpujeYElIspDeLaFila783 in...\PartCatalogDataTests.cs:line 27
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 7 ms - Ors.Core.Tests.dll (net8.0)

VesselTests.MasaTotal_SumaSecasYCombustible
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
  Expected: 18 (rounded from 18)
  Actual:   16,199999999999999 (rounded from 16,199999999999999)
     at Ors.Core.Tests.VesselTests.MasaTotal_SumaSecasYCombustible in...\VesselTests.cs:line 21
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 10 ms - Ors.Core.Tests.dll (net8.0)

PowerTests.UnaBateria_ArrancaCargadaYConCapacidad
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
  Expected: 120 (rounded from 120)
  Actual:   100 (rounded from 100)
     at Ors.Core.Tests.PowerTests.UnaBateria_ArrancaCargadaYConCapacidad in...\PowerTests.cs:line 36
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 15 ms - Ors.Core.Tests.dll (net8.0)

PowerTests.UnaBateria_ArrancaCargadaYConCapacidad   (sonda 3b)
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
  Expected: 120 (rounded from 120)
  Actual:   0 (rounded from 0)
     at Ors.Core.Tests.PowerTests.UnaBateria_ArrancaCargadaYConCapacidad in...\PowerTests.cs:line 37
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 11 ms - Ors.Core.Tests.dll (net8.0)

ThermalTests.ToleranciasTermicas_AnclanLosNivelesDelVolcado
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
  Expected: 400 (rounded from 400)
  Actual:   300 (rounded from 300)
     at Ors.Core.Tests.ThermalTests.ToleranciasTermicas_AnclanLosNivelesDelVolcado in...\ThermalTests.cs:line 446
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 4 ms - Ors.Core.Tests.dll (net8.0)

ThermalTests.ToleranciasTermicas_AnclanLosNivelesDelVolcado   (sonda 4b)
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
  Expected: 1000 (rounded from 1000)
  Actual:   1100 (rounded from 1100)
     at Ors.Core.Tests.ThermalTests.ToleranciasTermicas_AnclanLosNivelesDelVolcado in...\ThermalTests.cs:line 459
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 4 ms - Ors.Core.Tests.dll (net8.0)

DockedTransferTests.Move_RecalculaLaMasaDeLasDosNaves
  Mensaje de error:
   Assert.Equal Failure: Values are not within 12 decimal places
  Expected: 0,58695652173900004 (rounded from 0,58695652173913038)
  Actual:   0,63636363636399995 (rounded from 0,63636363636363646)
     at Ors.Core.Tests.DockedTransferTests.Move_RecalculaLaMasaDeLasDosNaves in...\DockedTransferTests.cs:line 199
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 11 ms - Ors.Core.Tests.dll (net8.0)

DockedTransferTests.Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino   (descartada)
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
  Expected: 4 (rounded from 4)
  Actual:   4,5 (rounded from 4,5)
     at Ors.Core.Tests.DockedTransferTests.Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino in...\DockedTransferTests.cs:line 162
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 11 ms - Ors.Core.Tests.dll (net8.0)
`

Restaurado todo y recompilado el proyecto de pruebas, la tanda vuelve a verde:

`text
PartCatalogDataTests.ElRcs_UsaElEmpujeYElIspDeLaFila783 + VesselTests.MasaTotal_SumaSecasYCombustible
+ PowerTests.UnaBateria_ArrancaCargadaYConCapacidad + ThermalTests.ToleranciasTermicas_AnclanLosNivelesDelVolcado
+ DockedTransferTests.Move_RecalculaLaMasaDeLasDosNaves
Correctas! - Con error:     0, Superado:     5, Omitido:     0, Total:     5, Duración: 17 ms - Ors.Core.Tests.dll (net8.0)
`

## Integridad de `src/`

`text
antes:   files=89 aggregate=F1F94CAC7EF0D0055826C45BE50D4E69A0BF30028738CA39C1735367DFAB414C
despues: files=89 aggregate=F1F94CAC7EF0D0055826C45BE50D4E69A0BF30028738CA39C1735367DFAB414C
`

`powershell
$lines = Get-ChildItem src -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' } |
  Sort-Object FullName | ForEach-Object { "$([IO.Path]::GetRelativePath((Get-Location).Path,$_.FullName)) $((Get-FileHash $_.FullName -Algorithm SHA256).Hash)" }
"files=$($lines.Count) aggregate=$(([BitConverter]::ToString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes([string]::Join("`n", $lines)))) -replace '-',''))"
`

## Límites

- Una mutación por prueba, más dos sondas finas para las pruebas que tienen dos
  números distintos. Las demás pruebas de cada suite quedaron sin auditar.
- No se corrió la suite completa: sólo `--filter`, una prueba por corrida, siempre
  con `dotnet build` previo y sin `--no-build` sobre el binario mutado.
- El candidato `Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino` se mutó y se
  midió antes de descubrir su fila en `PRUEBAS-DIENTES-TRANSFERENCIA.md:39`; se
  informa como descartada y no cuenta para el total de cinco.
- Ni las pruebas ni `AUDITORIAS-POR-MUTACION.md` se tocaron; `PRUEBAS.md` tampoco,
  porque la cifra de pruebas auditadas la recalcula `tools/cobertura-mutacion.ps1`.

## Key Learnings

- Las cuatro pruebas de datos del catálogo muerden por comparación literal contra
  el número de la referencia, pero eso prueba el dato y no el cableado: ninguna de
  ellas detectaría que la física deje de leer ese campo.
- `UnaBateria_ArrancaCargadaYConCapacidad` mezcla dos afirmaciones y la primera
  tapa la segunda: hizo falta la sonda `PartInstance.cs:30` para saber que el
  "arranca cargada" también está fijado.
- La prueba que parecía libre (`Move_MueveLoPedido…`) ya tenía fila en
  `PRUEBAS-DIENTES-TRANSFERENCIA.md`, un informe que el índice no copia: sin
  buscar en todos los `PRUEBAS-DIENTES-*.md`, el índice no basta para elegir.
