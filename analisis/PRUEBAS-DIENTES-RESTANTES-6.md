# Pruebas con dientes: resto 5 (ítem 208)

Cinco suites sin auditoría tomadas donde quedó la tanda anterior: la posición 11 de
R1 y las cuatro de R2 en «Suites sin auditar, por riesgo»
(`AUDITORIAS-POR-MUTACION.md:175-182`): `AdaptationTests`, `RevertTests`,
`TeleportTests`, `UpgradeTests` y `NewPartsCareerTests`. Ninguna se salteó: los
cinco nombres se buscaron en todas las tablas de `analisis/PRUEBAS-DIENTES-*.md` y
no hay fila de mutación. `NewPartsCareerTests` se nombra en
`PRUEBAS-DIENTES-CARRERA.md:151` y `BasePartTests.cs:55` en `:150`, pero como
referencia cruzada de otra prueba, no como auditoría propia.

Método: mutación mínima en `src/Ors.Core/` → `dotnet build` del proyecto de
pruebas → `dotnet test --filter` de la prueba elegida → restaurar → compilar y
confirmar verde. Una prueba por suite, la que declara la regla de mayor daño; no es
un barrido. **Muerden 5 de 5.** Sonda extra: una segunda mutación, más fina, sobre
`RevertStack.CanRevertTo` **siguió verde** y deja el único hueco de esta tanda.

