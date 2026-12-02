# Pruebas con dientes: resto 7 (ítem 210)

Sexta tanda. La lista «sin auditar» del índice está atrasada: de las 32 que
marca, 21 ya tienen informe con su mutación. Quedan 11 sin informe propio, y se
tomaron las cinco primeras por riesgo: `BasePartTests` (R3, posición 17),
`TerrainCacheTests`, `SolarSystemLoaderTests`, `SystemMapFrameTests` y
`SystemScaleTests` (R4, posiciones 18 a 21). `BasePartTests` sólo se citaba de
paso en `PRUEBAS-DIENTES-CARRERA.md:150-153` como víctima *prevista* de otra
mutación; esta tanda la corre de verdad.

Método: mutación mínima en `src/Ors.Core/` → `dotnet build` del proyecto de
pruebas → `dotnet test --filter` de la prueba elegida → restaurar → compilar y
confirmar verde. **Muerden 4 de 5.**

La que no muerde es `SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta`:
el escrito de ida y vuelta puede perder dos campos y la prueba sigue verde.

`text
status: completed
summary: Cinco suites sin informe previo; cuatro pruebas muerden y la de ida y vuelta del sistema solar no. src/ quedó idéntico (mismo agregado SHA-256).
files_changed:
  - analisis/PRUEBAS-DIENTES-RESTANTES-7.md: informe de las cinco mutaciones
evidencia:
  - dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj: "0 Advertencia(s)" y "0 Errores" en las ocho compilaciones
  - SHA-256 agregado de src/**/*.cs (89 archivos): F1F94CAC7EF0D0055826C45BE50D4E69A0BF30028738CA39C1735367DFAB414C, antes y después
  - tests/Ors.Core.Tests/BasePartTests.cs:37: Assert.Equal(118, CareerRules.PriceOf("base_core_2x2"))
  - tests/Ors.Core.Tests/TerrainCacheTests.cs:71: Assert.Same(primero, banco.Pedir(0)) tras desbordar
  - tests/Ors.Core.Tests/SolarSystemLoaderTests.cs:64-68: la ida y vuelta compara altura de atmósfera y semieje de la Luna, no el relieve ni el mar
  - tests/Ors.Core.Tests/SystemMapFrameTests.cs:28: Assert.True(pixels <= half + 1e-6)
  - tests/Ors.Core.Tests/SystemScaleTests.cs:159: AssertClose(SOI esperada, actual) con el exponente 0,4
mutation:
  - CareerRules.cs:282 PartCategory.Utility 100 → 90: FALLÓ en BasePartTests.cs:37 (Expected 118, Actual 108)
  - TerrainChunks.cs:286-287 refresco LRU quitado: FALLÓ en TerrainCacheTests.cs:71 (Assert.Same)
  - SolarSystemLoader.cs:130 MaxTerrainHeight → 0: SIGUIÓ VERDE
  - SolarSystemLoader.cs:131 SeaLevel → null: SIGUIÓ VERDE
  - SystemMapFrame.cs:56 Min → Max del viewport: FALLÓ en SystemMapFrameTests.cs:28 (Uranus: 360,8 px de 360,0)
  - KeplerSolver.cs:58 exponente de la SOI 0,4 → 0,5: FALLÓ en SystemScaleTests.cs:159 (33325302,169 vs 33767791,719)
risks:
  - SolarSystemLoaderTests.cs:153 (`GuardarYCargar_ArchivoReal`) sólo afirma la cantidad de cuerpos, así que no cubre el hueco de la fila 3
  - Una mutación por prueba: las otras tres pruebas de TerrainCacheTests y las nueve restantes de SolarSystemLoaderTests quedan sin auditar
  - El índice no se tocó: estas cinco suites siguen en la lista de «sin auditar» hasta que `tools/cobertura-mutacion.ps1 -Actualizar` recalcule
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `BasePartTests` | `LaPiezaExisteYSePagaComoUtility` | `src/Ors.Core/Career/CareerRules.cs:282`: `PartCategory.Utility => 100` → `90` (la categoría deja de costar lo que la prueba declara) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `BasePartTests.cs:37`, `Expected: 118`, `Actual: 108` | **muerde** |
| 2 | `TerrainCacheTests` | `AlDesbordar_SeDescartaElMenosUsado` | `src/Ors.Core/World/TerrainChunks.cs:286-287`: se quitó `_lru.Remove(node); _lru.AddFirst(node);` del acierto (un acierto deja de marcar el tramo como el más reciente) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `TerrainCacheTests.cs:71`, `Assert.Same Failure` | **muerde** |
| 3 | `SolarSystemLoaderTests` | `ElSistemaPorDefecto_SobreviveLaIdaYVuelta` | `src/Ors.Core/World/SolarSystemLoader.cs:130`: `MaxTerrainHeight = body.MaxTerrainHeight` → `0` (el escrito pierde el relieve) | `Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1` | **no muerde** |
| 3b | `SolarSystemLoaderTests` | `ElSistemaPorDefecto_SobreviveLaIdaYVuelta` | `src/Ors.Core/World/SolarSystemLoader.cs:131`: `SeaLevel = body.SeaLevel` → `null` (el escrito pierde el océano, segundo sondeo) | `Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1` | **no muerde** |
| 4 | `SystemMapFrameTests` | `TodosLosCuerposEntranEnPantalla` | `src/Ors.Core/World/SystemMapFrame.cs:56`: `System.Math.Min(viewportWidth, viewportHeight)` → `Max` (la escala se calcula con el lado largo) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `SystemMapFrameTests.cs:28`, `Uranus: 360,8 px de 360,0` | **muerde** |
| 5 | `SystemScaleTests` | `ElPresetRealista_EscalaLaAtmosferaYLaSOI` | `src/Ors.Core/Orbital/KeplerSolver.cs:58`: exponente `0.4` → `0.5` en `r_soi = a * (m/M)^0.4 * multiplicador` | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `SystemScaleTests.cs:159`, esperado `33325302,169268284`, obtenido `33767791,71881958` | **muerde** |

### La que no muerde: `SolarSystemLoaderTests` fila 3

La prueba declara que «un sistema solar definido en un archivo se juega igual
que el que viene en código», y su ida y vuelta sólo compara cantidad de cuerpos,
radio de la Tierra, gravedad, padre, masa, altura de atmósfera y semieje de la
Luna (`SolarSystemLoaderTests.cs:56-68`). Los dos campos que `FromSystem` escribe
en `SolarSystemLoader.cs:130-131` no tienen lector en ninguna aserción: el
relieve y el nivel del mar pueden perderse sin que se note. El segundo caso de
archivo tampoco los cubre, porque sólo afirma `Assert.Equal(40, loaded.Bodies.Count)`
(`SolarSystemLoaderTests.cs:153`).

La aserción que faltaría, junto a las de `:64-68`:

`csharp
// El relieve y el mar también vuelven: son los dos campos que la ida y vuelta
// no miraba y que deciden dónde termina el terreno y dónde empieza el océano.
CelestialBody originalEarth = original.Require("Earth");
Assert.Equal(originalEarth.MaxTerrainHeight, earth.MaxTerrainHeight, 3);
Assert.Equal(originalEarth.SeaLevel, earth.SeaLevel);
`

En el día de la auditoría no se arregló: la prueba quedó como estaba. El ítem 233
de `TODO.md` la cerró después; ver «Corrección del 29/11/2026».

Las cinco corridas mudadas, literales:

`text
FullyQualifiedName~BasePartTests.LaPiezaExisteYSePagaComoUtility
  Con error Ors.Core.Tests.BasePartTests.LaPiezaExisteYSePagaComoUtility [9 ms]
  Mensaje de error:
   Assert.Equal Failure: Values differ
