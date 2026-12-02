# Pruebas con dientes: física 2 (`PhysicsTests` y `VesselTests`)

Auditoría por mutación de las dos suites que sostienen el vuelo: 17 pruebas en
`PhysicsTests` y 16 en `VesselTests`. Una prueba **muerde** si falla al romper la
primitiva que su nombre declara verificar; si sigue verde con la regla rota,
existe, compila y no mide lo que dice.

## Método

1. Se eligió la prueba más fina de cada regla y se leyó la primitiva en
   `src/Ors.Core/`.
2. Se aplicó **una** mutación mínima por regla (un operador, un factor, una
   condición), sin tocar aserciones.
3. `dotnet build tests/Ors.Core.Tests/Ors.Core.Tests.csproj` y después
   `dotnet test... --no-build --filter "FullyQualifiedName~<Clase>.<Método>"`.
   Una corrida por mutación; la suite completa no se ejecutó.
4. Se restauró el código y se confirmó verde con la misma corrida.
5. Al terminar, el hash agregado SHA-256 de los 90 archivos fuente de `src/`
   quedó igual al de partida:
   `A4E793E7D4DC3267B1F4D08F11E1DE4AC725876B93E597B6B8E620B055E0B759`.

## Resumen

**Seis de siete muerden.** La regla 5 (densidad atmosférica) **no muerde**. La
regla 1 (gravedad local) muerde **por rebote**: la mutación elegida produce un
error de escala catastrófico y la prueba lo detecta por un techo de 2000 m, no
por verificar la ley `1/r²`. Además, la prueba de inercia asociada a la regla 4
es un diente corto: sólo exige positivo y monótono.

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|-------|--------|--------------------------|---------|-----------|
| 1 | `PhysicsTests` | `NoSeAceleraEnRielesDentroDeLaAtmosfera` | `GravityAt`: `-Mass / sqr` → `-Mass / position.Magnitude` (`World/CelestialBody.cs:158`) | `FALLÓ` en `PhysicsTests.cs:211` (`Assert.True Failure`) | **Muerde por rebote** |
| 2 | `VesselTests` | `SinCombustible_LosMotoresNoEmpujan` | `ThrustOf`: `: reachableFuel` → `: true` (`Parts/Vessel.cs:164`) | `FALLÓ` en `VesselTests.cs:144` (`Expected: 0`, `Actual: 120`) | **Muerde** |
| 3 | `VesselTests` | `ConsumoDeCombustible_BajaLaMasaAlRitmoDelFlujoMasico` | `MaxMassFlow`: `Thrust / Isp` → `Thrust * Isp` (`Parts/PartDefinition.cs:142`) | `FALLÓ` en `VesselTests.cs:125` (`Expected: 0,5`, `Actual: 28800`) | **Muerde** |
| 4 | `VesselTests` | `CentroDeMasa_EsElPromedioPonderadoPorMasa` | `weighted += part.LocalCenter * m` → `weighted += part.LocalCenter` (`Parts/Vessel.cs:473`) | `FALLÓ` en `VesselTests.cs:34` (`Expected: 4,054545…`, `Actual: 0,436363…`) | **Muerde** |
| 5 | `PhysicsTests` | `ElCalorSePuedeAjustarSinTocarElModelo` | `DensityAtHeight`: `ratio = height / Height` → `ratio = 0.0`, densidad constante (`World/CelestialBody.cs:48`) | `SIGUIÓ VERDE` (`Superado: 1`) | **No muerde** |
| 6 | `PhysicsTests` | `Arrastre_CreceConElCuadradoDeLaVelocidad` | `Compute`: `speed * speed` → `speed` (`Physics/DragModel.cs:59`) | `FALLÓ` en `PhysicsTests.cs:90` (`Expected: 4`, `Actual: 2`) | **Muerde** |
| 7 | `PhysicsTests` | `FuerzaDescentrada_GeneraTorqueConSignoCorrecto` | `AddForceAtPosition`: `+= Vec2d.Cross(...)` → `-=` (`Physics/RigidBody2D.cs:71`) | `FALLÓ` en `PhysicsTests.cs:46` (`torque=200`) | **Muerde** |

Evidencia literal observada:

`text
1  Assert.True Failure / Expected: True / Actual: False   PhysicsTests.cs:211
2  Expected: 0 / Actual: 120                                VesselTests.cs:144
3  Expected: 0,5 / Actual: 28800                            VesselTests.cs:125
4  Expected: 4,0545450000000001 / Actual: 0,43636399999999997  VesselTests.cs:34
5  Correctas! - Con error: 0, Superado: 1, Omitido: 0       (mutación de densidad)
6  Expected: 4 / Actual: 2                                  PhysicsTests.cs:90
7  torque=200                                               PhysicsTests.cs:46
`