`text
status: completed
summary: Cinco suites sin auditoría (posiciones 11 a 15 de la lista de riesgo); las cinco pruebas fallan con la mutación directa, la sonda fina sobre los cortes de reversión no muerde, y src/ quedó idéntico por hash.
files_changed:
  - analisis/PRUEBAS-DIENTES-RESTANTES-6.md: informe de las cinco mutaciones y de la sonda
evidencia:
  - dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj: "0 Errores" en las siete compilaciones (base, cinco mutadas, sonda) y en las dos posteriores a restaurar
  - SHA-256 agregado de src/**/*.cs (89 archivos): F1F94CAC7EF0D0055826C45BE50D4E69A0BF30028738CA39C1735367DFAB414C, antes y después
  - tests/Ors.Core.Tests/AdaptationTests.cs:97: Assert.Equal(3.0, AdaptedWidth(...)) con el vecino de 1 arriba de una pieza de 6
  - tests/Ors.Core.Tests/RevertTests.cs:100: Assert.Equal(launchTime, reverted.Time, 6)
  - tests/Ors.Core.Tests/TeleportTests.cs:71: Assert.NotNull(orbit)
  - tests/Ors.Core.Tests/UpgradeTests.cs:55: Assert.True(CareerUpgrades.IsPurchased(career, RootUpgrade))
  - tests/Ors.Core.Tests/NewPartsCareerTests.cs:123: Assert.Equal(0.0, career.Funds, 6)
mutation:
  - AdaptationRules.cs:92 sin Math.Clamp: FALLÓ en AdaptationTests.cs:97 (Expected: 3, Actual: 1)
  - RevertStack.cs:118 devuelve el vuelo abandonado en vez de la foto: FALLÓ en RevertTests.cs:100 (Expected: 0, Actual: 5)
  - Teleport.cs:114 sin la velocidad orbital: FALLÓ en TeleportTests.cs:71 (Assert.NotNull: Value is null)
  - UpgradeRules.cs:87 sin CareerUpgrades.Record: FALLÓ en UpgradeTests.cs:55 (Expected: True, Actual: False)
  - CareerRules.cs:163 con PriceOf(part.Id) - 1: FALLÓ en NewPartsCareerTests.cs:123 (Expected: 0, Actual: 1)
  - RevertStack.cs:96-99 sin la guarda de cortes documentados: SIGUIÓ VERDE (4 de 4)
risks:
  - RevertStack.CanRevertTo acepta cualquier corte una vez superado el tiempo; nada fija que sólo existan 30 s y 3 min (falta la aserción de la sonda, ver abajo)
  - La mutación de RevertStack.cs:118 sustituye la restauración entera: mide que la prueba note que no se restauró, no que elija mal el campo
  - El índice no se tocó: estas cinco suites siguen en la lista de "sin auditar" hasta que la unidad del índice copie las filas
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `AdaptationTests` | `ElAnchoAdaptado_RespetaElRangoMinimoYMaximo` | `src/Ors.Core/Parts/AdaptationRules.cs:92`: `return System.Math.Clamp(wanted, floor, ceiling);` → `return wanted;` (el ancho adaptado deja de respetar `MinScale` y `MaxScale`) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `AdaptationTests.cs:97`, `Expected: 3`, `Actual: 1` | **muerde** |
| 2 | `RevertTests` | `LaRevercion_RestauraTiempoPosicionYCombustible` | `src/Ors.Core/Persistence/RevertStack.cs:118`: `FlightSimulator restored = SaveGameService.Load(_launchJson, system);` → `FlightSimulator restored = _flight!;` (el retorno devuelve el vuelo que se quería abandonar) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `RevertTests.cs:100`, `Expected: 0`, `Actual: 5` | **muerde** |
| 3 | `TeleportTests` | `TeletransportarAOrbita_DejaOrbitaCircular` | `src/Ors.Core/World/Teleport.cs:114`: `MoveTo(sim, body, position, velocity, angle, FlightMode.Physics)` → `MoveTo(sim, body, position, Vec2d.Zero, angle, FlightMode.Physics)` (la nave aparece a la altura pedida y cae) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `TeleportTests.cs:71`, `Assert.NotNull Failure: Value is null` | **muerde** |
| 4 | `UpgradeTests` | `ConFondos_ComprarDescuentaYDesbloquea` | `src/Ors.Core/Career/UpgradeRules.cs:87`: `CareerUpgrades.Record(career, canonical.Id);` → `_ = canonical.Id;` (la compra descuenta pero no registra la mejora) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `UpgradeTests.cs:55`, `Expected: True`, `Actual: False` | **muerde** |
| 5 | `NewPartsCareerTests` | `LaTienda_DescuentaElPrecioYRechazaSinFondos` | `src/Ors.Core/Career/CareerRules.cs:163`: `int price = PriceOf(part.Id);` → `int price = PriceOf(part.Id) - 1;` (la tienda cobra un crédito menos de lo que anuncia) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `NewPartsCareerTests.cs:123`, `Expected: 0`, `Actual: 1` | **muerde** |
| 6 | `RevertTests` (sonda) | las cuatro (`--filter FullyQualifiedName~RevertTests`) | `src/Ors.Core/Persistence/RevertStack.cs:96-99`: se quitó `if (point != ShortRevert && point != LongRevert) { return false; }` (deja de existir el conjunto de cortes documentados) | `Correctas! - Con error: 0, Superado: 4, Omitido: 0, Total: 4` | **no muerde** |

Las cinco corridas mudadas, literales:

`text
FullyQualifiedName~AdaptationTests.ElAnchoAdaptado_RespetaElRangoMinimoYMaximo
  Con error Ors.Core.Tests.AdaptationTests.ElAnchoAdaptado_RespetaElRangoMinimoYMaximo [8 ms]
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 3 (rounded from 3)
Actual:   1 (rounded from 1)
   at Ors.Core.Tests.AdaptationTests.ElAnchoAdaptado_RespetaElRangoMinimoYMaximo in...\AdaptationTests.cs:line 97
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 8 ms

FullyQualifiedName~RevertTests.LaRevercion_RestauraTiempoPosicionYCombustible
  Con error Ors.Core.Tests.RevertTests.LaRevercion_RestauraTiempoPosicionYCombustible [91 ms]
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 0 (rounded from 0)
Actual:   5 (rounded from 4,9999999999999902)
   at Ors.Core.Tests.RevertTests.LaRevercion_RestauraTiempoPosicionYCombustible in...\RevertTests.cs:line 100
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 91 ms

FullyQualifiedName~TeleportTests.TeletransportarAOrbita_DejaOrbitaCircular
  Con error Ors.Core.Tests.TeleportTests.TeletransportarAOrbita_DejaOrbitaCircular [25 ms]
   Mensaje de error:
    Assert.NotNull Failure: Value is null
     at Ors.Core.Tests.TeleportTests.TeletransportarAOrbita_DejaOrbitaCircular in...\TeleportTests.cs:line 71
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 25 ms