Expected: 118
Actual:   108
     at Ors.Core.Tests.BasePartTests.LaPiezaExisteYSePagaComoUtility in...\BasePartTests.cs:line 37
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 9 ms

FullyQualifiedName~TerrainCacheTests.AlDesbordar_SeDescartaElMenosUsado
  Con error Ors.Core.Tests.TerrainCacheTests.AlDesbordar_SeDescartaElMenosUsado [16 ms]
  Mensaje de error:
   Assert.Same Failure: Values are not the same instance
Expected: TerrainChunk { EndAngle = 0,002, Heights = [1186,1808209880726, 1183,9536046102016, 1182,0940484454281], SampleCount = 3, StartAngle = 0, StepAngle = 0,001, ··· }
Actual:   TerrainChunk { EndAngle = 0,002, Heights = [1186,1808209880726, 1183,9536046102016, 1182,0940484454281], SampleCount = 3, StartAngle = 0, StepAngle = 0,001, ··· }
     at Ors.Core.Tests.TerrainCacheTests.AlDesbordar_SeDescartaElMenosUsado in...\TerrainCacheTests.cs:line 71
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 16 ms

FullyQualifiedName~SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta   (MaxTerrainHeight = 0)
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 48 ms

FullyQualifiedName~SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta   (SeaLevel = null)
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 46 ms

FullyQualifiedName~SystemMapFrameTests.TodosLosCuerposEntranEnPantalla
  Con error Ors.Core.Tests.SystemMapFrameTests.TodosLosCuerposEntranEnPantalla [11 ms]
  Mensaje de error:
   Uranus: 360,8 px de 360,0
     at Ors.Core.Tests.SystemMapFrameTests.TodosLosCuerposEntranEnPantalla in...\SystemMapFrameTests.cs:line 28
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 11 ms

