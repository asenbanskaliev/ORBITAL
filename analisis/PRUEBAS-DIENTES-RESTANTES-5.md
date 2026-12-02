# Pruebas con dientes: resto 5 (ítem 206)

Cuarta tanda. De la lista «sin auditar» se tomaron los cinco escalones de riesgo más
altos que no tenían mutación observada: `AdaptationTests` (R1, posición 11) y los
cuatro de R2 (`RevertTests`, `TeleportTests`, `UpgradeTests`, `NewPartsCareerTests`).
`NewPartsCareerTests` se cita en prosa en `PRUEBAS-DIENTES-CARRERA.md:151` como
víctima *prevista* de otra mutación, pero nunca se corrió contra ella: esta tanda
comprueba esa predicción en vez de saltear la suite.

Método: mutación mínima en `src/Ors.Core/` → `dotnet build` del proyecto de pruebas
→ `dotnet test --filter` de la prueba elegida → restaurar → compilar y confirmar
verde. **Muerden 5 de 5.** Ninguna siguió verde con la regla neutralizada, así que no
hay aserción faltante que proponer.

`text
status: completed
summary: Cinco suites sin auditoría de R1 y R2; las cinco pruebas fallan con la mutación directa y vuelven a verde al restaurar. src/ quedó idéntico (mismo agregado SHA-256).
files_changed:
  - analisis/PRUEBAS-DIENTES-RESTANTES-5.md: informe de las cinco mutaciones
evidencia:
  - dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj: "0 Advertencia(s)" y "0 Errores" en todas las compilaciones
  - SHA-256 agregado de src/**/*.cs (89 archivos): F1F94CAC7EF0D0055826C45BE50D4E69A0BF30028738CA39C1735367DFAB414C, antes y después
  - src/Ors.Core/Parts/AdaptationRules.cs:92: Assert.Equal(3.0, AdaptedWidth(6 m con vecina de 1 m)) en AdaptationTests.cs:97
  - src/Ors.Core/Persistence/RevertStack.cs:118: Assert.Equal(launchTime, reverted.Time, 6) en RevertTests.cs:100
  - src/Ors.Core/World/Teleport.cs:50: Assert.Equal(SurfaceRadiusAt, Position.Magnitude, 6) en TeleportTests.cs:52
  - src/Ors.Core/Career/UpgradeRules.cs:41-45: Assert.False(canBuy) de la mejora con requisito en UpgradeTests.cs:86
  - src/Ors.Core/Career/CareerRules.cs:164: Assert.Equal(0.0, career.Funds, 6) en NewPartsCareerTests.cs:123
mutation:
  - AdaptationRules.cs:92 Clamp quitado: FALLÓ en AdaptationTests.cs:97 (Expected 3, Actual 1)
  - RevertStack.cs:118 foto reemplazada por el vuelo activo: FALLÓ en RevertTests.cs:100 (Expected 0, Actual 5)
  - Teleport.cs:50 radio nominal en vez de superficie: FALLÓ en TeleportTests.cs:52 (Expected 316475,26978600002, Actual 314970)
  - UpgradeRules.cs:41-45 guarda de requisito quitada: FALLÓ en UpgradeTests.cs:86 (Expected False, Actual True)
  - CareerRules.cs:164 TrySpend(price) → TrySpend(0.0): FALLÓ en NewPartsCareerTests.cs:123 (Expected 0, Actual 420)
risks:
  - TeleportTests usa una sola longitud seca: la mutación del radio se detecta por 1 505 m de relieve, no se probaron otras longitudes ni el mar
  - NewPartsCareerTests se detuvo en la primera aserción del descuento; la rama «un crédito menos» de la misma prueba no llegó a ejecutarse con la mutación
  - El índice no se tocó: estas cinco suites siguen en la lista de «sin auditar» hasta que `tools/cobertura-mutacion.ps1 -Actualizar` recalcule
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `AdaptationTests` | `ElAnchoAdaptado_RespetaElRangoMinimoYMaximo` | `src/Ors.Core/Parts/AdaptationRules.cs:92`: `System.Math.Clamp(wanted, floor, ceiling)` → `wanted` (el ancho adaptado deja de respetar el rango `[0.5, 2.0]` del ancho propio) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `AdaptationTests.cs:97`, `Expected: 3`, `Actual: 1` | **muerde** |
| 2 | `RevertTests` | `LaRevercion_RestauraTiempoPosicionYCombustible` | `src/Ors.Core/Persistence/RevertStack.cs:118`: `SaveGameService.Load(_launchJson, system)` → `_flight!` (el retorno devuelve el vuelo activo en vez de la foto del lanzamiento) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `RevertTests.cs:100`, `Expected: 0`, `Actual: 5` | **muerde** |
| 3 | `TeleportTests` | `TeletransportarASuperficie_DejaLaNaveApoyada` | `src/Ors.Core/World/Teleport.cs:50`: `sim.World.SurfaceRadiusAt(body, longitude)` → `body.Radius` (apoya la nave en el radio nominal, sin relieve ni mar) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `TeleportTests.cs:52`, `Expected: 316475,26978600002`, `Actual: 314970` | **muerde** |
| 4 | `UpgradeTests` | `UnaMejoraBloqueadaPorOtra_NoApareceEnLasSiguientes` | `src/Ors.Core/Career/UpgradeRules.cs:41-45`: se quitó el bloque `if (!UpgradeTree.IsRequirementMet(career, canonical))` de `CanBuy` (la mejora de segunda capa se compra sin el requisito) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `UpgradeTests.cs:86`, `Expected: False`, `Actual: True` | **muerde** |
| 5 | `NewPartsCareerTests` | `LaTienda_DescuentaElPrecioYRechazaSinFondos` | `src/Ors.Core/Career/CareerRules.cs:164`: `career.TrySpend(price)` → `career.TrySpend(0.0)` (la compra no descuenta y el saldo insuficiente deja de rechazarse) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `NewPartsCareerTests.cs:123`, `Expected: 0`, `Actual: 420` | **muerde** |

Las cinco corridas mudadas, literales:

`text
FullyQualifiedName~AdaptationTests.ElAnchoAdaptado_RespetaElRangoMinimoYMaximo
  Con error Ors.Core.Tests.AdaptationTests.ElAnchoAdaptado_RespetaElRangoMinimoYMaximo [7 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 3 (rounded from 3)
Actual:   1 (rounded from 1)
     at Ors.Core.Tests.AdaptationTests.ElAnchoAdaptado_RespetaElRangoMinimoYMaximo in...\AdaptationTests.cs:line 97
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 7 ms

FullyQualifiedName~RevertTests.LaRevercion_RestauraTiempoPosicionYCombustible
  Con error Ors.Core.Tests.RevertTests.LaRevercion_RestauraTiempoPosicionYCombustible [81 ms]
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 0 (rounded from 0)
Actual:   5 (rounded from 4,9999999999999902)
     at Ors.Core.Tests.RevertTests.LaRevercion_RestauraTiempoPosicionYCombustible in...\RevertTests.cs:line 100
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 81 ms

FullyQualifiedName~TeleportTests.TeletransportarASuperficie_DejaLaNaveApoyada
  Con error Ors.Core.Tests.TeleportTests.TeletransportarASuperficie_DejaLaNaveApoyada [23 ms]
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 316475,26978600002 (rounded from 316475,26978637703)
Actual:   314970 (rounded from 314970)
     at Ors.Core.Tests.TeleportTests.TeletransportarASuperficie_DejaLaNaveApoyada in...\TeleportTests.cs:line 52
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 23 ms

FullyQualifiedName~UpgradeTests.UnaMejoraBloqueadaPorOtra_NoApareceEnLasSiguientes
  Con error Ors.Core.Tests.UpgradeTests.UnaMejoraBloqueadaPorOtra_NoApareceEnLasSiguientes [10 ms]
  Mensaje de error:
   Assert.False Failure
Expected: False
Actual:   True
     at Ors.Core.Tests.UpgradeTests.UnaMejoraBloqueadaPorOtra_NoApareceEnLasSiguientes in...\UpgradeTests.cs:line 86
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 10 ms

FullyQualifiedName~NewPartsCareerTests.LaTienda_DescuentaElPrecioYRechazaSinFondos
  Con error Ors.Core.Tests.NewPartsCareerTests.LaTienda_DescuentaElPrecioYRechazaSinFondos [7 ms]
  Mensaje de error:
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 0 (rounded from 0)
Actual:   420 (rounded from 420)
     at Ors.Core.Tests.NewPartsCareerTests.LaTienda_DescuentaElPrecioYRechazaSinFondos in...\NewPartsCareerTests.cs:line 123
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 7 ms
`

Restauradas las cinco y recompilado el proyecto de pruebas, la tanda vuelve a verde:

`text
AdaptationTests + RevertTests + TeleportTests + UpgradeTests + NewPartsCareerTests
  Correctas! - Con error:     0, Superado:     5, Omitido:     0, Total:     5, Duración: 73 ms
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

- Una mutación por prueba, la más fina que conserva la forma de la regla; no se
  recorrieron las demás guardas de cada primitiva ni las otras pruebas de cada suite.
- No se corrió la suite completa: sólo `--filter` de la prueba elegida, una por
  corrida, siempre con `dotnet build` previo y sin `--no-build` sobre el binario
  mutado.
- `TeleportTests` se mutó en el radio de superficie y no en el sentido de giro: el
  segundo camino lo cubre `Retrogrado_InvierteElSentido`, que quedó sin auditar.
- Ni las pruebas ni el índice se tocaron; `PRUEBAS.md` tampoco, porque la cifra de
  suites auditadas la recalcula `tools/cobertura-mutacion.ps1`.

## Key Learnings

- R1 y R2 cierran con 5 de 5: el riesgo declarado del índice se cumple como diente,
  y el rojo cae en la línea que la prueba nombra, no en una vecina.
- La mutación más barata de diseñar sigue siendo la que la prueba documenta:
  `NewPartsCareerTests` murió justo en la línea (`:123`) que `CARRERA` había predicho
  sin haberla corrido nunca.
- Restaurar sin recompilar convierte el verde en mentira: las cinco corridas de
  control exigieron `dotnet build` explícito después de revertir, porque `--no-build`
  reutiliza el binario mutado.
