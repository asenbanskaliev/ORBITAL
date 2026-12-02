# Pruebas dientes final (ítem 214)

Cierre del mapa de mutación. `tools/cobertura-mutacion.ps1` imprime **7** suites
sin auditoría, no nueve: las cuenta desde las tablas y desde `--list-tests`, así
que manda el script. Se auditó **una prueba por suite**, de la primera a la
última, con una mutación mínima en producción, `dotnet build` y `--filter` a esa
sola prueba, y restauración con recompilación y verde.

**Muerden 7 de 7.** Ninguna suite quedó sin auditar. Ninguna de estas siete es
sólo utilidades: todas tienen una regla aislada que mutar. Quedan **24 de las 31**
pruebas de estas suites sin auditar (una por suite era el encargo).

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `BalloonTests` | `AgotadoElGas_ElGloboDejaDeSustentarYCae` | `src/Ors.Core/Parts/BalloonRules.cs:197` quitar `&& RemainingGas(part) > 0.0` de `IsInflated` | FALLÓ, `BalloonTests.cs:151` | muerde |
| 2 | `BalloonActionTests` | `SinAtmosfera_NoSePuedeInflarElGlobo` | `src/Ors.Core/Parts/BalloonRules.cs:234-238` quitar la guarda de densidad de `TryInflate` | FALLÓ, `BalloonActionTests.cs:104` | muerde |
| 3 | `GameSettingsTests` | `LosValoresFueraDeRango_SeRecortan` | `src/Ors.Core/Settings/GameSettings.cs:46` tope del warp `0, 3` → `0, 4` | FALLÓ, `GameSettingsTests.cs:80` | muerde |
| 4 | `RailsSafetyTests` | `ElSaltoEnRieles_NoAtraviesaLaAtmosfera` | `src/Ors.Core/Physics/FlightSimulator.cs:1139` quitar el término de atmósfera de `IsBlockedAt` (`return false`) | FALLÓ, `RailsSafetyTests.cs:54` | muerde |
| 5 | `RailsWaterTests` | `LaSuperficieDelMar_EstaSobreElNivelDelTerreno` | `src/Ors.Core/World/SolarSystem.cs:190-192` `SurfaceRadiusAt` sin el `Max` contra `SeaLevel` | FALLÓ, `RailsWaterTests.cs:122` | muerde |
| 6 | `SphereOfInfluenceTests` | `EntrarEnLaEsferaLunar_CambiaElCuerpoCentral` | `src/Ors.Core/Physics/FlightSimulator.cs:1257` `entryMargin` 0,999 → 0 | FALLÓ, `SphereOfInfluenceTests.cs:63` | muerde |
| 7 | `SystemDataTests` | `LaTierraTieneMar` | `src/Ors.Core/World/DefaultSolarSystem.cs:127` `oceanDepth` 5 000 → 0 en la Tierra | FALLÓ, `SystemDataTests.cs:66` | muerde |

## Las que no muerden

Ninguna. No hay aserción faltante que declarar en esta tanda.

## Lo que queda sin auditar

Una prueba por suite, según el encargo. Las otras 24 de estas siete suites siguen
sin mutación observada:

- `BalloonTests` (1 de 4): `SinAtmosfera_ElGloboNoSustenta`, `ConDensidad_ElGloboSustenta`, `ElGloboNoAlteraLaFlotacionEnAgua`.
- `BalloonActionTests` (1 de 4): `ConAtmosfera_ElGloboSeInflaDesdeLaZonaDeAccion`, `UnGloboInflado_SePuedeDesinflar`, `ElGloboAgotado_NoSePuedeInflar`.
- `GameSettingsTests` (1 de 10): `LosValoresDeFabrica_SonLosEscritos`, `GuardarYCargar_ConservaTodo`, `Clamped_ConservaLaDificultadElegida`, `Clamped_ConValorFueraDelEnum_CaeEnNormal`, `UnArchivoRoto_…`, `UnArchivoVacio_…`, `UnArchivoInexistente_…`, `GuardarYCargar_ArchivoReal`, `AlGuardar_TambienSeRecorta`.
- `RailsSafetyTests` (1 de 3): `ElSaltoEnRieles_NoAtraviesaElTerreno`, `UnSaltoQueNoCruzaNada_SePropagaEntero`.
- `RailsWaterTests` (1 de 2): `UnSaltoQueTerminaBajoElMar_SeCorta`.
- `SphereOfInfluenceTests` (1 de 5): `AlEntrar_LaPosicionEsContinua`, `SalirDeLaEsferaLunar_VuelveALaTierra`, `EnElBorde_NoOscilaEntreCuerpos`, `NaveEnElSuelo_PermaneceEnLaTierra`.
- `SystemDataTests` (1 de 3): `LaTierraTieneLosDatosDelOriginal`, `TodosLosCuerposTienenRadioYGravedadPositivos`.

