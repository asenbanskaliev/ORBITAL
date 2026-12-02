# Pruebas dientes — las cinco suites de vuelo (ítem 168)

Auditoría por mutación de las cinco suites de vuelo R1 que no tenían ninguna
auditoría en `AUDITORIAS-POR-MUTACION.md`: `FlightTests`, `BurnAutopilotTests`,
`ManoeuvreTests`, `CapturePlannerTests` y `TrajectoryPredictorTests`. Una prueba
por suite, la más fina de cada una.

## Método

Mutación mínima en `src/Ors.Core/` → `dotnet build` → `dotnet test --filter`
sólo la prueba elegida → veredicto → restaurar el archivo desde una copia
externa al árbol y confirmar verde con la misma corrida. La suite completa no se
ejecutó en ningún momento.

Comando de corrida, con `<suite>.<prueba>` reemplazado en cada fila:

`text
dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --no-build --nologo --filter "FullyQualifiedName~<suite>.<prueba>"
`

`--no-build` se usa sólo después del `dotnet build` de la mutación
correspondiente, de modo que la corrida ve el binario mutado.

## Resultado

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `FlightTests` | `CaidaLibreEnElVacio_AceleraConLaGravedadLocal` | `src/Ors.Core/Physics/RigidBody2D.cs:93`, se quita la gravedad del paso: `gravityAcceleration + _accumulatedForce / Mass` → `_accumulatedForce / Mass` | `Con error: 1, Superado: 0` — `Assert.InRange Failure: Value not in range`, `FlightTests.cs:line 32` | **muerde** |
| 2 | `BurnAutopilotTests` | `EjecutaLaManiobraYLlegaAlDeltaVPedido` | `src/Ors.Core/Physics/BurnAutopilot.cs:46`, corte de la quema: `CutoffDeltaV = 0.5` → `149.0` | `Con error: 1, Superado: 0` — `Assert.InRange Failure: Value not in range`, `Range: (149 - 151)`, `Actual: 1,0350594251462453`, `BurnAutopilotTests.cs:line 66` | **muerde** |
| 3 | `ManoeuvreTests` | `QuemaPrograde_SubeElApoapsisYConservaElPeriapsis` | `src/Ors.Core/Orbital/ManoeuvreNode.cs:65`, signo del delta-v aplicado al nodo: `state.Velocity + deltaVelocity` → `state.Velocity - deltaVelocity` | `Con error: 1, Superado: 0` — `Assert.Equal Failure: Values are not within 1 decimal place`, `Expected: 414970`, `Actual: 284579,29999999999`, `ManoeuvreTests.cs:line 43` | **muerde** |
| 4 | `CapturePlannerTests` | `ElApuntado_SubeElPeriapsisAlRadioPedido` | `src/Ors.Core/Orbital/CapturePlanner.cs:66`, criterio de la bisección: `PeriapsisAfter(...) < desiredPeriapsis` → `> desiredPeriapsis` | `Con error: 1, Superado: 0` — `Assert.Equal Failure: Values are not within 0 decimal places`, `Expected: 286500`, `Actual: 1978195`, `CapturePlannerTests.cs:line 50` | **muerde** |
| 5 | `TrajectoryPredictorTests` | `LosTramos_SonContinuosEnElTiempo` | `src/Ors.Core/Orbital/TrajectoryPredictor.cs:88`, fin del tramo: `changes ? change.Time: current.Time + horizon` → `current.Time + horizon` | `Con error: 1, Superado: 0` — `Assert.Equal Failure: Values are not within 6 decimal places`, `Expected: 10000000`, `Actual: 65510,764704000001`, `TrajectoryPredictorTests.cs:line 67` | **muerde** |

**Cinco de cinco muerden.** Ninguna de las cinco pruebas quedó verde con su
regla neutralizada.

## Restauración

Cada archivo mutado se restauró desde una copia fuera del árbol y se volvió a
compilar antes de repetir la corrida. Línea literal de cada confirmación:

`text
FlightTests:                Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 24 ms - Ors.Core.Tests.dll (net8.0)
BurnAutopilotTests:         Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 55 ms - Ors.Core.Tests.dll (net8.0)
ManoeuvreTests:             Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 5 ms - Ors.Core.Tests.dll (net8.0)
CapturePlannerTests:        Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 12 ms - Ors.Core.Tests.dll (net8.0)
TrajectoryPredictorTests:   Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1, Duración: 21 ms - Ors.Core.Tests.dll (net8.0)
`

## Aserciones faltantes

Ninguna. Las cinco pruebas observadas fallan con la primitiva neutralizada, así
que no hay falso verde que declarar ni aserción que agregar. Este informe no
modifica ninguna prueba.

## Límites observados

- Las cinco mutaciones son directas, no finas. Una mutación fina sobre el mismo
  punto (por ejemplo `CutoffDeltaV` 0,4 en lugar de 0,5) no se auditó: queda
  dentro de la tolerancia de ±1 m/s de la prueba 2 y no se puede afirmar nada
  sobre ella sin correrla.
- La prueba 1 fija el orden de magnitud de la gravedad local en una banda de
  30 a 45 m/s para 10 s de caída, no la ley `1/r²`; esa ley tiene su propia
  auditoría en `WorldTests.Gravedad_SigueLaLeyDelCuadradoInverso`.
- La prueba 3 detecta el signo del delta-v por el periapsis conservado, no por el
  ápice: con el signo invertido el ápice nuevo queda en el radio de la órbita
  circular y la comparación estricta `>` sobrevive por redondeo. Igual falla, por
  la segunda aserción.

## Integridad del árbol

Hash SHA-256 agregado de los `.cs` de `src/` (ruta relativa + hash por archivo,
concatenados en orden y hasheados), antes y después de la tanda:

`text
antes:   files=89 aggregate=506AF5E37432A07A936814D8C623599F89CDA26DC4EB352BD4B8AE3D41781E18
despues: files=89 aggregate=506AF5E37432A07A936814D8C623599F89CDA26DC4EB352BD4B8AE3D41781E18
`

El conteo sin filtrar da 92 archivos después porque `dotnet build` genera
`src/Ors.Core/obj/Debug/net8.0/{.NETCoreApp,Version=v8.0.AssemblyAttributes,Ors.Core.AssemblyInfo,Ors.Core.GlobalUsings.g}.cs`.
Esos tres archivos son salida de compilación, no fuente, y el agregado de arriba
los excluye. Ningún archivo versionado de `src/` cambió.

## Key Learnings

- Las cinco suites de vuelo de mayor riesgo sí tienen dientes: cinco de cinco
  muerden con una mutación directa sobre la primitiva que declaran verificar.
- En `TrajectoryPredictorTests` sólo la prueba de continuidad ata el instante de
  unión entre tramos: `UnaTrayectoriaDeEscape_EncadenaConElCuerpoPadre` cuenta
  tramos y nombres de cuerpo (`TrajectoryPredictorTests.cs:47-51`) y
  `EntrarEnLaEsferaLunar_SeAnticipa` sólo nombres (`:92-95`).
- El hueco que queda no es de veredicto sino de finura: ninguna de las cinco
  pruebas lee una constante que exporte el propio código mutado, y ese es el
  rasgo que las separa de los huecos del índice (`MaxDebris`,
  `CatastrophicImpactFactor`), pero las cinco mutaciones aplicadas fueron
  directas y no dicen nada de una mutación fina.
