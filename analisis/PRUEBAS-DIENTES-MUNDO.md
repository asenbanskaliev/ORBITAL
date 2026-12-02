# Dientes de `WorldTests`, `TelemetryTests`, `PartLibraryTests` y `ChallengeTests`

Ítem 170. Cinco mutaciones mínimas, una por regla, aplicadas en `src/Ors.Core/`,
compiladas y corridas con `--filter` sobre una sola prueba cada vez. **Muerden dos
de cinco.** Ninguna prueba fue modificada: lo que falta se describe, no se arregla.

Dos salvedades sobre el encargo:

- La regla 1 ofrecía «gravedad por altura **o** radio de superficie». Se auditó la
  gravedad porque `SolarSystem.SurfaceRadiusAt` (`SolarSystem.cs:189`) y `SeaLevel`
  (`CelestialBody.cs:106`) no tienen **ninguna** referencia en `WorldTests.cs`; esa
  mitad de las reglas 1 y 2 no es auditable en esta suite.
- `WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso` ya figuraba como «muerde» en
  `AUDITORIAS-POR-MUTACION.md:71`, así que el aporte nuevo son cuatro pruebas.
- `TelemetryTests` no tiene primitiva de masa, empuje/peso, delta-v ni fase: sus
  siete pruebas cubren muestreo, buffer y estadísticas. Se eligió lo más cercano,
  la estadística derivada.

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `WorldTests` | `Gravedad_SigueLaLeyDelCuadradoInverso` | `CelestialBody.cs:144` `Mass / (radius * radius)` → `Mass / radius` | FALLÓ en `WorldTests.cs:111`: `Assert.Equal Failure: Values are not within 6 decimal places` | muerde |
| 2 | `WorldTests` | `AtmosferaTerrestre_DecaeYSeAnulaEnElBorde` | `CelestialBody.cs:49` `(Exp(-Curve*ratio) - Exp(-Curve)) * SurfaceDensity` → `Exp(-Curve*ratio) * SurfaceDensity` | FALLÓ en `WorldTests.cs:90`: `Assert.Equal Failure: Values are not within 9 decimal places` | muerde |
| 3 | `TelemetryTests` | `LasEstadisticas_SalenDeLasMuestras` | `TelemetryRecorder.cs:101` `_samples.Max(s => s.Altitude)` → `_samples[0].Altitude` | SIGUIÓ VERDE (`Superado: 1`) | no muerde |
| 4 | `PartLibraryTests` | `PiezaConValoresInvalidos_SeRechaza` | `PartLibraryFile.cs:164` `!(width > 0)` → `width <= 0` | SIGUIÓ VERDE (`Superado: 5`) | no muerde |
| 5 | `ChallengeTests` | `LosTresDesafiosDelCatalogoTienenPasosAlcanzables` | `ChallengeStep.cs:84` `flight.Altitude >= MinimumAltitude` → `flight.Altitude >= MinimumAltitude * 0.5` | SIGUIÓ VERDE (`Superado: 1`) | no muerde |

## Aserción que faltaría (no aplicada)

**3. `TelemetryTests.LasEstadisticas_SalenDeLasMuestras`.** «Pico» acepta cualquier
muestra porque la prueba sólo exige `PeakAltitude > 0` (`TelemetryTests.cs:106`) y
el vuelo de prueba está en órbita circular: todas las muestras quedan a la misma
altura, así que ni siquiera un `Assert.Equal(Samples.Max(...), PeakAltitude)` separa
`Max` de `Samples[0]`. Falta un vuelo con dos alturas distintas: registrar, subir la
nave, registrar de nuevo y afirmar que `PeakAltitude` es la mayor **y** que
`FinalFuel` cambió tras un encendido (hoy `InitialFuel` y `FinalFuel` también son
indistinguibles: no hay consumo en la ventana).

**4. `PartLibraryTests.PiezaConValoresInvalidos_SeRechaza`.** La teoría cubre
`Width: 0`, `Height: -1`, `DryMass: -0.1`, `FuelCapacity: -1` y `Thrust` sin `Isp`;
ningún caso envía `NaN`. El comentario de `PartLibraryFile.cs:163` dice que se
compara con `!(x > 0)` justamente «para que un NaN tampoco pase», y ese matiz no
tiene prueba: cambiar la comparación por `x <= 0` deja las cinco filas verdes.
Falta una pieza con `Width = double.NaN` (vía `FromFile`, porque `NaN` no es JSON
válido) que exija `PartLibraryException` con «dimensiones»; `Height`
(`PartLibraryFile.cs:169`) repite la misma forma sin cobertura.