## Evidencia

`text
1  dotnet build: Compilación correcta. 0 Advertencia(s) 0 Errores
   dotnet test --filter FullyQualifiedName~BalloonTests.AgotadoElGas_ElGloboDejaDeSustentarYCae
   Con error Ors.Core.Tests.BalloonTests.AgotadoElGas_ElGloboDejaDeSustentarYCae [120 ms]
   Mensaje de error: Assert.False Failure
     at Ors.Core.Tests.BalloonTests.AgotadoElGas_ElGloboDejaDeSustentarYCae in...\BalloonTests.cs:line 151
   restaurado + compilado: Correctas!... Superado: 1

2  dotnet test --filter FullyQualifiedName~BalloonActionTests.SinAtmosfera_NoSePuedeInflarElGlobo
   Con error Ors.Core.Tests.BalloonActionTests.SinAtmosfera_NoSePuedeInflarElGlobo [17 ms]
   Mensaje de error: Assert.False Failure
     at Ors.Core.Tests.BalloonActionTests.SinAtmosfera_NoSePuedeInflarElGlobo in...\BalloonActionTests.cs:line 104
   restaurado: Correctas! Superado: 1

3  dotnet test --filter FullyQualifiedName~GameSettingsTests.LosValoresFueraDeRango_SeRecortan
   Mensaje de error: Assert.Equal Failure: Values differ
     at Ors.Core.Tests.GameSettingsTests.LosValoresFueraDeRango_SeRecortan in...\GameSettingsTests.cs:line 80
   restaurado: Correctas! Superado: 1

4  dotnet test --filter FullyQualifiedName~RailsSafetyTests.ElSaltoEnRieles_NoAtraviesaLaAtmosfera
     at Ors.Core.Tests.RailsSafetyTests.ElSaltoEnRieles_NoAtraviesaLaAtmosfera in...\RailsSafetyTests.cs:line 54
   Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1
   restaurado: Correctas! Superado: 1

5  dotnet test --filter FullyQualifiedName~RailsWaterTests.LaSuperficieDelMar_EstaSobreElNivelDelTerreno
   Mensaje de error: Assert.Equal Failure: Values are not within 6 decimal places
     at Ors.Core.Tests.RailsWaterTests.LaSuperficieDelMar_EstaSobreElNivelDelTerreno in...\RailsWaterTests.cs:line 122
   restaurado: Correctas! Superado: 1

6  dotnet test --filter FullyQualifiedName~SphereOfInfluenceTests.EntrarEnLaEsferaLunar_CambiaElCuerpoCentral
   Mensaje de error: Assert.Equal Failure: Strings differ
     at Ors.Core.Tests.SphereOfInfluenceTests.EntrarEnLaEsferaLunar_CambiaElCuerpoCentral in...\SphereOfInfluenceTests.cs:line 63
   restaurado: Correctas! Superado: 1

7  dotnet test --filter FullyQualifiedName~SystemDataTests.LaTierraTieneMar
     at Ors.Core.Tests.SystemDataTests.LaTierraTieneMar in...\SystemDataTests.cs:line 66
   Con error! - Con error: 1, Superado: 0, Omitido: 0, Total: 1
   restaurado: Correctas! Superado: 1
`

## Integridad de `src/`

`Get-FileHash -Algorithm SHA256` sobre los 92 archivos `.cs` de `src/`, antes y
después de la tanda, y `Compare-Object` entre ambos listados: **sin
diferencias**. Las cinco piezas mutadas volvieron a su hash original
(`BalloonRules.cs` FD28D60F…, `GameSettings.cs` 08328EF1…,
`FlightSimulator.cs` C345430B…, `SolarSystem.cs` F6718310…,
`DefaultSolarSystem.cs` 7FB3F454…).

## Límite del índice

La sección «Suites sin auditar, por riesgo» de `AUDITORIAS-POR-MUTACION.md`
(líneas 235-291) todavía dice **32** y nombra entre ellas a seis de estas siete,
que ya tienen fila en la tabla generada. La cifra viva del script es 7, y este
informe audita esas siete: la lista manual quedó vieja y la recalcula
`-Actualizar`. No se editó el índice.

## Key Learnings

- Las siete suites que el script daba sin auditar tienen todas una regla aislada y
  una prueba que la vigila: el mapa se cierra sin excepciones ni utilidades puras.
- El globo, el agua y la esfera de influencia se defienden con guardas de una
  línea (`IsInflated`, `IsBlockedAt`, `SurfaceRadiusAt`); quitarlas es la mutación
  más barata y las tres pruebas la detectan.
- `SystemDataTests` se vigila mutando el dato, no el código: `oceanDepth` de la
  Tierra a cero tumba `LaTierraTieneMar`, así que los números de la referencia están
  cubiertos por al menos una prueba.
