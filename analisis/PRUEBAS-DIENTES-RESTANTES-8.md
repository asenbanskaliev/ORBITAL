# Pruebas con dientes: resto 8 (ítem 211)

Séptima tanda. De las 12 suites que el índice todavía lista sin auditoría se
tomaron las cinco primeras por riesgo: `GameSettingsTests`, `BasePartTests`,
`TerrainCacheTests`, `SolarSystemLoaderTests` y `SystemMapFrameTests`, con
`SystemScaleTests` como quinta efectiva: `GameSettingsTests` ya tiene mutación
observada en `PRUEBAS-DIENTES-MENORES.md:16` (default `MaxPhysicsTimewarpIndex`
3 → 4, FALLÓ en `GameSettingsTests.cs:19`) bajo un nombre de prueba que hoy no
existe (`LosValoresDeFabrica_SonRazonables`; el actual es
`LosValoresDeFabrica_SonLosEscritos`), así que se pasó a la siguiente.

Método: mutación mínima en `src/Ors.Core/` → `dotnet build` del proyecto de
pruebas → `dotnet test --filter` de la prueba elegida → restaurar → recompilar y
confirmar verde. **Muerden 5 de 5.** Dos sondas extra: la cláusula «el extremo
se mide hasta el borde del cuerpo» no muerde (`SystemMapFrame.cs:47`), y en
cambio el reemplazo del override de radio sí muerde (`SolarSystem.cs:354-356`).
`src/` quedó idéntico, mismo agregado SHA-256.