FullyQualifiedName~SystemScaleTests.ElPresetRealista_EscalaLaAtmosferaYLaSOI
  Con error Ors.Core.Tests.SystemScaleTests.ElPresetRealista_EscalaLaAtmosferaYLaSOI [13 ms]
  Mensaje de error:
   Se esperaba 33325302,169268284 y se obtuvo 33767791,71881958 (tolerancia relativa 1E-09).
     at Ors.Core.Tests.SystemScaleTests.AssertClose(Double expected, Double actual) in...\SystemScaleTests.cs:line 249
     at Ors.Core.Tests.SystemScaleTests.ElPresetRealista_EscalaLaAtmosferaYLaSOI in...\SystemScaleTests.cs:line 159
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 13 ms
`

Restauradas las cinco y recompilado el proyecto de pruebas, la tanda vuelve a verde:

`text
BasePartTests + TerrainCacheTests + SolarSystemLoaderTests + SystemMapFrameTests + SystemScaleTests
  Correctas! - Con error:     0, Superado:     5, Omitido:     0, Total:     5, Duración: 44 ms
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

## Suites que quedan sin informe

El índice dice 32; con esta tanda quedan **6** sin ninguna mutación observada:
`SystemDataTests`, `SphereOfInfluenceTests`, `RailsSafetyTests`, `RailsWaterTests`,
`BalloonTests` y `BalloonActionTests`. `RailsWaterTests` se cita en
`PRUEBAS-DIENTES-AGUA.md:133-136` sólo para decir que la mutación del `Max` del
mar también la haría fallar, sin haberla corrido. Las otras 26 de la lista ya
tienen fila en la tabla del índice o en un informe posterior a él.

## Límites

- Una mutación por prueba, la más fina que conserva la forma de la regla; en la
  fila 3 se agregó un segundo sondeo porque el primero pasó y hacía falta saber
  si el hueco era de un campo o del bloque.
- No se corrió la suite completa: sólo `--filter` de la prueba elegida, una por
  corrida, siempre con `dotnet build` previo y sin `--no-build` sobre el binario
  mutado.
- Ni las pruebas ni el índice se tocaron, y la aserción faltante de la fila 3
  quedó propuesta y no escrita.

## Corrección del 29/11/2026

La fila 3 y la 3b quedaron cerradas. `ElSistemaPorDefecto_SobreviveLaIdaYVuelta`
lee de vuelta los dos campos que la fila decía sin lector, con el literal del
original al lado (`tests/Ors.Core.Tests/SolarSystemLoaderTests.cs:76-82`):

`csharp
Assert.Equal(1_889.82, earth.MaxTerrainHeight, 3);
Assert.Equal(originalEarth.MaxTerrainHeight, earth.MaxTerrainHeight, 3);
Assert.True(earth.HasWater);
Assert.Equal(originalEarth.SeaLevel, earth.SeaLevel);
`

Las dos mutaciones de la tabla se volvieron a correr en este árbol, con
`dotnet build` y `--filter FullyQualifiedName~SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta`:

`text
SolarSystemLoader.cs:152 "MaxTerrainHeight = body.MaxTerrainHeight" → "0"
   Assert.Equal Failure: Values are not within 3 decimal places
  Expected: 1889,8199999999999 (rounded from 1889,8199999999999)
  Actual:   0 (rounded from 0)
     at Ors.Core.Tests.SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta... SolarSystemLoaderTests.cs:line 79
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1

SolarSystemLoader.cs:153 "SeaLevel = body.SeaLevel" → "null"
   Assert.True Failure
  Expected: True
  Actual:   False
     at Ors.Core.Tests.SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta... SolarSystemLoaderTests.cs:line 81
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1
`

Las líneas del cargador son las de hoy: `FromSystem` crece y las dos que la tabla
cita como `130-131` están ahora en `152-153`. Restaurado `SolarSystemLoader.cs`,
la prueba vuelve a verde. La aserción que la fila 3 proponía se aplicó tal cual,
salvo el `Assert.True(earth.HasWater)`, que se agregó para fijar el efecto del
`SeaLevel` en el cuerpo y no sólo la igualdad del campo.

## Key Learnings

- La única que no muerde es la que compara *dos construcciones del mismo código*:
  sin un literal o un valor de la referencia al lado, la ida y vuelta no distingue
  «no se guardó» de «se guardó bien».
- El diente de `TerrainCacheTests` está en el refresco del acierto: con
  `_lru.Remove/AddFirst` quitado, las dos aserciones de `Count` (`:59` y `:67`)
  pasaron y sólo cayó `Assert.Same` (`:71`); la cota sola no distingue políticas.
- `SystemScaleTests` muere en el primer cuerpo con override: con escalas
  uniformes el cociente `m/M` de la SOI es invariante, así que el exponente 0,4
  sólo lo fijan los cuerpos que declaran su propia escala.
