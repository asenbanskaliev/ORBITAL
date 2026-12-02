# Pruebas con dientes: matemática

status: completed
summary: Una mutación por regla y una corrida por prueba. Muerden cuatro de seis; G0 sólo la pincha un literal vecino y la pendiente del terreno no tiene oráculo propio.

Método: mutación mínima en `src/`, `dotnet build`, `dotnet test --filter` de una prueba, restaurar y confirmar verde. Sin suite completa. No existen `Vec2dTests` ni `OrbitalMathTests`: esas reglas viven en `MathTests` (15 casos) y `OrbitalTests`.

`src/` con 89 archivos `.cs` (sin `obj/`), hash agregado SHA-256 de los hashes por archivo:

`
antes:   BA180BD63801660BCC9B0A978CB1DA1C2F344EA86E8D86FF4DBEBA2775B3E7C5
después: BA180BD63801660BCC9B0A978CB1DA1C2F344EA86E8D86FF4DBEBA2775B3E7C5
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|-------|--------|--------------------------|---------|-----------|
| 1 | MathTests | `NormalizeAngle_QuedaEnRangoMenosPiPi` | `MathUtil.cs:32`: `angle > System.Math.PI` → `angle > System.Math.Tau` | `Expected: -2,7831853071800001` / `Actual: 3,5` / `MathTests.cs:line 64` | FALLÓ |
| 2 | MathTests | `Vec2d_MagnitudYNormalizacion_DevuelveVectorUnitario` | `Vec2d.cs:47`: se quita `System.Math.Sqrt` | `Expected: 5` / `Actual: 25` / `MathTests.cs:line 29` | FALLÓ |
| 3 | VesselTests | `DeltaV_SigueLaEcuacionDelCohete` | `MathUtil.cs:13`: `G0 = 9.8` → `9.80665` | `Superado: 1` (verde) | SIGUIÓ VERDE |
| 4 | WorldTests | `Gravedad_SigueLaLeyDelCuadradoInverso` | `CelestialBody.cs:65`: `radius * radius` → `radius` | `Expected: 9,8000000000000007` / `Actual: 3,1000000000000001E-05` / `WorldTests.cs:line 111` | FALLÓ |
| 5 | OrbitalTests | `OrbitaCircular_TienePeriodoCorrecto` | `KeplerSolver.cs:36`: `* System.Math.Tau` → `* System.Math.PI` | `Expected: 1703,4237230000001` / `Actual: 851,711862` / `OrbitalTests.cs:line 29` | FALLÓ |
| 6 | TractionTests | `EnUnaPendiente_LaGravedadEmpujaHaciaAbajo` | `TerrainGenerator.cs:63`: `2.0 * epsilon * radius` → `epsilon * radius` | `Superado: 1` (verde) | SIGUIÓ VERDE |

Restauración: las seis volvieron a verde (`Con error: 0`) y el hash de `src/` quedó idéntico.

## Las dos que no muerden

**Fila 3, G0.** El oráculo es `240.0 * MathUtil.G0 * Log(...)` (`VesselTests.cs:77`) y lo medido usa la misma constante. Sólo la pincha un vecino, por un literal:

`
VesselTests.RelacionEmpujePeso_UsaToneladasFuerza  ->  FALLÓ con la misma mutación
Expected: 4,3636359999999996   Actual: 4,3665969999999996   at VesselTests.cs:line 92
`

Falta en la prueba de Δv: `Assert.Equal(2352.0, 240.0 * MathUtil.G0, 6);`

**Fila 6, pendiente.** `SlopeAtAngle` lo consumen la física (`FlightSimulator.cs:851`) y el oráculo (`TractionTests.cs:68`, `:483`, `:502`): mitad en producción y mitad en la expectativa, la igualdad se sostiene. Nada lo compara contra una derivada de `HeightAtAngle`, y `NormalAtAngle` no tiene referencias en `tests/`.

`csharp
double h = 1e-6;
double derivada = (terrain.HeightAtAngle(a + h) - terrain.HeightAtAngle(a - h)) / (2.0 * h * radius);
Assert.Equal(derivada, terrain.SlopeAtAngle(a, radius), 6);
Assert.Equal(1.0, terrain.NormalAtAngle(a, radius).Magnitude, 12);
`

## Key Learnings

- Las dos que no muerden comparten causa: el oráculo repite la constante o la función que debería vigilar.
- Gravedad, longitud de `Vec2d`, período orbital y rango de `NormalizeAngle` están clavados con literales o con la fórmula analítica independiente.
- `NormalAtAngle` no tiene prueba: la normal que la tracción podría consumir está sin red.