**5. `ChallengeTests.LosTresDesafiosDelCatalogoTienenPasosAlcanzables`.** La prueba
es de existencia en dos puntos: 1 m sobre el terreno (`ChallengeTests.cs:237`) y
`MinimumAltitude + 500` (`ChallengeTests.cs:109`). Cualquier umbral dentro de ese
intervalo, incluida la mitad del declarado, satisface ambos extremos. Falta el borde:
con `MinimumAltitude - 1` el paso debe dar `false` y con `MinimumAltitude` exacto,
`true`. El mismo hueco tiene `LosPasosSeCumplenEnOrden` (mínimo 2 000 m, probado a
1 m y a 5 000 m, `ChallengeTests.cs:162`).

## Evidencia

`text
dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj  -> 0 Advertencia(s) / 0 Errores
# 1
dotnet test... --filter 'FullyQualifiedName~WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso'
  Con error Ors.Core.Tests.WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso [25 ms]
  Assert.Equal Failure: Values are not within 6 decimal places
  at Ors.Core.Tests.WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso in.../WorldTests.cs:line 111
# 2
dotnet test... --filter 'FullyQualifiedName~WorldTests.AtmosferaTerrestre_DecaeYSeAnulaEnElBorde'
  Con error Ors.Core.Tests.WorldTests.AtmosferaTerrestre_DecaeYSeAnulaEnElBorde [16 ms]
  Assert.Equal Failure: Values are not within 9 decimal places
  at Ors.Core.Tests.WorldTests.AtmosferaTerrestre_DecaeYSeAnulaEnElBorde in.../WorldTests.cs:line 90
# 3
dotnet test... --filter 'FullyQualifiedName~TelemetryTests.LasEstadisticas_SalenDeLasMuestras'
  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
# 4
dotnet test... --filter 'FullyQualifiedName~PartLibraryTests.PiezaConValoresInvalidos_SeRechaza'
  Correctas! - Con error: 0, Superado: 5, Omitido: 0, Total: 5
# 5
dotnet test... --filter 'FullyQualifiedName~ChallengeTests.LosTresDesafiosDelCatalogoTienenPasosAlcanzables'
  Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
# restauración
src, 90 archivos fuente, SHA-256 agregado antes:  C1AC10DAA0DA3A8F96A221B1DEEB1DAF781C340CEE18F46DC9828EAC59235261
src, 90 archivos fuente, SHA-256 agregado después: C1AC10DAA0DA3A8F96A221B1DEEB1DAF781C340CEE18F46DC9828EAC59235261
# verde tras restaurar (mismos cinco filtros)
WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso      -> Correctas! - Con error: 0, Superado: 1
WorldTests.AtmosferaTerrestre_DecaeYSeAnulaEnElBorde  -> Correctas! - Con error: 0, Superado: 1
TelemetryTests.LasEstadisticas_SalenDeLasMuestras     -> Correctas! - Con error: 0, Superado: 1
PartLibraryTests.PiezaConValoresInvalidos_SeRechaza   -> Correctas! - Con error: 0, Superado: 5
ChallengeTests.LosTresDesafiosDelCatalogo...          -> Correctas! - Con error: 0, Superado: 1
`

`grep -n "SurfaceRadiusAt|SeaLevel|TerrainHeightAt" tests/Ors.Core.Tests/WorldTests.cs`
→ sin coincidencias.

El `dotnet build` obligatorio dejó 21 artefactos en `src/Ors.Core/{obj,bin}`; son
salida de compilación, no fuente, y quedan fuera del agregado anterior.

## Key Learnings

- De las cuatro suites, la que no tenía ninguna mutación y ahora tiene dos rojos es
  `WorldTests`: sus reglas de gravedad y atmósfera están bien fijadas, con tolerancia
  explícita y hasta el borde de la atmósfera.
- Las tres que no muerden fallan por el mismo motivo: el caso de prueba elige valores
  lejos del umbral (estadística sin cambio de altitud, validación sin `NaN`, umbral
  probado a 1 m y a +500 m), así que el valor exacto de la regla es libre.
- La suite local no cubre `SurfaceRadiusAt` ni `SeaLevel`: el radio de superficie con
  agua, documentado en `SolarSystem.cs:184`, no tiene una sola aserción en `WorldTests`.
