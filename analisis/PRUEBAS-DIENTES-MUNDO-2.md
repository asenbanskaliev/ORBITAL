# Pruebas dientes — mundo, terreno y sistemas (ítem 175)

Cinco suites que no tenían ninguna mutación observada. Se eligió una prueba por
suite, se aplicó una mutación mínima en `src/Ors.Core/`, se compiló y se corrió
sólo esa prueba con `--filter`. Las cinco muerden.

Ninguna corrida ejecutó la suite completa: sólo el `--filter` indicado, más
`dotnet build` sobre `tests/Ors.Core.Tests/Ors.Core.Tests.csproj`.

## Mutaciones

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `DragModelTests` | `LaVelocidadTerminalConParacaidas_CoincideConLaIntegrada` | `Physics/DragModel.cs:59` `speed * speed` → `speed` en la magnitud del arrastre | rojo, `DragModelTests.cs:54` | muerde |
| 2 | `TerrainChunkTests` | `ElBordeDeDosTramosEsContinuo` | `World/TerrainChunks.cs:159` `steps` → `steps - 1` en `ForTile` | rojo, `TerrainChunkTests.cs:93` | muerde |
| 3 | `PlanetFeaturesTests` | `LosAnillosEstanFueraDelRadioDelPlaneta` | `World/PlanetFeatures.cs:162` `Require("Saturn")` → `Require("Earth")` para el radio del anillo | rojo, `PlanetFeaturesTests.cs:39` | muerde |
| 4 | `DifficultyTests` | `Realista_AplicaElIspYLasMasasDelOriginal` | `Career/DifficultyPreset.cs:370` `DryMassMultiplier = 0.25` → `0.2` | rojo, `DifficultyTests.cs:39` | muerde |
| 5 | `SystemOverrideTests` | `EnRealista_LaLunaEscalaSuGravedadPorElFactorPropio` | `Career/DifficultyPreset.cs:201` `["Moon"] = new(1.0, 1.0, 1.141)` → `new(1.0, 1.0, 1.0)` | rojo, `SystemOverrideTests.cs:75` | muerde |

## Pruebas que no muerden

No hay: las cinco fallaron con la mutación directa y volvieron a verde al
restaurar. No se aplicó una segunda mutación «fina» a ninguna, así que no se
declara diente corto ni se propone ninguna aserción faltante.

## Oráculos

Cada rojo es informativo porque el valor esperado no sale de la misma constante
que se mutó: el área del paracaídas se compara contra el literal `12.0`
(`DragModelTests.cs:28`) y el `v²` se contrasta por integración; el radio del
anillo se toma de `DefaultSolarSystem` (`PlanetFeaturesTests.cs:35`); los
multiplicadores se escriben a mano (`DifficultyTests.cs:39`); y `1.141` es un
literal local de la prueba (`SystemOverrideTests.cs:60`), no una lectura de
`BodyScaleOverrides`.

## Evidencia

El filtro de cada corrida fue `--filter "FullyQualifiedName~<suite>.<prueba>"`,
abreviado abajo como `…~`. La compilación fue siempre
`dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj -v q --nologo` y la
corrida `dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build
--nologo --filter "…"`.