`text
status: completed
summary: Cinco suites sin auditoría; las cinco pruebas fallan con la mutación directa y vuelven a verde al restaurar. src/ quedó idéntico (mismo agregado SHA-256).
files_changed:
  - analisis/PRUEBAS-DIENTES-RESTANTES-8.md: informe de las cinco mutaciones y de las dos sondas extra
evidencia:
  - dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj: "0 Advertencia(s)" y "0 Errores" en las seis compilaciones
  - SHA-256 agregado de src/**/*.cs (89 archivos): F1F94CAC7EF0D0055826C45BE50D4E69A0BF30028738CA39C1735367DFAB414C, antes y después
  - src/Ors.Core/Career/CareerRules.cs:282: Assert.Equal(118, PriceOf(base_core_2x2)) en BasePartTests.cs:37
  - src/Ors.Core/World/TerrainChunks.cs:295-299: Assert.NotSame(segundo,...) en TerrainCacheTests.cs:76
  - src/Ors.Core/World/SolarSystemLoader.cs:205: Assert.Equal(30_000.0, Atmosphere.Height, 3) en SolarSystemLoaderTests.cs:66
  - src/Ors.Core/World/SystemMapFrame.cs:56: Assert.True(pixels <= half) en SystemMapFrameTests.cs:28
  - src/Ors.Core/World/SolarSystem.cs:358: AssertClose(reference.Radius * radiusScale, actual.Radius) en SystemScaleTests.cs:90
  - git status --short: sin salida, antes y después de la tanda
mutation:
  - CareerRules.cs:282, Utility 100 → 90: FALLÓ en BasePartTests.cs:37 (Expected 118, Actual 108)
  - TerrainChunks.cs:295-299, desalojo por `First`/`RemoveFirst` en vez de `Last`/`RemoveLast`: FALLÓ en TerrainCacheTests.cs:76 (Assert.NotSame: same instance)
  - SolarSystemLoader.cs:205, altura de atmósfera × 2.0: FALLÓ en SolarSystemLoaderTests.cs:66 (Expected 30000, Actual 60000)
  - SystemMapFrame.cs:56, `Min` → `Max` del viewport: FALLÓ en SystemMapFrameTests.cs:28 (Uranus: 360,8 px de 360,0)
  - SolarSystem.cs:358, `radius * scale` → `radius`: FALLÓ en SystemScaleTests.cs:90 (696340000 esperado, 34817000 obtenido)
  - SystemMapFrame.cs:47, `+ body.Radius` quitado: SIGUIÓ VERDE (no muerde)
  - SolarSystem.cs:354-356, override `? own` → `? Length`: FALLÓ en SystemScaleTests.cs:90 (100 esperado, 2000 obtenido)
risks:
  - El diente de SystemMapFrameTests es fino: el rojo de la mutación `Min`→`Max` cae por 0,8 px sobre 360, y el margen de 8 % de SystemMapFrame.cs:56 es lo único que lo hace visible
  - El índice sigue diciendo «32 suites sin auditar» (AUDITORIAS-POR-MUTACION.md:221) mientras su propio recuento dice 12 (:188); la lista por riesgo no se regeneró
  - GameSettingsTests figura como sin auditar aunque PRUEBAS-DIENTES-MENORES.md:16 la mutó: la fila no se atribuye porque nombra una prueba renombrada
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `BasePartTests` | `LaPiezaExisteYSePagaComoUtility` | `src/Ors.Core/Career/CareerRules.cs:282`: `PartCategory.Utility => 100` → `=> 90` (el precio base de la categoría deja de ser el que la pieza paga) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `BasePartTests.cs:37`, `Expected: 118`, `Actual: 108` | **muerde** |
| 2 | `TerrainCacheTests` | `AlDesbordar_SeDescartaElMenosUsado` | `src/Ors.Core/World/TerrainChunks.cs:295-299`: desalojo `_lru.Last!`/`RemoveLast` → `_lru.First!`/`RemoveFirst` (se va el más reciente en vez del menos usado) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `TerrainCacheTests.cs:76`, `Assert.NotSame Failure: Values are the same instance` | **muerde** |
| 3 | `SolarSystemLoaderTests` | `ElSistemaPorDefecto_SobreviveLaIdaYVuelta` | `src/Ors.Core/World/SolarSystemLoader.cs:205`: `Height = entry.Atmosphere.Height` → `* 2.0` (la carga de archivo deja de devolver la atmósfera que el sistema tenía) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `SolarSystemLoaderTests.cs:66`, `Expected: 30000`, `Actual: 60000` | **muerde** |
| 4 | `SystemMapFrameTests` | `TodosLosCuerposEntranEnPantalla` | `src/Ors.Core/World/SystemMapFrame.cs:56`: `System.Math.Min(viewportWidth, viewportHeight)` → `Max` (el encuadre usa el lado mayor de la ventana) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `SystemMapFrameTests.cs:28`, `Uranus: 360,8 px de 360,0` | **muerde** (por 0,8 px) |
| 5 | `SystemScaleTests` | `ElPresetRealista_EscalaElRadio` | `src/Ors.Core/World/SolarSystem.cs:358`: `radius * scale` → `radius` (el preset deja de escalar el radio) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `SystemScaleTests.cs:90`, `Se esperaba 696340000 y se obtuvo 34817000 (tolerancia relativa 1E-09).` | **muerde** |
| 5b | `SystemScaleTests` | `ElPresetRealista_EscalaElRadio` | `src/Ors.Core/World/SolarSystem.cs:354-356`: el override `? own: Length` → `? Length: Length` (el factor propio del cuerpo deja de reemplazar a la escala global) | `Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1` — `SystemScaleTests.cs:90`, `Se esperaba 100 y se obtuvo 2000 (tolerancia relativa 1E-09).` | **muerde** |
| 4b | `SystemMapFrameTests` | `TodosLosCuerposEntranEnPantalla` | `src/Ors.Core/World/SystemMapFrame.cs:47`: `(body.SolarSystemPosition(time) - Center).Magnitude + body.Radius` → sin `+ body.Radius` (el extremo se mide al centro del cuerpo, no a su borde) | `Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 13 ms` | **no muerde** |

### Aserción que falta en la 4b

`SystemMapFrameTests.TodosLosCuerposEntranEnPantalla` afirma pixeles
(`(PositionOf(body).Magnitude + body.Radius) * Scale`) contra la misma
`Scale` que se calcula con el extremo. El `+ body.Radius` se cancela en la
división y sólo sobrevive la relación `r/d` del cuerpo más lejano, que en el
sistema por defecto es del orden de 1e-6. La aserción que falta es sobre
`FarthestRadius` mismo, sin pasar por `Scale`:

`csharp
double esperado = World.Bodies.Where(b => b.Parent == World.Root).Select(b => (b.SolarSystemPosition(0) - frame.Center).Magnitude + b.Radius).Append(World.Root.Radius).Max;

Assert.Equal(esperado, frame.FarthestRadius, 3);
`

Con esa comparación exacta el `+ body.Radius` de `SystemMapFrame.cs:47` deja de
ser invisible: la diferencia es del orden de 1,3e6 m sobre 2,9e12 m, muy por
encima de la tolerancia de 3 decimales. Alternativa más fuerte: un sistema
sintético cuyo cuerpo más lejano tenga un radio comparable a su semieje, caso
que el `SolarSystem` de fábrica no ofrece.

## Corridas literales

Las cinco mutadas:

`text
BasePartTests.LaPiezaExisteYSePagaComoUtility
  Con error Ors.Core.Tests.BasePartTests.LaPiezaExisteYSePagaComoUtility [9 ms]
   Assert.Equal Failure: Values differ
Expected: 118
Actual:   108
     at Ors.Core.Tests.BasePartTests.LaPiezaExisteYSePagaComoUtility in...\BasePartTests.cs:line 37
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 9 ms - Ors.Core.Tests.dll (net8.0)