## La que no muerde: regla 5, densidad atmosférica

La regla existe como prueba aislada en `WorldTests.AtmosferaTerrestre_DecaeYSeAnulaEnElBorde`
(`WorldTests.cs:81-94`), **fuera** de las dos suites auditadas. Dentro de
`PhysicsTests`/`VesselTests` no hay una prueba de densidad: la única que toca la
primitiva es `ElCalorSePuedeAjustarSinTocarElModelo` (`PhysicsTests.cs:227-235`).

**Por qué no muerde.** La prueba calcula el valor esperado con
`earth.AtmosphericDensity(20_000)` y el simulador usa la misma función mutada
para producir el valor medido. Al convertir la densidad en constante, ambos
lados se escalan igual y `suave < normal` sigue siendo cierto. La prueba mide el
factor `HeatMultiplier`, no la densidad: compara la producción consigo misma.

**Aserción que falta.** Una prueba de la primitiva, no del multiplicador de
calor:

`csharp
double surface = earth.AtmosphericDensity(0);
double mid = earth.AtmosphericDensity(15_000);
double top = earth.AtmosphericDensity(30_000);
Assert.True(mid > 0 && mid < surface);
Assert.Equal(0.0, top, 12);
Assert.Equal(0.0, earth.AtmosphericDensity(30_001), 12);
`

Esa aserción ya existe en `WorldTests.cs:85-93`; el hueco está en `PhysicsTests`.

## Reglas sin prueba aislada en estas suites

1. **Gravedad local (cuadrado inverso).** La prueba aislada está en
   `WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso` (`WorldTests.cs:107-120`),
   fuera de alcance. La más cercana en `PhysicsTests` es
   `NoSeAceleraEnRielesDentroDeLaAtmosfera`: sólo detecta que la nave no
   recorra más de 2000 m en un segundo, así que un error de escala moderado
   (por ejemplo, `g` al doble) pasaría inadvertido.
2. **Densidad atmosférica (regla 5).** Ver sección anterior. Existe en
   `WorldTests.cs:81`.
3. **Estabilidad o rotación (aleta/amortiguamiento).** En estas suites no hay
   una prueba de aleta ni de amortiguamiento; la más cercana es
   `FuerzaDescentrada_GeneraTorqueConSignoCorrecto`, que fija el signo del par
   genérico de `RigidBody2D.AddForceAtPosition`, no el par de una aleta. La
   regla fina vive en `ControlSurfaceTests`, fuera de alcance.

## Diente corto adicional: inercia (regla 4)

| suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|-------|--------|--------------------------|---------|-----------|
| `VesselTests` | `Inercia_EsPositivaYAumentaConLaDistancia` | `own = m * (w*w + h*h) / 12` → `m * w*w / 12` (`Parts/Vessel.cs:502`) | `SIGUIÓ VERDE` | **Diente corto** |

La prueba sólo exige `Inertia > 0` y que la nave alargada supere a la compacta.
El término de ejes paralelos (`m * distanceSqr`) domina esa comparación, así que
un momento propio equivocado sobrevive. Para fijarlo haría falta un valor
esperado escrito a mano para una pieza de dimensiones conocidas, por ejemplo
`Assert.Equal(20.0 * (4.0 + 2.0 * 2.0) / 12.0, inerciaDeUnTanque, 9)` con el
centro de masa en el centro de la pieza.

## Límites

- Se aplicó una mutación directa por regla, la más cercana a la primitiva que la
  prueba nombra. La única segunda vuelta fue la inercia, por la debilidad
  visible de sus aserciones.
- No se auditó la suite completa ni las demás suites de física; las reglas 1, 5
  y 7 tienen pruebas más finas fuera de `PhysicsTests`/`VesselTests`.
- `dotnet build` generó `src/Ors.Core/{bin,obj}` y
  `tests/Ors.Core.Tests/{bin,obj}`. No son archivos fuente; el hash de los 90
  archivos de `src/` es idéntico al inicial. No se borraron.
- No se usó `git`, así que no hay `git status` en este informe.

## Key Learnings

- **Seis de siete muerden, pero la regla 5 no mide la densidad.** La prueba
  construye su valor esperado con la misma función mutada, así que cualquier
  cambio de forma o escala en `DensityAtHeight` es invisible; la aserción de
  decaimiento y corte existe, pero en `WorldTests`.
- **La regla 1 muerde de rebote.** Un `1/r` en lugar de `1/r²` mueve la nave
  millones de metros y rompe el techo de 2000 m, pero un error de escala
  moderado en `GravityAt` pasaría; la ley exacta sólo se fija en `WorldTests`.
- **La inercia tiene diente corto.** Positivo y monótono no fijan el momento
  propio de la placa: el término de ejes paralelos tapa el error. Falta un valor
  esperado escrito a mano.