`text
dotnet test --filter "…~DragModelTests.LaVelocidadTerminalConParacaidas_CoincideConLaIntegrada" (con speed*speed → speed):
   terminal=7,666811 m/s, integrada=56,685509 m/s, error relativo=6,39E+000
     at Ors.Core.Tests.DragModelTests.LaVelocidadTerminalConParacaidas_CoincideConLaIntegrada in <repo>-worktrees\ors-mundo2\tests\Ors.Core.Tests\DragModelTests.cs:line 54

dotnet test --filter "…~TerrainChunkTests.ElBordeDeDosTramosEsContinuo" (con steps → steps - 1):
   Assert.Equal Failure: Values are not within tolerance 9,9999999999999998E-13
Expected: 0,39950000000000002
Actual:   0,40000000000000002
     at Ors.Core.Tests.TerrainChunkTests.ElBordeDeDosTramosEsContinuo in <repo>-worktrees\ors-mundo2\tests\Ors.Core.Tests\TerrainChunkTests.cs:line 93

dotnet test --filter "…~PlanetFeaturesTests.LosAnillosEstanFueraDelRadioDelPlaneta" (con Require("Earth")):
   el anillo interior (377964 m) quedaria dentro del planeta (2911600 m)
     at Ors.Core.Tests.PlanetFeaturesTests.LosAnillosEstanFueraDelRadioDelPlaneta in <repo>-worktrees\ors-mundo2\tests\Ors.Core.Tests\PlanetFeaturesTests.cs:line 39

dotnet test --filter "…~DifficultyTests.Realista_AplicaElIspYLasMasasDelOriginal" (con DryMassMultiplier 0.2):
   Assert.Equal Failure: Values are not within 9 decimal places
Expected: 0,25 (rounded from 0,25)
Actual:   0,20000000000000001 (rounded from 0,20000000000000001)
     at Ors.Core.Tests.DifficultyTests.Realista_AplicaElIspYLasMasasDelOriginal in <repo>-worktrees\ors-mundo2\tests\Ors.Core.Tests\DifficultyTests.cs:line 39

dotnet test --filter "…~SystemOverrideTests.EnRealista_LaLunaEscalaSuGravedadPorElFactorPropio" (con Moon 1.141 → 1.0):
   Se esperaba 1,62022 y se obtuvo 1,42 (tolerancia relativa 1E-09).
     at Ors.Core.Tests.SystemOverrideTests.EnRealista_LaLunaEscalaSuGravedadPorElFactorPropio in <repo>-worktrees\ors-mundo2\tests\Ors.Core.Tests\SystemOverrideTests.cs:line 75

línea base de las cinco, antes de mutar:
Correctas! - Con error:     0, Superado:     5, Omitido:     0, Total:     5, Duración: 98 ms - Ors.Core.Tests.dll (net8.0)

restauradas, de a una:
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 18 ms - Ors.Core.Tests.dll (net8.0)   # DragModelTests
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 4 ms - Ors.Core.Tests.dll (net8.0)    # TerrainChunkTests
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 32 ms - Ors.Core.Tests.dll (net8.0)   # PlanetFeaturesTests
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 9 ms - Ors.Core.Tests.dll (net8.0)    # DifficultyTests
Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 11 ms - Ors.Core.Tests.dll (net8.0)   # SystemOverrideTests
`

## `src/` idéntico

90 archivos bajo `src/`, una línea `hash  ruta` por archivo, ordenada por ruta,
volcada a un archivo y hasheada con SHA-256. Antes y después de la tanda:

`text
antes:   AD7157213E5D01957207E890DA2F5F74E47E75B6892C3FE87BA922CE90ED78AC
después: AD7157213E5D01957207E890DA2F5F74E47E75B6892C3FE87BA922CE90ED78AC
Compare-Object de las dos listas: sin diferencias.
`

`dotnet build` creó `src/Ors.Core/bin` y `src/Ors.Core/obj`, que no existían al
empezar y están en `.gitignore`; no se borraron.

## Key Learnings

- Las cinco muerden con una mutación de una sola expresión, sin tocar las
  pruebas: el terreno y los sistemas no estaban ciegos, sólo sin auditar.
- El caso más filoso es `PlanetFeaturesTests`: el oráculo sale de
  `DefaultSolarSystem`, así que cualquier cuerpo equivocado en la fábrica de
  anillos se ve; el que no se ve es el valor de la opacidad, que sólo se acota.
- `DifficultyTests` y `SystemOverrideTests` escriben los multiplicadores a mano
  (`0.25`, `1.141`), así que no comparten constante con la producción: los dos
  son oráculos reales, no espejos.