TerrainCacheTests.AlDesbordar_SeDescartaElMenosUsado
  Con error Ors.Core.Tests.TerrainCacheTests.AlDesbordar_SeDescartaElMenosUsado [11 ms]
   Assert.NotSame Failure: Values are the same instance
     at Ors.Core.Tests.TerrainCacheTests.AlDesbordar_SeDescartaElMenosUsado in...\TerrainCacheTests.cs:line 76
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 11 ms - Ors.Core.Tests.dll (net8.0)

SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta
  Con error Ors.Core.Tests.SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta [47 ms]
   Assert.Equal Failure: Values are not within 3 decimal places
Expected: 30000 (rounded from 30000)
Actual:   60000 (rounded from 60000)
     at Ors.Core.Tests.SolarSystemLoaderTests.ElSistemaPorDefecto_SobreviveLaIdaYVuelta in...\SolarSystemLoaderTests.cs:line 66
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 47 ms - Ors.Core.Tests.dll (net8.0)

SystemMapFrameTests.TodosLosCuerposEntranEnPantalla
  Con error Ors.Core.Tests.SystemMapFrameTests.TodosLosCuerposEntranEnPantalla [12 ms]
   Uranus: 360,8 px de 360,0
     at Ors.Core.Tests.SystemMapFrameTests.TodosLosCuerposEntranEnPantalla in...\SystemMapFrameTests.cs:line 28
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 12 ms - Ors.Core.Tests.dll (net8.0)

SystemScaleTests.ElPresetRealista_EscalaElRadio
  Con error Ors.Core.Tests.SystemScaleTests.ElPresetRealista_EscalaElRadio [11 ms]
   Se esperaba 696340000 y se obtuvo 34817000 (tolerancia relativa 1E-09).
     at Ors.Core.Tests.SystemScaleTests.AssertClose(Double expected, Double actual) in...\SystemScaleTests.cs:line 249
   at Ors.Core.Tests.SystemScaleTests.ElPresetRealista_EscalaElRadio in...\SystemScaleTests.cs:line 90
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 11 ms - Ors.Core.Tests.dll (net8.0)
`

Las dos sondas extra:

`text
SystemMapFrame.cs:47 sin "+ body.Radius"
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 13 ms - Ors.Core.Tests.dll (net8.0)

SolarSystem.cs:354-356 con el override reemplazado por la escala global
   Se esperaba 100 y se obtuvo 2000 (tolerancia relativa 1E-09).
     at Ors.Core.Tests.SystemScaleTests.AssertClose(Double expected, Double actual) in...\SystemScaleTests.cs:line 249
   at Ors.Core.Tests.SystemScaleTests.ElPresetRealista_EscalaElRadio in...\SystemScaleTests.cs:line 90
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 11 ms - Ors.Core.Tests.dll (net8.0)
`

Restaurado todo y recompilado el proyecto de pruebas, la tanda vuelve a verde:

`text
BasePartTests + TerrainCacheTests + SolarSystemLoaderTests + SystemMapFrameTests + SystemScaleTests
Correctas! - Con error:     0, Superado:     5, Omitido:     0, Total:     5, Duración: 44 ms - Ors.Core.Tests.dll (net8.0)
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

- Una mutación por prueba, la más fina que conserva la forma de la regla; las
  otras pruebas de cada suite quedaron sin auditar (`ElCache_NoSuperaSuCapacidad`,
  `UnSistemaConDosRaices_SeRechaza`, `ElPresetNormal_NoCambiaNingunCuerpo`,
  `LaBaseEncimaDeUnMotor_LoDejaSinEncender`, `ElCentroEsLaRaizDelSistema`).
- No se corrió la suite completa: sólo `--filter` de la prueba elegida, una por
  corrida, siempre con `dotnet build` previo y sin `--no-build` sobre el binario
  mutado.
- `GameSettingsTests` no se volvió a mutar: la instrucción de la tanda era
  saltear la suite que ya tuviera informe con su mutación, y lo tiene. Que la
  prueba citada se haya renombrado es una discrepancia del informe viejo que
  esta tanda no corrige.
- Ni las pruebas ni el índice se tocaron; `PRUEBAS.md` tampoco, porque la cifra
  de suites auditadas la recalcula `tools/cobertura-mutacion.ps1`.

## Key Learnings

- Cinco de cinco muerden, pero dos dientes son finos: `SystemMapFrameTests`
  pasa a rojo por 0,8 px gracias al margen, y su cláusula de borde (`:47`) no se
  ve en absoluto porque `Scale` cancela el radio del cuerpo más lejano.
- El desalojo del cache murió por política y no por tamaño: invertir `Last` por
  `First` en `TerrainChunks.cs:295-299` deja el techo intacto y sólo lo detecta
  la prueba que mira identidad de objetos, no la que mira `Count`.
- La lista «sin auditar» del índice está desfasada de su propio recuento (32
  contra 12) y nombra una prueba de `GameSettingsTests` que ya no existe: la
  próxima tanda tiene que recalcularla con el script antes de elegir.