FullyQualifiedName~UpgradeTests.ConFondos_ComprarDescuentaYDesbloquea
  Con error Ors.Core.Tests.UpgradeTests.ConFondos_ComprarDescuentaYDesbloquea [7 ms]
   Assert.True Failure
Expected: True
Actual:   False
   at Ors.Core.Tests.UpgradeTests.ConFondos_ComprarDescuentaYDesbloquea in...\UpgradeTests.cs:line 55
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 7 ms

FullyQualifiedName~NewPartsCareerTests.LaTienda_DescuentaElPrecioYRechazaSinFondos
  Con error Ors.Core.Tests.NewPartsCareerTests.LaTienda_DescuentaElPrecioYRechazaSinFondos [6 ms]
   Assert.Equal Failure: Values are not within 6 decimal places
Expected: 0 (rounded from 0)
Actual:   1 (rounded from 1)
   at Ors.Core.Tests.NewPartsCareerTests.LaTienda_DescuentaElPrecioYRechazaSinFondos in...\NewPartsCareerTests.cs:line 123
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 6 ms
`

La sonda que no muerde, literal:

`text
FullyQualifiedName~RevertTests
  Correctas! - Con error: 0, Superado: 4, Omitido: 0, Total: 4, Duración: 100 ms
`

Restauradas las mutaciones, la tanda vuelve a verde (compilando después del revert):

`text
FullyQualifiedName~AdaptationTests.ElAnchoAdaptado_RespetaElRangoMinimoYMaximo
                => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~RevertTests.LaRevercion_RestauraTiempoPosicionYCombustible
                => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~TeleportTests.TeletransportarAOrbita_DejaOrbitaCircular
                => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~UpgradeTests.ConFondos_ComprarDescuentaYDesbloquea
                => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~NewPartsCareerTests.LaTienda_DescuentaElPrecioYRechazaSinFondos
                => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
FullyQualifiedName~RevertTests (después de retirar la sonda)
                => Correctas! - Con error: 0, Superado: 4, Omitido: 0, Total: 4
`

## La que no muerde: `RevertStack.CanRevertTo`

La documentación de producción cierra el conjunto de cortes: «Sólo existen los dos
cortes documentados (30 s y 3 min)» (`RevertStack.cs:84-87`). Al quitar la guarda,
las cuatro pruebas de `RevertTests` siguen verdes: usan exclusivamente
`TimeSpan.FromSeconds(30)` (`RevertTests.cs:42`, `:56`) y
`TimeSpan.FromMinutes(3)` (`:43`, `:71`), así que nunca preguntan por un corte que
no exista.

La aserción que falta, sobre un vuelo de 181 s como el de
`DespuesDeTresMinutos_SeSiguePudiendoVolverAlLanzamiento`:

`csharp
// Un corte que no es 30 s ni 3 min no existe, aunque el vuelo ya lo haya superado.
Assert.False(stack.CanRevertTo(TimeSpan.FromSeconds(45)));
Assert.False(stack.CanRevertTo(TimeSpan.FromMinutes(10)));
`

No se agregó: el encargo pide auditar, no arreglar.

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
  recorrieron las demás guardas de cada primitiva, salvo la sonda declarada.
- No se corrió la suite completa: sólo `--filter` de la prueba elegida, una por
  corrida, más la clase `RevertTests` para la sonda. Se compiló antes de cada corrida
  y después de cada restauración (`--no-build` habría dejado el binario mutado).
- Las pruebas no se tocaron. El índice y los demás informes tampoco.

## Key Learnings

- Las cinco muerden con la mutación directa, pero el hueco apareció en la guarda
  que la prueba no mira: `CanRevertTo` acepta cualquier corte y la suite sólo
  pregunta por los dos que existen.
- El ajuste de una prueba a su propio caso oculta el conjunto: `RevertTests` fija
  bien el corte de 30 s y el de 3 min, y por eso mismo no distingue «no habilitado»
  de «inexistente».
- Una mutación que sustituye la restauración completa (devolver el vuelo
  abandonado) se detecta en la primera aserción de tiempo: el orden de
  `RevertTests.cs:100-103` hace innecesario mutar el combustible por separado.
